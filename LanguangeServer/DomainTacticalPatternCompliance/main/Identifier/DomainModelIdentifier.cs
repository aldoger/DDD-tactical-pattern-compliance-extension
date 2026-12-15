#nullable enable
using DomainTacticalPatternCompliance.main.StructureInfo;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace DomainTacticalPatternCompliance.main.Identifier
{
    public static class DomainModelIdentifier
    {
        /// <summary>Minimum winning score; below this the class is left Unclassified.</summary>
        public const double MinScore = 3.0;

        /// <summary>Minimum gap between best and second-best candidate; otherwise the result is ambiguous.</summary>
        public const double MinMargin = 1.0;

        // A veto removes a candidate completely.
        private const double Veto = double.NegativeInfinity;

        // Penalty when the class name points to a different pattern (e.g. "XxxFactory" scored as Entity).
        private const double NameMismatchPenalty = 3.0;

        public readonly record struct KindScore(DomainModelKind Kind, double Score);

        /// <summary>A further pattern the class also shows, with the evidence that was found for it.</summary>
        public readonly record struct KindEvidence(DomainModelKind Kind, double Score, IReadOnlyList<string> Evidence);

        public readonly record struct Decision(
            DomainModelKind? Kind,
            IReadOnlyList<KindScore> Ranked,
            string Reason);

        public static void IdentifyDomainModels(
            ClassStructureInfo classStructureInfo,
            DomainModelList domainModelList,
            IReadOnlyDictionary<string, DomainEventInfo>? domainEvents = null
        )
        {
            var cls = ClassMemberContext.From(classStructureInfo.ClassDeclaration);
            foreach (var m in classStructureInfo.Methods) m.Analyze(cls);
            ClassStereotypeIdentifier.IdentifyStereotype(classStructureInfo);

            var signals = DomainModelSignalExtractor.Extract(classStructureInfo.ClassDeclaration, domainEvents);
            classStructureInfo.SetDomainModelSignals(signals);
            var decision = Decide(signals, classStructureInfo.Stereotype);

            if (decision.Kind is null) return;

            var mainKind = decision.Kind.Value;
            classStructureInfo.SetDomainModelKinds(mainKind, SecondaryKinds(mainKind, signals, classStructureInfo.Stereotype));
            Register(mainKind, classStructureInfo, domainModelList, domainEvents);
        }

        // ------------------------------------------------------------ decision

        public static Decision Decide(DomainModelSignals s, IReadOnlyCollection<ClassStereotype> stereotypes)
        {
            var ranked = Enum.GetValues<DomainModelKind>()
                .Select(k => new KindScore(k, Score(k, s, stereotypes)))
                .OrderByDescending(x => x.Score)
                .ToList();

            if (IsDomainEvent(s, stereotypes))
                return new Decision(DomainModelKind.DomainEvent, ranked, DomainEventReason(s, stereotypes));

            var best = ranked[0];
            var second = ranked[1];

            if (double.IsNegativeInfinity(best.Score) || best.Score < MinScore)
                return new Decision(null, ranked, $"best score {Fmt(best.Score)} < {MinScore}");

            if (!double.IsNegativeInfinity(second.Score) && best.Score - second.Score < MinMargin)
                return new Decision(null, ranked, $"ambiguous: {best.Kind} vs {second.Kind}");

            return new Decision(best.Kind, ranked, "scored");
        }

        public static bool IsDataHolder(IReadOnlyCollection<ClassStereotype> st) =>
            st.Contains(ClassStereotype.DataClass) || st.Contains(ClassStereotype.DataProvider);

        // Event evidence (published, subscribed or marked) + no behaviour that changes its own state.
        // Immutability is NOT required here: a mutable event is still an event, it just violates C8.
        // Requiring it would hide exactly the events C8 has to report.
        // A type that looks like a value object (structural equality plus With*-style methods or no id member)
        // and is not marked as an event is left to the scores: publisher/subscriber evidence alone is too weak.
        public static bool IsDomainEvent(DomainModelSignals s, IReadOnlyCollection<ClassStereotype> st)
        {
            bool evidence = s.HasPublisher || s.HasSubscriber || s.IsMarkedAsEvent;
            bool valueLike = s.HasStructuralEquality && !s.IsMarkedAsEvent &&
                             (s.SelfReturningMethods > 0 || !s.HasIdMember);
            return evidence && !s.HasStateChangingMethods && !valueLike;
        }

        private static string DomainEventReason(DomainModelSignals s, IReadOnlyCollection<ClassStereotype> st)
        {
            var found = new List<string> { "no state-changing methods" };
            if (st.Contains(ClassStereotype.DataClass)) found.Add("DataClass");
            else if (st.Contains(ClassStereotype.DataProvider)) found.Add("DataProvider");
            found.Add(s.IsImmutableOrSetOnce ? "immutable/set-once" : "MUTABLE (C8)");
            if (s.HasPublisher) found.Add("publisher");
            if (s.HasSubscriber) found.Add("subscriber");
            if (s.IsMarkedAsEvent) found.Add("marked as event");
            if (s.HasIdMember) found.Add("id");
            if (s.HasOccurrenceTime) found.Add("datetime");
            return "domain event: " + string.Join(", ", found);
        }

        // ------------------------------------------------------------ scores

        public static double Score(DomainModelKind kind, DomainModelSignals s, IReadOnlyCollection<ClassStereotype> st)
        {
            double raw = RawScore(kind, s, st);
            if (double.IsNegativeInfinity(raw)) return raw;
            return raw - NamePenalty(kind, s.NameKind);
        }

        private static double RawScore(DomainModelKind kind, DomainModelSignals s, IReadOnlyCollection<ClassStereotype> st)
        {
            bool Has(ClassStereotype x) => st.Contains(x);

            switch (kind)
            {
                // Entity: Entity stereotype and/or identity.
                //   has Id                                   -> entity
                //   no Id, has Equals + GetHashCode          -> looks like a value object (entity score cancelled)
                //   no Id, no Equals/GetHashCode             -> still more likely an entity
                case DomainModelKind.Entity:
                    {
                        bool entityStereotype = Has(ClassStereotype.Entity) || Has(ClassStereotype.MinimalEntity);

                        double score = 0;
                        if (s.HasIdentity) score += 3;
                        // Id to another domain model (LoanId, CustomerId) + state that changes after construction:
                        // an entity inside an aggregate, even without its own identity (C1 candidate).
                        if (s.HasOtherIdAttribute) score += 3;
                        if (!s.IsImmutableOrSetOnce && !s.HasStructuralEquality) score += 3;
                        if (entityStereotype) score += 3;
                        if (entityStereotype && !s.HasIdentity)
                            score += s.HasStructuralEquality ? -3 : 1;
                        if (!s.HasIdentity && !s.HasOtherIdAttribute && !s.HasStateChangingMethods)
                            score = Math.Min(score, MinScore - 1);
                        return score;
                    }

                // Value object: never has identity. DataProvider/DataClass stereotype is enough to count
                // as a value object; Equals + GetHashCode (or record/struct/IEquatable) strengthens it.
                case DomainModelKind.ValueObject:
                    {
                        double score = MinScore;
                        if (s.HasIdentity) score -= 1;
                        // Mutable state without structural equality does not look like a value object.
                        else if (!s.IsImmutableOrSetOnce && !s.HasStructuralEquality)
                            score -= 1;
                        // Events are immutable data too; keep event-like types from being taken as value objects.
                        bool eventLike = s.HasEventName || s.EventEvidence.HasFlag(DomainEventEvidence.EventsNamespace) ||
                                         s.HasPublisher || s.HasSubscriber || s.IsMarkedAsEvent;
                        if (eventLike)
                            score -= 3;
                        return score + (Has(ClassStereotype.DataProvider) || Has(ClassStereotype.DataClass) ? 3 : 0)
                             + (s.HasStructuralEquality ? 3 : 0)
                             + (s.IsImmutableOrSetOnce ? 3 : 0)
                             + (s.SelfReturningMethods > 0 ? 3 : 0);
                    }

                // Repository: Get/Find/Update method names are the main behavioural clue.
                case DomainModelKind.Repository:
                    {
                        if (s.HasIdentity) return Veto;
                        return (s.ImplementsRepositoryInterface ? 4 : 0)
                             + (s.NameKind == NameKind.Repository ? 2 : 0)
                             + (s.QueryVerbMethodCount >= 2 && s.QueryVerbRatio >= 0.5 ? 3 : 0)
                             + (s.CrudMethodCount >= 3 ? 1 : 0)
                             + (Has(ClassStereotype.Boundary) ? 1 : 0);
                    }

                // Domain service: Controller/PureController stereotype AND "Service" in the name is the
                // strongest combination; stateless + domain-typed parameters support it.
                case DomainModelKind.DomainService:
                    {
                        if (s.HasIdentity || s.ImplementsRepositoryInterface) return Veto;

                        int stereotypePoints =
                            (Has(ClassStereotype.Controller) || Has(ClassStereotype.PureController)) ? 2 :
                            (Has(ClassStereotype.Commander) || Has(ClassStereotype.Boundary)) ? 1 : 0;

                        double score = (s.IsStateless ? 3 : 0)
                                     + (s.DomainTypesInPublicParams >= 2 ? 2 : 0)
                                     + (s.NameKind == NameKind.Service ? 3 : 0)
                                     + stereotypePoints;

                        // Without domain-typed parameters or a "Service" name, a stateless helper class
                        // must not qualify as a domain service.
                        if (s.DomainTypesInPublicParams == 0 && s.NameKind != NameKind.Service)
                            score = Math.Min(score, MinScore - 1);

                        return score;
                    }

                // Factory: Factory stereotype + every public method creates an object = most likely a factory.
                case DomainModelKind.Factory:
                    {
                        if (s.HasIdentity) return Veto;
                        return (Has(ClassStereotype.Factory) ? 2 : 0)
                             + (s.FactoryMethodRatio >= 0.999 ? 3 : s.FactoryMethodRatio >= 0.66 ? 2 : 0)
                             + (s.NameKind == NameKind.Factory ? 2 : 0)
                             + (s.IsStateless ? 1 : 0);
                    }

                // Domain event: reached only when the combined rule in Decide did not apply, e.g. the class has
                // no Data Class/Data Provider stereotype or its state can change after construction.
                case DomainModelKind.DomainEvent:
                    {
                        bool used = s.HasPublisher || s.HasSubscriber;
                        bool eventsNamespace = s.EventEvidence.HasFlag(DomainEventEvidence.EventsNamespace);
                        bool messageHandled = s.EventEvidence.HasFlag(DomainEventEvidence.HandledAsMessage);
                        if (!used && !s.IsMarkedAsEvent && !s.HasEventName && !eventsNamespace && !messageHandled)
                            return Veto;

                        return (used ? 3 : 0)
                             + (s.IsMarkedAsEvent ? 2 : 0)
                             + (IsDataHolder(st) ? 2 : 0)
                             + (s.HasEventName ? 2 : 0)
                             + (eventsNamespace ? 2 : 0)
                             + (messageHandled ? 2 : 0)
                             + (s.IsImmutableOrSetOnce ? 1 : 0)
                             + (s.HasIdMember ? 1 : 0)
                             + (s.HasOccurrenceTime ? 1 : 0)
                             - (s.IsStateless ? 3 : 0);
                    }

                default:
                    return 0;
            }
        }

        private static double NamePenalty(DomainModelKind kind, NameKind name)
        {
            if (name == NameKind.None) return 0;

            DomainModelKind expected = name switch
            {
                NameKind.Service => DomainModelKind.DomainService,
                NameKind.Factory => DomainModelKind.Factory,
                _ => DomainModelKind.Repository
            };

            return kind == expected ? 0 : NameMismatchPenalty;
        }

        // ------------------------------------------------------------ secondary patterns
        //
        // The scores above are built to pick ONE winner, not to say whether a class also fits another
        // pattern: the name penalty pushes every non-matching kind down, and ValueObject starts at MinScore
        // for any class without identity. So a further pattern is reported only when the class shows that
        // pattern's own defining evidence AND its raw score (without the name penalty) reaches MinScore.

        public static IReadOnlyList<KindEvidence> SecondaryKinds(
            DomainModelKind mainKind, DomainModelSignals s, IReadOnlyCollection<ClassStereotype> st)
        {
            var result = new List<KindEvidence>();
            foreach (var kind in Enum.GetValues<DomainModelKind>())
            {
                if (kind == mainKind) continue;

                var evidence = DefiningEvidence(kind, s, st);
                if (evidence.Count == 0) continue;

                double raw = RawScore(kind, s, st);
                if (double.IsNegativeInfinity(raw) || raw < MinScore) continue;

                result.Add(new KindEvidence(kind, raw, evidence));
            }
            return result.OrderByDescending(x => x.Score).ToList();
        }

        private static List<string> DefiningEvidence(
            DomainModelKind kind, DomainModelSignals s, IReadOnlyCollection<ClassStereotype> st)
        {
            bool Has(ClassStereotype x) => st.Contains(x);
            bool eventLike = s.HasPublisher || s.HasSubscriber || s.IsMarkedAsEvent || s.HasEventName ||
                             s.EventEvidence.HasFlag(DomainEventEvidence.EventsNamespace);
            var e = new List<string>();

            switch (kind)
            {
                // Identity or Entity stereotype, plus state that changes after construction (a lifecycle).
                case DomainModelKind.Entity:
                    if (!s.IsImmutableOrSetOnce)
                    {
                        if (s.HasIdentity) e.Add("identity with mutable state");
                        else if (Has(ClassStereotype.Entity) || Has(ClassStereotype.MinimalEntity))
                            e.Add("Entity stereotype with mutable state");
                        else if (s.HasOtherIdAttribute && !s.HasStructuralEquality)
                            e.Add("id to another domain model with mutable state");
                    }
                    break;

                // Immutable with structural equality. Events are left out: they are immutable values by nature.
                case DomainModelKind.ValueObject:
                    if (s.IsImmutableOrSetOnce && s.HasStructuralEquality && !eventLike)
                        e.Add("immutable with structural equality");
                    break;

                case DomainModelKind.Repository:
                    if (s.ImplementsRepositoryInterface) e.Add("implements a repository interface");
                    if (s.QueryVerbMethodCount >= 2 && s.QueryVerbRatio >= 0.5)
                        e.Add($"{s.QueryVerbMethodCount} Get/Find/Update-style methods");
                    break;

                case DomainModelKind.DomainService:
                    if (s.IsStateless && s.DomainTypesInPublicParams >= 2)
                        e.Add("stateless with domain-typed parameters");
                    break;

                case DomainModelKind.Factory:
                    if (s.FactoryMethodRatio >= 0.66 && (Has(ClassStereotype.Factory) || s.NameKind == NameKind.Factory))
                        e.Add($"{s.FactoryMethodRatio * 100:0}% of public methods create objects");
                    break;

                case DomainModelKind.DomainEvent:
                    if (s.HasPublisher || s.HasSubscriber) e.Add("published or subscribed");
                    if (s.IsMarkedAsEvent) e.Add("marked as event");
                    break;
            }
            return e;
        }

        // ------------------------------------------------------------ registration

        private static void Register(DomainModelKind kind,
                                     ClassStructureInfo info, DomainModelList list,
                                     IReadOnlyDictionary<string, DomainEventInfo>? domainEvents)
        {
            switch (kind)
            {
                case DomainModelKind.Factory:
                    {
                        Factory newFactory = new Factory(info.ClassName);
                        newFactory.SetClassInfo(info);
                        list.AddDomainModel(newFactory);
                        foreach (var method in info.Methods)
                        {
                            if (method.Facts?.ReturnType != null)
                            {
                                newFactory.AddObjectCreatedType(method.Facts.ReturnType);
                            }
                        }
                        break;
                    }
                case DomainModelKind.Repository:
                    {
                        Repository newRepository = new Repository(info.ClassName, info);
                        list.AddDomainModel(newRepository);
                        break;
                    }
                case DomainModelKind.DomainService:
                    {
                        DomainService newDomainService = new DomainService(info.ClassName, info);
                        list.AddDomainModel(newDomainService);
                        break;
                    }
                case DomainModelKind.Entity:
                    {
                        Entity newEntity = new Entity(info.ClassName, info);
                        list.AddDomainModel(newEntity);
                        break;
                    }
                case DomainModelKind.DomainEvent:
                    {
                        DomainEvent newDomainEvent = new DomainEvent(info.ClassName, info);

                        // Publishers and subscribers found project-wide by DomainEventTypeCollector (needed for C9).
                        string typeName = info.ClassDeclaration.Identifier.Text;
                        if (DomainEventTypeCollector.InfoFor(domainEvents, typeName) is { } found)
                        {
                            foreach (var publisher in found.Publishers) newDomainEvent.AddPublisher(publisher);
                            foreach (var subscriber in found.Subscribers) newDomainEvent.AddSubscriber(subscriber);
                        }

                        list.AddDomainModel(newDomainEvent);
                        break;
                    }
                case DomainModelKind.ValueObject:
                    {
                        ValueObject newValueObject = new ValueObject(info.ClassName, info);
                        list.AddDomainModel(newValueObject);
                        break;
                    }
            }
        }

        private static string Fmt(double score) =>
            double.IsNegativeInfinity(score) ? "veto" : score.ToString("0.#");
    }
}