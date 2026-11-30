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

        public readonly record struct Decision(
            DomainModelKind? Kind,
            IReadOnlyList<KindScore> Ranked,
            string Reason);

        public static void IdentifyDomainModels(
            ClassStructureInfo classStructureInfo,
            DomainModelList domainModelList,
            IReadOnlyDictionary<string, DomainEventInfo>? domainEvents = null   // from DomainEventTypeCollector.CollectDetailed
        )
        {
            var cls = ClassMemberContext.From(classStructureInfo.ClassDeclaration);
            foreach (var m in classStructureInfo.Methods) m.Analyze(cls);
            new ClassStereotypeIdentifier().IdentifyStereotype(classStructureInfo);

            var signals = DomainModelSignalExtractor.Extract(classStructureInfo.ClassDeclaration, domainEvents);
            var decision = Decide(signals, classStructureInfo.Stereotype);

            if (decision.Kind is null) return;

            Register(decision.Kind.Value, classStructureInfo, domainModelList, domainEvents);
        }

        // ------------------------------------------------------------ decision

        public static Decision Decide(DomainModelSignals s, IReadOnlyCollection<ClassStereotype> stereotypes)
        {
            var ranked = Enum.GetValues<DomainModelKind>()
                .Select(k => new KindScore(k, Score(k, s, stereotypes)))
                .OrderByDescending(x => x.Score)
                .ToList();

            if (s.ExplicitKind is { } explicitKind)
                return new Decision(explicitKind, ranked, "explicit attribute");

            // Combined method for domain events: data-holder stereotype + characteristics of the pattern.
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

        // ------------------------------------------------------------ domain event (combined method)

        /// <summary>Data Class or Data Provider: the class mainly holds data (Dragan et al., 2010).</summary>
        public static bool IsDataHolder(IReadOnlyCollection<ClassStereotype> st) =>
            st.Contains(ClassStereotype.DataClass) || st.Contains(ClassStereotype.DataProvider);

        /// <summary>
        /// Combined rule: a data-holder stereotype, state that is immutable or set only in constructors, and a
        /// publisher or a subscriber (or an explicit event marker such as IDomainEvent).
        /// An Id member and a DateTime support the decision but are not required: Listing 18-1 has neither.
        /// Publisher OR subscriber is enough here; constraint C9 later demands publisher AND subscriber.
        /// </summary>
        public static bool IsDomainEvent(DomainModelSignals s, IReadOnlyCollection<ClassStereotype> st) =>
            IsDataHolder(st) && s.IsImmutableOrSetOnce && (s.HasPublisher || s.HasSubscriber || s.IsMarkedAsEvent);

        private static string DomainEventReason(DomainModelSignals s, IReadOnlyCollection<ClassStereotype> st)
        {
            var found = new List<string>
            {
                st.Contains(ClassStereotype.DataClass) ? "DataClass" : "DataProvider",
                "immutable/set-once"
            };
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
                        if (!s.IsImmutableOrSetOnce) score += 3;
                        if (entityStereotype) score += 3;
                        if (entityStereotype && !s.HasIdentity)
                            score += s.HasStructuralEquality ? -3 : 1;
                        return score;
                    }

                // Value object: never has identity. DataProvider/DataClass stereotype is enough to count
                // as a value object; Equals + GetHashCode (or record/struct/IEquatable) strengthens it.
                case DomainModelKind.ValueObject:
                    {
                        double score = MinScore;
                        if (s.HasIdentity)
                        {
                            score -= 1;
                            if (s.HasStructuralEquality) score += 3;
                            if (s.SelfReturningMethods > 1) score += 3;
                        }
                        // Events are immutable data too; keep event-like types from being taken as value objects.
                        bool eventLike = s.HasEventName || s.EventEvidence.HasFlag(DomainEventEvidence.EventsNamespace) ||
                                         s.HasPublisher || s.HasSubscriber || s.IsMarkedAsEvent;
                        if (eventLike)
                            score -= 3;
                        return score + (Has(ClassStereotype.DataProvider) || Has(ClassStereotype.DataClass) ? 3 : 0)
                             + (s.HasStructuralEquality ? 3 : 0)
                             + (s.IsImmutableOrSetOnce ? 2 : 0)
                             + (s.SelfReturningMethods > 0 ? 1 : 0);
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

        // ------------------------------------------------------------ registration

        private static void Register(DomainModelKind kind, ClassStructureInfo info, DomainModelList list,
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