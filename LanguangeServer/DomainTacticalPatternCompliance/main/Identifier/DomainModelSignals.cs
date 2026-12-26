#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace DomainTacticalPatternCompliance.main.Identifier
{
    public enum NameKind { None, Service, Factory, Repository }

    public enum DomainModelKind { Factory, Repository, DomainService, Entity, ValueObject, DomainEvent }

    public sealed record DomainModelSignals(
        bool HasIdentity,                   // variable member as the identity for entity and domain events
        bool HasOtherIdAttribute,           // field/property/record parameter named ...Id or ...Ids that points to ANOTHER domain model (LoanId, CustomerId, LoanItemIds); own identity (Id, <Class>Id) and bare "Ids" excluded
        int StateMemberCount,               // instance fields / auto-properties / record parameters
        bool HasStructuralEquality,         // record, struct, IEquatable<T>, or BOTH Equals and GetHashCode overridden for value object
        DomainEventEvidence EventEvidence,  // all evidence collected project-wide by DomainEventTypeCollector
        bool HasEventName,                  // class name ends with "Event" (e.g. OrderPlacedEvent)
        bool HasOccurrenceTime,             // DateTime/DateTimeOffset state member (OccurredOn, Timestamp, ...)
        bool HasIdMember,                   // field/property/record parameter named Id/Ids or ending in "Id"/"Ids" (OrderId, CustomerId, LoanItemIds)
        bool IsImmutableOrSetOnce,          // >=1 state member; each immutable, or a private setter/field assigned only in constructors
        bool HasStateChangingMethods,       // some state member is assigned/incremented outside constructors (behaviour that changes state)
        bool HasPublisher,                  // some class publishes this type (DomainEventTypeCollector)
        bool HasSubscriber,                 // some class subscribes to or handles this type (IHandleMessages<T> alone excluded)
        bool IsMarkedAsEvent,               // implements IDomainEvent / IEvent / INotification or derives from an event base class
        bool IsStateless,                   // no instance state besides injected dependencies
        int DomainTypesInPublicParams,      // distinct domain types in public method parameters
        bool ImplementsRepositoryInterface,
        int CrudMethodCount,                // public Add/Get/Find/Update/Remove/Delete/List/Save... methods
        int QueryVerbMethodCount,           // public methods whose name starts with Get/Find/Update
        double QueryVerbRatio,              // QueryVerbMethodCount / public methods
        double FactoryMethodRatio,          // public methods returning a new instance of ANOTHER type / public methods
        int SelfReturningMethods,           // With*-style methods returning a new instance of the own type
        NameKind NameKind,
        bool HasOtherIdCollection = false   // an "other id" attribute that holds MANY ids: named ...Ids (LoanItemIds) or a collection/array (List<Guid> LoanItemId)
    );

    /// <summary>
    /// Penamaan atribut ID, dipakai bersama oleh DomainModelSignalExtractor dan AggregateIdentifier.
    /// Bentuk yang dikenali (setelah awalan '_' dibuang dan huruf pertama dikapitalkan):
    ///   "Id", "Ids"                 → stem kosong (identitas sendiri / tanpa target)
    ///   "LoanId", "_loanId"           → stem "Loan", tunggal
    ///   "LoanItemIds", "_loanItemIds" → stem "LoanItem", jamak
    /// </summary>
    public static class IdNaming
    {
        // stem sependek mungkin, lalu tepat "Ids" atau "Id" di akhir (peka huruf besar: "Paid", "Bids" tidak cocok)
        private static readonly Regex Pattern = new("^(?<stem>.*?)(?<suffix>Ids|Id)$", RegexOptions.Compiled);

        /// _loanItemIds → LoanItemIds
        public static string Normalize(string memberName)
        {
            var n = memberName.TrimStart('_');
            return n.Length == 0 ? n : char.ToUpperInvariant(n[0]) + n[1..];
        }

        /// Pisahkan nama ID: "LoanItemIds" → ("LoanItem", plural: true); "Id" → ("", false).
        public static bool TryParse(string memberName, out string stem, out bool plural)
        {
            var m = Pattern.Match(Normalize(memberName));
            stem = m.Success ? m.Groups["stem"].Value : "";
            plural = m.Success && m.Groups["suffix"].Value == "Ids";
            return m.Success;
        }

        public static bool IsIdName(string memberName) => TryParse(memberName, out _, out _);

        /// Menunjuk domain model LAIN? Bukan bila tanpa stem ("Id", "Ids") atau identitas sendiri ("<Class>Id").
        /// "<Class>Ids" dihitung sebagai referensi lain: identitas sendiri selalu tunggal.
        public static bool IsOtherIdName(string memberName, string ownName) =>
            TryParse(memberName, out var stem, out var plural) &&
            stem.Length > 0 &&
            !(stem == ownName && !plural);

        /// Kandidat nama tipe yang dirujuk stem: apa adanya, lalu bentuk tunggalnya
        /// (LoanItems → LoanItem, Categories → Category, Addresses → Address).
        public static IEnumerable<string> TargetCandidates(string stem)
        {
            if (stem.Length == 0) yield break;
            yield return stem;
            if (stem.Length > 3 && stem.EndsWith("ies", StringComparison.Ordinal)) yield return stem[..^3] + "y";
            if (stem.Length > 2 && stem.EndsWith("es", StringComparison.Ordinal)) yield return stem[..^2];
            if (stem.Length > 1 && stem.EndsWith("s", StringComparison.Ordinal)) yield return stem[..^1];
        }
    }

    /// <summary>Tipe yang menampung BANYAK nilai: array, koleksi, dictionary (termasuk versi read-only/immutable).</summary>
    public static class CollectionTypes
    {
        private static readonly HashSet<string> Names = new(StringComparer.Ordinal)
        {
            "IEnumerable", "ICollection", "IList", "IReadOnlyCollection", "IReadOnlyList", "ISet", "IReadOnlySet",
            "List", "HashSet", "SortedSet", "LinkedList", "Queue", "Stack",
            "Collection", "ReadOnlyCollection", "ObservableCollection",
            "ConcurrentBag", "ConcurrentQueue", "ConcurrentStack",
            "ImmutableArray", "ImmutableList", "ImmutableHashSet", "ImmutableSortedSet", "IImmutableList", "IImmutableSet",
            "IDictionary", "IReadOnlyDictionary", "Dictionary", "SortedDictionary", "SortedList",
            "ConcurrentDictionary", "ImmutableDictionary", "IImmutableDictionary"
        };

        public static bool IsCollection(TypeSyntax? type) => type switch
        {
            ArrayTypeSyntax => true,
            NullableTypeSyntax nt => IsCollection(nt.ElementType),
            QualifiedNameSyntax q => IsCollection(q.Right),
            AliasQualifiedNameSyntax aq => IsCollection(aq.Name),
            GenericNameSyntax g => Names.Contains(g.Identifier.Text),
            _ => false
        };
    }

    public static class DomainModelSignalExtractor
    {
        // SetOnce: mutable by declaration (private set, non-readonly private field) but only assigned in constructors.
        // Many: the member holds many values (array / collection / dictionary, read-only ones included).
        private readonly record struct StateMember(string Name, string TypeName, bool Mutable, bool Injected, bool SetOnce = false, bool Many = false);

        private static readonly HashSet<string> CrudVerbs = new(StringComparer.Ordinal)
        {
            "Add", "Get", "Find", "Update", "Remove", "Delete", "List", "Save", "Insert", "Query", "Exists"
        };

        private static readonly HashSet<string> MutableCollections = new(StringComparer.Ordinal)
        {
            "List", "HashSet", "Dictionary", "ConcurrentDictionary", "SortedSet", "SortedDictionary",
            "SortedList", "Queue", "Stack", "LinkedList", "ConcurrentBag", "ConcurrentQueue",
            "ConcurrentStack", "ISet", "IList", "IDictionary", "ICollection", "Collection",
            "ObservableCollection"
        };

        // Parameter types that never count as domain types (see LooksLikeDomainType).
        private static readonly HashSet<string> NonDomainTypes = new(StringComparer.Ordinal)
        {
            "Guid", "DateTime", "DateTimeOffset", "TimeSpan", "DateOnly", "TimeOnly",
            "CancellationToken", "Uri", "Type", "Object", "Action", "Func", "Exception",
            "Decimal", "String", "Int32", "Int64", "Boolean", "Double", "Single", "Byte", "Char"
        };

        private static readonly HashSet<string> TemporalTypes = new(StringComparer.Ordinal)
        {
            "DateTime", "DateTimeOffset", "TimeSpan", "DateOnly", "TimeOnly"
        };

        public static DomainModelSignals Extract(
            TypeDeclarationSyntax type,
            IReadOnlyDictionary<string, DomainEventInfo>? domainEvents = null)
        {
            string ownName = type.Identifier.Text;
            var evidence = DomainEventTypeCollector.EvidenceFor(domainEvents, ownName);
            var eventInfo = DomainEventTypeCollector.InfoFor(domainEvents, ownName);

            var state = GetStateMembers(type).ToList();
            var publicMethods = GetPublicMethods(type).ToList();

            bool stateless = state.All(s => s.Injected);

            int domainTypes = publicMethods
                .SelectMany(m => m.ParameterList.Parameters)
                .Where(p => p.Type != null)
                .SelectMany(p => TypeNamesIn(p.Type!))
                .Where(n => n != ownName)
                .Where(LooksLikeDomainType)
                .Distinct()
                .Count();

            int crud = publicMethods.Count(m => IsCrudName(m.Identifier.Text));
            int queryCount = publicMethods.Count(m => IsQueryVerbName(m.Identifier.Text));
            double queryRatio = publicMethods.Count == 0 ? 0 : queryCount / (double)publicMethods.Count;

            double factoryRatio = publicMethods.Count == 0
                ? 0
                : publicMethods.Count(m => CreatesOtherType(m, ownName)) / (double)publicMethods.Count;

            int selfReturning = publicMethods.Count(m =>
                !m.Modifiers.Any(SyntaxKind.StaticKeyword) &&
                UnwrappedReturnName(m.ReturnType) == ownName &&
                (ReturnsNewInstanceOf(m, ownName) ||
                 ReturnedExpressions(m).Any(e => Unparen(e) is WithExpressionSyntax)));

            bool repoInterface = type.BaseList?.Types.Any(t =>
            {
                string n = TypeName(t.Type);
                return n.EndsWith("Repository") || n.EndsWith("RepositoryBase");
            }) ?? false;

            return new DomainModelSignals(
                HasIdentity: HasIdentity(type, ownName),
                HasOtherIdAttribute: state.Any(s => IdNaming.IsOtherIdName(s.Name, ownName)),
                StateMemberCount: state.Count,
                HasStructuralEquality: HasStructuralEquality(type),
                EventEvidence: evidence,
                HasEventName: DomainEventTypeCollector.HasEventName(ownName),
                HasOccurrenceTime: state.Any(s => TemporalTypes.Contains(s.TypeName)),
                HasIdMember: state.Any(s => IdNaming.IsIdName(s.Name)),
                IsImmutableOrSetOnce: state.Count > 0 && state.All(s => !s.Mutable || s.SetOnce),
                HasStateChangingMethods: state.Any(m => AssignedOutsideConstructors(type, m.Name)),
                HasPublisher: eventInfo?.HasPublisher ?? false,
                HasSubscriber: eventInfo?.HasSubscriber ?? false,
                IsMarkedAsEvent: evidence.HasFlag(DomainEventEvidence.MarkerType),
                IsStateless: stateless,
                DomainTypesInPublicParams: domainTypes,
                ImplementsRepositoryInterface: repoInterface,
                CrudMethodCount: crud,
                QueryVerbMethodCount: queryCount,
                QueryVerbRatio: queryRatio,
                FactoryMethodRatio: factoryRatio,
                SelfReturningMethods: selfReturning,
                NameKind: GetNameKind(ownName),
                HasOtherIdCollection: state.Any(s =>
                    IdNaming.IsOtherIdName(s.Name, ownName) &&
                    (s.Many || (IdNaming.TryParse(s.Name, out _, out var plural) && plural))));
        }

        // ------------------------------------------------------------ identity / equality

        private static bool HasIdentity(TypeDeclarationSyntax type, string ownName)
        {
            bool Match(string n) => n == "Id" || n == ownName + "Id";

            bool props = type.Members.OfType<PropertyDeclarationSyntax>()
                .Any(p => !p.Modifiers.Any(SyntaxKind.StaticKeyword) && Match(p.Identifier.Text));

            bool fields = type.Members.OfType<FieldDeclarationSyntax>()
                .Any(f => !f.Modifiers.Any(SyntaxKind.StaticKeyword) &&
                          f.Declaration.Variables.Any(v => Match(v.Identifier.Text)));

            bool recordParam = type is RecordDeclarationSyntax { ParameterList: { } pl } &&
                               pl.Parameters.Any(p => Match(p.Identifier.Text));

            return props || fields || recordParam;
        }

        private static bool HasStructuralEquality(TypeDeclarationSyntax type)
        {
            if (type is RecordDeclarationSyntax || type is StructDeclarationSyntax) return true;

            var overridden = type.Members.OfType<MethodDeclarationSyntax>()
                .Where(m => m.Modifiers.Any(SyntaxKind.OverrideKeyword))
                .Select(m => m.Identifier.Text)
                .ToHashSet();
            bool overrides = overridden.Contains("Equals") && overridden.Contains("GetHashCode");

            bool equatable = type.BaseList?.Types.Any(t => TypeName(t.Type) == "IEquatable") ?? false;

            return overrides || equatable;
        }

        // ------------------------------------------------------------ state

        private static IEnumerable<StateMember> GetStateMembers(TypeDeclarationSyntax type)
        {
            // record primary-constructor parameters are init-only properties
            if (type is RecordDeclarationSyntax { ParameterList: { } rpl })
            {
                foreach (var p in rpl.Parameters)
                {
                    if (p.Type is null) continue;
                    yield return new StateMember(p.Identifier.Text, TypeName(p.Type), IsMutableCollection(p.Type), false,
                                                 Many: CollectionTypes.IsCollection(p.Type));
                }
            }

            foreach (var p in type.Members.OfType<PropertyDeclarationSyntax>())
            {
                if (p.Modifiers.Any(SyntaxKind.StaticKeyword) || p.ExplicitInterfaceSpecifier != null) continue;
                if (p.ExpressionBody != null || p.AccessorList is null) continue;   // computed property

                var accessors = p.AccessorList.Accessors;
                bool isAuto = accessors.Any(a => a.Body == null && a.ExpressionBody == null);
                if (!isAuto) continue;                                               // explicit bodies => computed

                var setter = accessors.FirstOrDefault(a => a.IsKind(SyntaxKind.SetAccessorDeclaration));
                bool hasSet = setter != null;
                bool collection = IsMutableCollection(p.Type);
                string tn = TypeName(p.Type);
                bool injected = !hasSet && !collection && LooksLikeDependency(tn);
                bool setOnce = hasSet && !collection &&
                               setter!.Modifiers.Any(SyntaxKind.PrivateKeyword) &&
                               !AssignedOutsideConstructors(type, p.Identifier.Text);

                yield return new StateMember(p.Identifier.Text, tn, hasSet || collection, injected, setOnce,
                                             CollectionTypes.IsCollection(p.Type));
            }

            foreach (var f in type.Members.OfType<FieldDeclarationSyntax>())
            {
                if (f.Modifiers.Any(SyntaxKind.StaticKeyword) || f.Modifiers.Any(SyntaxKind.ConstKeyword)) continue;

                bool readOnly = f.Modifiers.Any(SyntaxKind.ReadOnlyKeyword);
                bool collection = IsMutableCollection(f.Declaration.Type);
                string tn = TypeName(f.Declaration.Type);
                bool injected = readOnly && !collection && LooksLikeDependency(tn);
                bool isPrivate = !f.Modifiers.Any(m => m.IsKind(SyntaxKind.PublicKeyword) ||
                                                       m.IsKind(SyntaxKind.ProtectedKeyword) ||
                                                       m.IsKind(SyntaxKind.InternalKeyword));

                foreach (var v in f.Declaration.Variables)
                {
                    bool setOnce = !readOnly && !collection && isPrivate &&
                                   !AssignedOutsideConstructors(type, v.Identifier.Text);
                    yield return new StateMember(v.Identifier.Text, tn, !readOnly || collection, injected, setOnce,
                                                 CollectionTypes.IsCollection(f.Declaration.Type));
                }
            }
        }

        private static bool AssignedOutsideConstructors(TypeDeclarationSyntax type, string member)
        {
            static bool Targets(ExpressionSyntax e, string name) =>
                (e is IdentifierNameSyntax id && id.Identifier.Text == name) ||
                (e is MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } ma && ma.Name.Identifier.Text == name);

            foreach (var node in type.DescendantNodes())
            {
                ExpressionSyntax? target = node switch
                {
                    AssignmentExpressionSyntax a when a.Parent is not InitializerExpressionSyntax => a.Left,
                    PrefixUnaryExpressionSyntax pre when pre.IsKind(SyntaxKind.PreIncrementExpression) ||
                                                         pre.IsKind(SyntaxKind.PreDecrementExpression) => pre.Operand,
                    PostfixUnaryExpressionSyntax post when post.IsKind(SyntaxKind.PostIncrementExpression) ||
                                                           post.IsKind(SyntaxKind.PostDecrementExpression) => post.Operand,
                    _ => null
                };
                if (target is null || !Targets(target, member)) continue;
                if (node.FirstAncestorOrSelf<TypeDeclarationSyntax>() != type) continue;      // nested type
                if (node.FirstAncestorOrSelf<ConstructorDeclarationSyntax>() is null) return true;
            }
            return false;
        }

        private static bool IsMutableCollection(TypeSyntax t) =>
            t is ArrayTypeSyntax || MutableCollections.Contains(TypeName(t));

        private static bool LooksLikeDependency(string typeName) =>
            Regex.IsMatch(typeName, "^I[A-Z]") ||
            typeName.EndsWith("Service") || typeName.EndsWith("Repository") ||
            typeName.EndsWith("Factory") || typeName.EndsWith("Logger") ||
            typeName.EndsWith("Context") || typeName.EndsWith("Client") ||
            typeName.EndsWith("Provider") || typeName.EndsWith("Handler") ||
            typeName.EndsWith("Mediator") || typeName.EndsWith("Bus");

        // ------------------------------------------------------------ methods

        private static IEnumerable<MethodDeclarationSyntax> GetPublicMethods(TypeDeclarationSyntax type) =>
            type.Members.OfType<MethodDeclarationSyntax>()
                .Where(m => m.Modifiers.Any(SyntaxKind.PublicKeyword))
                .Where(m => !(m.Modifiers.Any(SyntaxKind.OverrideKeyword) &&
                              (m.Identifier.Text is "ToString" or "Equals" or "GetHashCode")));

        private static bool IsCrudName(string name)
        {
            if (name.EndsWith("Async")) name = name.Substring(0, name.Length - "Async".Length);
            var m = Regex.Match(name, "^[A-Z][a-z0-9]*");
            return m.Success && CrudVerbs.Contains(m.Value);
        }

        private static bool IsQueryVerbName(string name)
        {
            if (name.EndsWith("Async")) name = name.Substring(0, name.Length - "Async".Length);
            var m = Regex.Match(name, "^[A-Z][a-z0-9]*");
            return m.Success && (m.Value is "Get" or "Find" or "Update");
        }

        private static bool CreatesOtherType(MethodDeclarationSyntax m, string ownName)
        {
            string ret = UnwrappedReturnName(m.ReturnType);
            if (ret is "void" or "bool" or "string" or "int" or "long" or "double" or "decimal" or "object")
                return false;
            if (ret == ownName) return false;
            return ReturnsNewInstanceOf(m, ret);
        }

        private static string UnwrappedReturnName(TypeSyntax t)
        {
            if (t is QualifiedNameSyntax q) return UnwrappedReturnName(q.Right);

            if (t is GenericNameSyntax g &&
                (g.Identifier.Text is "Task" or "ValueTask") &&
                g.TypeArgumentList.Arguments.Count == 1)
                return TypeName(g.TypeArgumentList.Arguments[0]);

            string n = TypeName(t);
            return n is "Task" or "ValueTask" ? "void" : n;
        }

        private static IEnumerable<ExpressionSyntax> ReturnedExpressions(MethodDeclarationSyntax m)
        {
            if (m.ExpressionBody != null) yield return m.ExpressionBody.Expression;

            if (m.Body != null)
            {
                foreach (var r in m.Body.DescendantNodes().OfType<ReturnStatementSyntax>())
                    if (r.Expression != null) yield return r.Expression;
            }
        }

        // True if the method returns `new T(...)`, `new(...)`, Task.FromResult(new T(...)),
        // or a local variable that was initialised that way.
        private static bool ReturnsNewInstanceOf(MethodDeclarationSyntax m, string typeName)
        {
            var returned = ReturnedExpressions(m).ToList();
            if (returned.Count == 0) return false;

            var createdLocals = new HashSet<string>();
            if (m.Body != null)
            {
                foreach (var v in m.Body.DescendantNodes().OfType<VariableDeclaratorSyntax>())
                    if (v.Initializer?.Value is { } init && IsCreation(init, typeName))
                        createdLocals.Add(v.Identifier.Text);
            }

            return returned.Any(e =>
                IsCreation(e, typeName) ||
                (Unparen(e) is IdentifierNameSyntax id && createdLocals.Contains(id.Identifier.Text)));
        }

        private static bool IsCreation(ExpressionSyntax? e, string typeName)
        {
            if (e is null) return false;
            e = Unparen(e);

            switch (e)
            {
                case ObjectCreationExpressionSyntax oc:
                    return TypeName(oc.Type) == typeName;
                case ImplicitObjectCreationExpressionSyntax:
                    return true;
                case InvocationExpressionSyntax inv
                    when inv.Expression is MemberAccessExpressionSyntax ma && ma.Name.Identifier.Text == "FromResult":
                    return inv.ArgumentList.Arguments.Any(a => IsCreation(a.Expression, typeName));
                default:
                    return false;
            }
        }

        private static ExpressionSyntax Unparen(ExpressionSyntax e)
        {
            while (e is ParenthesizedExpressionSyntax p) e = p.Expression;
            return e;
        }

        // ------------------------------------------------------------ names / types

        private static NameKind GetNameKind(string name) =>
            name.EndsWith("Repository") ? NameKind.Repository :
            name.EndsWith("Factory") ? NameKind.Factory :
            name.EndsWith("Service") ? NameKind.Service :
            NameKind.None;

        private static bool LooksLikeDomainType(string n) =>
            !NonDomainTypes.Contains(n) &&
            !Regex.IsMatch(n, "^I[A-Z]") &&
            !n.EndsWith("Exception") &&
            !n.EndsWith("Attribute");

        private static string TypeName(TypeSyntax t) => t switch
        {
            GenericNameSyntax g => g.Identifier.Text,
            IdentifierNameSyntax i => i.Identifier.Text,
            QualifiedNameSyntax q => TypeName(q.Right),
            AliasQualifiedNameSyntax aq => TypeName(aq.Name),
            NullableTypeSyntax nt => TypeName(nt.ElementType),
            PredefinedTypeSyntax pt => pt.Keyword.Text,
            ArrayTypeSyntax at => TypeName(at.ElementType) + "[]",
            _ => t.ToString()
        };

        // Simple type names referenced by a type, including generic arguments but not the
        // generic type itself (so Task<Human?> -> Human, List<Guid> -> Guid, System.Guid -> Guid).
        private static IEnumerable<string> TypeNamesIn(TypeSyntax t)
        {
            switch (t)
            {
                case IdentifierNameSyntax id:
                    yield return id.Identifier.Text;
                    break;
                case QualifiedNameSyntax q:
                    foreach (var n in TypeNamesIn(q.Right)) yield return n;
                    break;
                case GenericNameSyntax g:
                    foreach (var arg in g.TypeArgumentList.Arguments)
                        foreach (var n in TypeNamesIn(arg)) yield return n;
                    break;
                case NullableTypeSyntax nt:
                    foreach (var n in TypeNamesIn(nt.ElementType)) yield return n;
                    break;
                case ArrayTypeSyntax at:
                    foreach (var n in TypeNamesIn(at.ElementType)) yield return n;
                    break;
            }
        }
    }
}