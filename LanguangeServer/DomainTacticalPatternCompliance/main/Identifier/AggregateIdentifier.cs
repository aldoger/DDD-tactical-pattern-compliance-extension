using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using DomainTacticalPatternCompliance.main.Identifier;
using DomainTacticalPatternCompliance.main.StructureInfo;
using DomainTacticalPatternCompliance.Main.StructureInfo;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace DomainTacticalPatternCompliance.Main.Identifier
{
    // =====================================================================================
    //  Identifikasi aggregate berdasarkan Iliopoulos (2025), Bab 4, varian DOMAIN-ONLY:
    //
    //   Fase 1  ClusteringGraph awal   : REFERENCE / VALUE / EMBEDDED, dari field & properti entity
    //   Fase 2  Graph enhancement      : OWNERSHIP, dari CreationRecord yang ditemukan di isi method
    //   Fase 3  Clustering             : Strict Aggregate Clustering (SAC)
    //
    //  Bagian yang BUKAN dari paper ditandai [EKSTENSI].
    //
    //  [PENYEDERHANAAN] Coupling score dan edge COUPLED (paper, Fase 3) tidak dihitung, karena SAC hanya
    //    menyatukan node lewat OWNERSHIP, EMBEDDED, dan VALUE. Isi cluster tidak berubah; hanya pemilihan root
    //    saat seri yang kini memakai bobot bawaan edge, bukan skor coupling.
    //
    //  [PENYEDERHANAAN] Call graph (paper, Fase 1) tidak dibangun. Tanpa coupling score, call graph hanya
    //    dibutuhkan untuk menemukan CreationRecord, dan itu cukup dengan membaca isi setiap method satu kali
    //    (lihat MethodScanner). Fase 1–3 di sini = Fase 2–4 di paper.
    //
    //  [EKSTENSI] OWNERSHIP juga dari pembuatan lewat perantara: method entity yang memanggil
    //    factory class, interface factory, atau static factory method entity lain
    //    (AggregateIdentifierOptions.DelegatedCreationAsOwnership).
    //    Membuat wadah kosong (new List<CreditCard>()) TIDAK dihitung: yang dibuat List, bukan CreditCard.
    //
    //  [EKSTENSI] Fase 2 juga mengisi informasi akses di DomainModelList:
    //    DomainService.DomainModelInvolved, Repository.AccessedDomainModels, Repository.AccessedType
    //    (lihat DomainModelAccessResolver). Menggantikan DomainModelIdentifier.ResolveDomainModelReferences.
    // =====================================================================================


    public readonly record struct CreationRecord(string Creator, string Created, string FoundIn, bool FromFactory = false);

    public sealed class AggregateIdentifierOptions
    {
        /// Factory class yang membuat beberapa entity dalam satu method dianggap bukti OWNERSHIP:
        /// entity yang dikembalikan → entity lain yang ikut dibuat.
        public bool FactoryCreationAsOwnership { get; init; } = true;

        /// [EKSTENSI] Method entity yang membuat entity lain LEWAT PERANTARA juga dianggap bukti OWNERSHIP:
        ///   - method factory class:            _creditCardFactory.Create(...), CreditCardFactory.Create(...)
        ///   - lewat interface factory (DI):    ICreditCardFactory.Create(...)  (diimplementasikan factory class)
        ///   - static factory method entity:    CreditCard.Create(...)
        /// Yang dicatat adalah entity di TIPE KEMBALIAN method itu (CreditCard, Task&lt;CreditCard&gt;,
        /// List&lt;CreditCard&gt;), dan — bila isi method-nya bisa dibaca — hanya bila method itu memang
        /// membuatnya (bukan sekadar mencari / mengembalikan objek yang sudah ada).
        /// Method INSTANCE entity lain (order.CreateInvoice()) tidak dihitung: yang membuat adalah Order.
        public bool DelegatedCreationAsOwnership { get; init; } = true;

        /// juga dari parameter method entity ("field or method argument", paper 4.2.2).
        public bool MethodParameterAsReference { get; init; } = true;

        /// false (bawaan): node value object & enum dibuat PER PEMILIK, mis. "Money@Product" dan
        /// "Money@Payment". Instance VO selalu milik satu entity, jadi tipe VO yang dipakai banyak entity
        /// tidak boleh menyatukan entity-entity itu lewat edge kuat (EMBEDDED/VALUE) di SAC.
        /// true: satu node per tipe, persis seperti graf di paper.
        public bool ShareValueObjectNodes { get; init; } = false;
    }


    /// Domain model yang diakses sebuah repository / domain service.
    /// LANGSUNG: hanya yang disebut di method class itu sendiri (termasuk helper privatnya), tanpa isi method
    /// class lain. Cocok untuk cek kepatuhan, mis. "domain service hanya memakai aggregate root".

    public sealed record DomainModelAccessInfo(
        string Owner,
        string Kind,
        string? PrimaryType,
        IReadOnlyList<string> Entities,
        IReadOnlyList<string> ValueObjects,
        IReadOnlyList<string> DomainClasses);

    /// Many = true bila member menyimpan BANYAK ID: nama berakhiran "Ids" (LoanItemIds) atau tipenya koleksi/array.
    public readonly record struct IdReference(string FromEntity, string ToEntity, string Member, bool Many = false);

    /// Referensi BERARAH yang disimpan entity: field/properti <c>Member</c> milik <c>FromEntity</c>
    /// menyimpan objek <c>ToEntity</c> (ViaId = false) atau ID-nya (ViaId = true). Dipakai untuk C19.
    /// Many = true bila yang disimpan banyak (List&lt;LoanItem&gt;, LoanItemIds, Guid[] ...).
    public readonly record struct EntityReference(string FromEntity, string ToEntity, string Member, bool ViaId, bool Many = false);

    public sealed class AggregateCandidate
    {
        public string? Root { get; init; }
        public string RootReason { get; init; } = "";
        public List<string> Entities { get; init; } = new();
        public List<string> ValueObjects { get; init; } = new();
        public List<string> Enums { get; init; } = new();
        public List<string> Warnings { get; init; } = new();
        public IEnumerable<string> Members => Entities.Concat(ValueObjects).Concat(Enums);
        public Dictionary<string, AggregateType> MemberTypes { get; init; } = new();
        public AggregateType? TypeOf(string member) => MemberTypes.TryGetValue(member, out var t) ? t : null;
        public IEnumerable<string> Parts => MemberTypes.Where(kv => kv.Value == AggregateType.AGGREGATE_PART).Select(kv => kv.Key);
    }

    public sealed class AggregateIdentificationResult
    {
        public ClusteringGraph InitialGraph { get; init; } = new();
        public ClusteringGraph EnhancedGraph { get; init; } = new();
        public List<CreationRecord> CreationRecords { get; init; } = new();
        public List<string> OwnershipLog { get; init; } = new();
        public List<IdReference> IdReferences { get; init; } = new();
        public List<AggregateCandidate> StrictAggregates { get; init; } = new();
        public List<EntityReference> EntityReferences { get; init; } = new();
        public List<DomainModelAccessInfo> DomainModelAccess { get; init; } = new();

        public IReadOnlyDictionary<string, IReadOnlyList<string>> RepositoryAccess { get; init; } = NoEntries;

        public IReadOnlyDictionary<string, IReadOnlyList<string>> FactoryCreation { get; init; } = NoEntries;

        public IReadOnlyList<string> RepositoriesAccessing(string type) => Lookup(RepositoryAccess, type);
        public IReadOnlyList<string> FactoriesCreating(string type) => Lookup(FactoryCreation, type);

        private static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> NoEntries =
            new Dictionary<string, IReadOnlyList<string>>();

        private static IReadOnlyList<string> Lookup(IReadOnlyDictionary<string, IReadOnlyList<string>> map, string type) =>
            map.TryGetValue(DomainContext.TypeOf(type), out var l) ? l : Array.Empty<string>();

        public string ToReport()
        {
            var sb = new StringBuilder();
            void Header(string t) { sb.AppendLine(); sb.AppendLine(new string('═', 72)); sb.AppendLine(t); sb.AppendLine(new string('═', 72)); }

            Header("FASE 1 — ClusteringGraph awal");
            sb.AppendLine($"Node: [{string.Join(", ", InitialGraph.Nodes)}]");
            foreach (var e in InitialGraph.Edges.OrderBy(e => e.Type).ThenBy(e => e.A).ThenBy(e => e.B))
                sb.AppendLine($"  {e.Type.ToText(),-10} {e.A} — {e.B}   ({e.Reason})");
            if (EntityReferences.Count > 0)
            {
                sb.AppendLine("Referensi berarah yang disimpan entity (dipakai C19; referensi ID BUKAN edge — DDD menganjurkan antar-aggregate lewat ID):");
                foreach (var r in EntityReferences)
                    sb.AppendLine($"  {r.FromEntity}.{r.Member} → {r.ToEntity}   [{(r.ViaId ? "ID" : "objek")}{(r.Many ? ", banyak" : "")}]");
            }

            Header("FASE 2 — Graph enhancement");
            sb.AppendLine("OWNERSHIP dari CreationRecord:");
            if (OwnershipLog.Count == 0) sb.AppendLine("  (tidak ada)");
            foreach (var l in OwnershipLog) sb.AppendLine("  " + l);
            sb.AppendLine("\nGraf akhir:");
            foreach (var e in EnhancedGraph.Edges.OrderBy(e => e.Type).ThenBy(e => e.A).ThenBy(e => e.B))
                sb.AppendLine($"  {e.Type.ToText(),-10} {e.A} — {e.B}   w={e.Weight:0.###}");

            if (DomainModelAccess.Count > 0)
            {
                static string Join(IReadOnlyList<string> xs) => xs.Count > 0 ? string.Join(", ", xs) : "-";
                sb.AppendLine("\n[EKSTENSI] Akses domain model (method class itu sendiri):");
                foreach (var a in DomainModelAccess)
                {
                    sb.AppendLine($"  {a.Owner} ({a.Kind})" + (a.PrimaryType != null ? $"   tipe utama: {a.PrimaryType}" : ""));
                    sb.AppendLine($"     entity      : {Join(a.Entities)}");
                    if (a.ValueObjects.Count > 0) sb.AppendLine($"     value obj   : {Join(a.ValueObjects)}");
                    if (a.DomainClasses.Count > 0) sb.AppendLine($"     domain class: {Join(a.DomainClasses)}");
                }
            }

            Header("FASE 3 — Strict Aggregate Clustering (SAC)");
            PrintCandidates(sb, StrictAggregates);
            return sb.ToString();
        }

        private static void PrintCandidates(StringBuilder sb, List<AggregateCandidate> list)
        {
            int i = 1;
            foreach (var a in list)
            {
                string Tagged(IEnumerable<string> xs) => string.Join(", ", xs.Select(x => a.TypeOf(x) is { } t ? $"{x} [{t.ToText()}]" : x));
                sb.AppendLine($"  Aggregate {i++}: root = {a.Root ?? "-"} ({a.RootReason})");
                sb.AppendLine($"     entity   : {(a.Entities.Count > 0 ? Tagged(a.Entities) : "-")}");
                if (a.ValueObjects.Count > 0) sb.AppendLine($"     value obj: {Tagged(a.ValueObjects)}");
                if (a.Enums.Count > 0) sb.AppendLine($"     enum     : {Tagged(a.Enums)}");
                foreach (var w in a.Warnings) sb.AppendLine($"     ⚠ {w}");
            }
        }
    }

    // =====================================================================================
    //  Pintu masuk
    // =====================================================================================

    public class AggregateIdentifier
    {
        private readonly Compilation _compilation;
        private readonly AggregateIdentifierOptions _options;
        public AggregateIdentifier(Compilation compilation, AggregateIdentifierOptions? options = null)
        {
            _compilation = compilation;
            _options = options ?? new AggregateIdentifierOptions();
        }

        public AggregateIdentificationResult Identify(DomainModelList dms)
        {
            var ctx = new DomainContext(dms, _compilation);

            // Fase 1: graf awal dari field & properti entity
            var graph = ClusteringGraphInitializer.Build(ctx, _options, out var idRefs, out var entityRefs);
            var initial = graph.Clone();

            // Fase 2: baca isi method → OWNERSHIP, sekaligus akses domain model milik domain service & repository
            var scanner = new MethodScanner(ctx, _options);
            var creations = scanner.FindCreations();
            var ownershipLog = GraphEnhancer.Enhance(graph, creations);
            var access = DomainModelAccessResolver.FillAccessedModels(dms, ctx, scanner);
            DomainModelAccessResolver.FillRepositoryType(dms, ctx, access);

            // Fase 3
            var sac = StrictAggregateClustering.Cluster(graph);

            return new AggregateIdentificationResult
            {
                RepositoryAccess = ctx.RepositoryAccessSnapshot(),
                FactoryCreation = ctx.FactoryCreationSnapshot(),
                InitialGraph = initial,
                EnhancedGraph = graph,
                CreationRecords = creations,
                OwnershipLog = ownershipLog,
                IdReferences = idRefs,
                EntityReferences = entityRefs,
                DomainModelAccess = access,
                StrictAggregates = sac.Select(c => Describe(c, graph, ctx)).OrderByDescending(a => a.Members.Count()).ThenBy(a => a.Root).ToList()
            };
        }

        // ---------------------------------------------------------------- deskripsi cluster

        private static AggregateCandidate Describe(HashSet<string> cluster, ClusteringGraph g, DomainContext ctx)
        {
            var entities = cluster.Where(ctx.IsEntity).OrderBy(x => x, StringComparer.Ordinal).ToList();
            var vos = cluster.Where(ctx.IsValueObject).Select(DomainContext.TypeOf).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList();
            var enums = cluster.Where(x => !ctx.IsEntity(x) && !ctx.IsValueObject(x)).Select(DomainContext.TypeOf).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList();

            string? root = null;
            string reason = "tanpa entity";
            var warnings = new List<string>();

            if (entities.Count > 0)
            {
                var ownInCluster = g.Edges.Where(e => e.Type == EdgeType.Ownership && cluster.Contains(e.A) && cluster.Contains(e.B)).ToList();
                int Creates(string e) => ownInCluster.Count(x => x.Owner == e);
                bool IsCreated(string e) => ownInCluster.Any(x => x.Other(x.Owner!) == e);
                double Degree(string e) => g.EdgesOf(e).Where(x => cluster.Contains(x.Other(e))).Sum(x => x.Weight);

                // root: tidak dibuat oleh entity lain di cluster → paling banyak membuat → derajat terbesar → nama
                // (derajat = jumlah bobot bawaan edge di dalam cluster, lihat EdgeTypeInfo.Baseline)
                root = entities
                    .OrderBy(e => IsCreated(e) ? 1 : 0)
                    .ThenByDescending(Creates)
                    .ThenByDescending(Degree)
                    .ThenBy(e => e, StringComparer.Ordinal)
                    .First();

                reason = entities.Count == 1 ? "satu-satunya entity"
                       : Creates(root) > 0 ? $"mengendalikan siklus hidup {string.Join(", ", ownInCluster.Where(x => x.Owner == root).Select(x => x.Other(root)))}"
                       : "derajat terbesar di cluster";
            }
            else warnings.Add("cluster tanpa entity (hanya value object/enum)");

            var memberTypes = new Dictionary<string, AggregateType>();
            if (root != null)
                foreach (var m in entities.Concat(vos).Concat(enums))
                    memberTypes[m] = m == root ? AggregateType.AGGREGATE_ROOT : AggregateType.AGGREGATE_PART;

            return new AggregateCandidate
            {
                Root = root,
                RootReason = reason,
                Entities = entities,
                ValueObjects = vos,
                Enums = enums,
                Warnings = warnings,
                MemberTypes = memberTypes
            };
        }
    }

    // =====================================================================================
    //  Konteks domain: siapa entity, VO, enum, repository; SemanticModel per syntax tree
    // =====================================================================================

    internal sealed class DomainContext
    {
        private readonly Compilation _compilation;
        private readonly Dictionary<SyntaxTree, SemanticModel> _models = new();
        private readonly Dictionary<string, ClassStructureInfo> _classes = new(StringComparer.Ordinal);
        private readonly Dictionary<string, List<string>> _repoAccess = new(StringComparer.Ordinal);
        private readonly Dictionary<string, List<string>> _factoryCreated = new(StringComparer.Ordinal);
        private readonly Dictionary<string, Dictionary<string, int>> _repoSignatureHits = new(StringComparer.Ordinal);
        private readonly Dictionary<ISymbol, List<string>> _implementations = new(SymbolEqualityComparer.Default);
        private static readonly IReadOnlyDictionary<string, int> NoHits = new Dictionary<string, int>();
        public IReadOnlyDictionary<string, IReadOnlyList<string>> RepositoryAccessSnapshot() => Freeze(_repoAccess);
        public IReadOnlyDictionary<string, IReadOnlyList<string>> FactoryCreationSnapshot() => Freeze(_factoryCreated);
        public HashSet<string> Entities { get; } = new(StringComparer.Ordinal);
        public HashSet<string> ValueObjects { get; } = new(StringComparer.Ordinal);
        public HashSet<string> Enums { get; } = new(StringComparer.Ordinal);
        public HashSet<string> DomainServices { get; } = new(StringComparer.Ordinal);
        public HashSet<string> FactoryClasses { get; } = new(StringComparer.Ordinal);
        public HashSet<string> Repositories { get; } = new(StringComparer.Ordinal);

        private static IReadOnlyDictionary<string, IReadOnlyList<string>> Freeze(Dictionary<string, List<string>> map) =>
          map.ToDictionary(kv => kv.Key, kv => (IReadOnlyList<string>)kv.Value.ToArray(), StringComparer.Ordinal);

        private static void AddUnique(Dictionary<string, List<string>> map, string key, string value)
        {
            if (!map.TryGetValue(key, out var list)) map[key] = list = new List<string>();
            if (!list.Contains(value)) list.Add(value);
        }

        private IEnumerable<string> InstantiatedTypes(BaseMethodDeclarationSyntax decl)
        {
            SyntaxNode? body = (SyntaxNode?)decl.Body ?? decl.ExpressionBody;
            if (body == null) yield break;

            var sm = Model(decl.SyntaxTree);
            foreach (var creation in body.DescendantNodes().OfType<BaseObjectCreationExpressionSyntax>())
            {
                string? name = sm.GetTypeInfo(creation).Type?.Name;
                if (string.IsNullOrEmpty(name) && creation is ObjectCreationExpressionSyntax oc)
                    name = TypeNames(oc.Type).FirstOrDefault();
                if (!string.IsNullOrEmpty(name)) yield return name;
            }
        }


        public DomainContext(DomainModelList dms, Compilation compilation)
        {
            _compilation = compilation;

            foreach (var dm in dms.DomainModels)
            {
                ClassStructureInfo? info = dm switch
                {
                    Entity e => e.ClassInfo,
                    ValueObject v => v.ClassInfo,
                    DomainService s => s.ClassInfo,
                    Factory f when f.IsClass => f.ClassInfo,
                    Repository r => r.ClassInfo,
                    _ => null
                };
                if (info == null) continue;

                _classes.TryAdd(dm.Name, info);

                switch (dm)
                {
                    case Entity: Entities.Add(dm.Name); break;
                    case ValueObject: ValueObjects.Add(dm.Name); break;
                    case DomainService: DomainServices.Add(dm.Name); break;
                    case Factory: FactoryClasses.Add(dm.Name); break;
                    case Repository: Repositories.Add(dm.Name); break;
                }
            }

            foreach (var tree in compilation.SyntaxTrees)
                foreach (var en in tree.GetRoot().DescendantNodes().OfType<EnumDeclarationSyntax>())
                    Enums.Add(en.Identifier.Text);

            foreach (var repo in Repositories)
            {
                var hits = new Dictionary<string, int>(StringComparer.Ordinal);
                foreach (var m in _classes[repo].Methods)
                {
                    var names = m.MethodDeclaration.ParameterList.Parameters.SelectMany(p => TypeNames(p.Type))
                        .Concat(TypeNames(m.MethodDeclaration.ReturnType))
                        .Distinct(StringComparer.Ordinal)
                        .ToList();
                    foreach (var n in names.Where(Entities.Contains))
                        AddUnique(_repoAccess, n, repo);
                    foreach (var n in names.Where(x => Entities.Contains(x) || ValueObjects.Contains(x)))
                        hits[n] = hits.GetValueOrDefault(n) + 1;
                }
                _repoSignatureHits[repo] = hits;
            }

            foreach (var factory in FactoryClasses)
                foreach (var m in _classes[factory].Methods)
                {
                    var created = TypeNames(m.MethodDeclaration.ReturnType)
                        .Concat(InstantiatedTypes(m.MethodDeclaration))
                        .Where(n => Entities.Contains(n) || ValueObjects.Contains(n));
                    foreach (var n in created)
                        AddUnique(_factoryCreated, n, factory);
                }

            // factory method di entity / value object (DomainModelList.AddFactoryMethods): kunci = nama Factory, mis. "Order.AddLine"
            foreach (var fm in dms.DomainModels.OfType<Factory>().Where(f => f.IsMethod))
                foreach (var n in fm.ObjectCreatedType.Where(n => Entities.Contains(n) || ValueObjects.Contains(n)))
                    AddUnique(_factoryCreated, n, fm.Name);

            foreach (var name in DomainServices.Concat(Repositories).Concat(FactoryClasses))
            {
                var decl = _classes[name].ClassDeclaration;
                if (Model(decl.SyntaxTree).GetDeclaredSymbol(decl) is not { } sym) continue;
                foreach (var iface in sym.AllInterfaces)
                {
                    if (!_implementations.TryGetValue(iface, out var impls)) _implementations[iface] = impls = new List<string>();
                    if (!impls.Contains(name)) impls.Add(name);
                }
            }
        }

        public SemanticModel Model(SyntaxTree tree)
        {
            if (!_models.TryGetValue(tree, out var m))
                _models[tree] = m = _compilation.GetSemanticModel(tree);
            return m;
        }

        /// Nama node VO/enum milik entity tertentu: "Money@Product".
        public static string OwnedNode(string type, string owner) => $"{type}@{owner}";
        /// "Money@Product" → "Money"; nama lain dikembalikan apa adanya.
        public static string TypeOf(string node) { int i = node.IndexOf('@'); return i < 0 ? node : node[..i]; }

        public bool IsEntity(string n) => Entities.Contains(n);
        public bool IsValueObject(string n) => ValueObjects.Contains(TypeOf(n));
        public bool IsDomainClass(string n) => _classes.ContainsKey(n);
        public ClassStructureInfo? Class(string n) => _classes.TryGetValue(n, out var c) ? c : null;
        public IReadOnlyList<string> RepositoriesAccessing(string entity) =>
            _repoAccess.TryGetValue(entity, out var l) ? l : Array.Empty<string>();

        /// Entity/VO yang disebut di signature method repository, dengan jumlah method-nya.
        public IReadOnlyDictionary<string, int> RepositorySignatureHits(string repo) =>
            _repoSignatureHits.TryGetValue(repo, out var h) ? h : NoHits;

        /// Domain service / repository / factory class yang mengimplementasikan interface ini.
        public IReadOnlyList<string> ImplementationsOf(ISymbol iface) =>
            _implementations.TryGetValue(iface, out var l) ? l : Array.Empty<string>();

        /// Nama entity yang disebut dalam sebuah tipe simbol, termasuk argumen generic dan array.
        public IEnumerable<string> EntityNamesIn(ITypeSymbol? t) => NamesIn(t, Entities);
        public IEnumerable<string> EntityNamesIn(TypeSyntax? t) => TypeNames(t).Where(Entities.Contains);

        /// Sama seperti <see cref="EntityNamesIn(ITypeSymbol?)"/>, untuk value object.
        public IEnumerable<string> ValueObjectNamesIn(ITypeSymbol? t) => NamesIn(t, ValueObjects);
        public IEnumerable<string> ValueObjectNamesIn(TypeSyntax? t) => TypeNames(t).Where(ValueObjects.Contains);

        private static IEnumerable<string> NamesIn(ITypeSymbol? t, HashSet<string> names)
        {
            switch (t)
            {
                case null: yield break;
                case IArrayTypeSymbol arr:
                    foreach (var n in NamesIn(arr.ElementType, names)) yield return n;
                    break;
                case INamedTypeSymbol nt:
                    if (names.Contains(nt.Name)) yield return nt.Name;
                    foreach (var arg in nt.TypeArguments)
                        foreach (var n in NamesIn(arg, names)) yield return n;
                    break;
            }
        }

        /// Semua nama tipe dalam sebuah TypeSyntax (Task&lt;List&lt;Order?&gt;&gt; → Task, List, Order).
        public static IEnumerable<string> TypeNames(TypeSyntax? type)
        {
            switch (type)
            {
                case null: yield break;
                case IdentifierNameSyntax id: yield return id.Identifier.Text; break;
                case GenericNameSyntax g:
                    yield return g.Identifier.Text;
                    foreach (var a in g.TypeArgumentList.Arguments)
                        foreach (var n in TypeNames(a)) yield return n;
                    break;
                case QualifiedNameSyntax q: foreach (var n in TypeNames(q.Right)) yield return n; break;
                case AliasQualifiedNameSyntax aq: foreach (var n in TypeNames(aq.Name)) yield return n; break;
                case NullableTypeSyntax nt: foreach (var n in TypeNames(nt.ElementType)) yield return n; break;
                case ArrayTypeSyntax at: foreach (var n in TypeNames(at.ElementType)) yield return n; break;
                case RefTypeSyntax rt: foreach (var n in TypeNames(rt.Type)) yield return n; break;
                case TupleTypeSyntax tt:
                    foreach (var el in tt.Elements)
                        foreach (var n in TypeNames(el.Type)) yield return n;
                    break;
                case PredefinedTypeSyntax pt: yield return pt.Keyword.Text; break;
            }
        }

        public static bool IsPublic(MemberDeclarationSyntax m) => m.Modifiers.Any(SyntaxKind.PublicKeyword);

        /// Entity yang dirujuk lewat nama atribut ID: "ResidenceId", "_orderLineId", "LoanItemIds",
        /// juga bentuk jamak tak idiomatik "LoanItemsIds". Plural = nama berakhiran "Ids".
        public (string Entity, bool Plural)? IdReferenceTarget(string memberName)
        {
            if (!IdNaming.TryParse(memberName, out var stem, out var plural)) return null;
            foreach (var candidate in IdNaming.TargetCandidates(stem))
                if (Entities.Contains(candidate)) return (candidate, plural);
            return null;
        }
    }

    // =====================================================================================
    //  FASE 1 — ClusteringGraph awal
    // =====================================================================================

    internal static class ClusteringGraphInitializer
    {
        public static ClusteringGraph Build(DomainContext ctx, AggregateIdentifierOptions opt,
                                            out List<IdReference> idRefs, out List<EntityReference> entityRefs)
        {
            var g = new ClusteringGraph();
            idRefs = new List<IdReference>();
            entityRefs = new List<EntityReference>();
            var entities = ctx.Entities.OrderBy(x => x, StringComparer.Ordinal).ToList();
            foreach (var e in entities) g.AddNode(e);

            var refs = new List<(string From, string To, string Reason)>();

            foreach (var e in entities)
            {
                foreach (var (memberName, type) in StateMembers(ctx.Class(e)!.ClassDeclaration))
                {
                    bool many = CollectionTypes.IsCollection(type);   // List<LoanItem>, Guid[], IReadOnlyList<Guid>, ...

                    foreach (var t in DomainContext.TypeNames(type).Distinct())
                    {
                        string vnode = opt.ShareValueObjectNodes ? t : DomainContext.OwnedNode(t, e);
                        if (ctx.Enums.Contains(t))
                            g.SetEdge(e, vnode, EdgeType.Value, $"{e}.{memberName} bertipe enum");
                        else if (ctx.IsValueObject(t))
                            g.SetEdge(e, vnode, EdgeType.Embedded, $"{e}.{memberName} bertipe value object");
                        else if (ctx.IsEntity(t) && t != e)
                        {
                            refs.Add((e, t, $"{e}.{memberName}"));
                            entityRefs.Add(new EntityReference(e, t, memberName, ViaId: false, Many: many));
                        }
                    }

                    // referensi lewat ID: ResidenceId, _orderLineId (satu); OrderLineIds, List<Guid> OrderLineId (banyak)
                    if (ctx.IdReferenceTarget(memberName) is { } id && id.Entity != e)
                    {
                        bool idMany = id.Plural || many;
                        idRefs.Add(new IdReference(e, id.Entity, memberName, idMany));
                        entityRefs.Add(new EntityReference(e, id.Entity, memberName, ViaId: true, Many: idMany));
                    }
                }

                if (opt.MethodParameterAsReference)
                    foreach (var mi in ctx.Class(e)!.Methods.Where(x => DomainContext.IsPublic(x.MethodDeclaration)))
                        foreach (var p in mi.MethodDeclaration.ParameterList.Parameters)
                            foreach (var t in ctx.EntityNamesIn(p.Type).Where(t => t != e))
                                refs.Add((e, t, $"argumen {e}.{mi.MethodName}({p.Identifier.Text})"));
            }

            // REFERENCE hanya bila pasangan itu belum punya edge lain (seperti AssociationDetection)
            foreach (var r in refs)
                if (g.GetEdge(r.From, r.To) == null)
                    g.SetEdge(r.From, r.To, EdgeType.Reference, r.Reason);

            return g;
        }

        /// Field & properti instance (bukan static/const), termasuk properti terhitung.
        private static IEnumerable<(string Name, TypeSyntax Type)> StateMembers(ClassDeclarationSyntax cls)
        {
            foreach (var member in cls.Members)
            {
                switch (member)
                {
                    case FieldDeclarationSyntax f when !f.Modifiers.Any(SyntaxKind.StaticKeyword) && !f.Modifiers.Any(SyntaxKind.ConstKeyword):
                        foreach (var v in f.Declaration.Variables)
                            yield return (v.Identifier.Text, f.Declaration.Type);
                        break;
                    case PropertyDeclarationSyntax p when !p.Modifiers.Any(SyntaxKind.StaticKeyword):
                        yield return (p.Identifier.Text, p.Type);
                        break;
                }
            }
        }
    }

    // =====================================================================================
    //  FASE 2 — Pemindaian isi method & graph enhancement
    // =====================================================================================

    /// Domain model yang dipakai LANGSUNG oleh satu method: signature + isi method itu sendiri,
    /// tanpa isi method lain yang dipanggilnya.
    internal sealed class MethodUsage
    {
        public HashSet<string> Entities { get; } = new(StringComparer.Ordinal);
        public HashSet<string> ValueObjects { get; } = new(StringComparer.Ordinal);
        /// Domain service / repository / factory class LAIN yang dipanggil
        public HashSet<string> DomainClasses { get; } = new(StringComparer.Ordinal);

        public void UnionWith(MethodUsage other)
        {
            Entities.UnionWith(other.Entities);
            ValueObjects.UnionWith(other.ValueObjects);
            DomainClasses.UnionWith(other.DomainClasses);
        }
    }

    /// Method milik class domain yang isinya bisa dibaca.
    internal readonly record struct DomainMethod(ClassStructureInfo Class, BaseMethodDeclarationSyntax Decl);

    /// Pemanggilan yang mungkin membuat entity lewat perantara. Products = entity di tipe kembaliannya.
    /// Target = null bila isi method perantara tidak bisa dibaca; maka tipe kembaliannya dipercaya.
    internal readonly record struct FactoryCall(IReadOnlyList<string> Products, DomainMethod? Target, string Via);

    /// Hasil membaca isi SATU method.
    internal sealed class MethodScan
    {
        public MethodUsage Usage { get; } = new();
        /// Entity yang di-new di method ini
        public HashSet<string> Created { get; } = new(StringComparer.Ordinal);
        /// Method class domain yang dipanggil method ini
        public List<DomainMethod> Calls { get; } = new();
        public List<FactoryCall> FactoryCalls { get; } = new();
    }

    /// Membaca isi method class domain. Setiap method dibaca satu kali dan hasilnya disimpan.
    internal sealed class MethodScanner
    {
        private readonly DomainContext _ctx;
        private readonly AggregateIdentifierOptions _opt;
        private readonly Dictionary<SyntaxNode, MethodScan> _scans = new();

        public MethodScanner(DomainContext ctx, AggregateIdentifierOptions opt)
        {
            _ctx = ctx; _opt = opt;
        }

        /// CreationRecord dari semua method entity dan factory class, lalu constructor entity.
        public List<CreationRecord> FindCreations()
        {
            var records = new List<CreationRecord>();

            foreach (var cls in ClassesOf(_ctx.Entities))
                foreach (var m in cls.Methods)
                    AddEntityCreations(records, new DomainMethod(cls, m.MethodDeclaration));

            if (_opt.FactoryCreationAsOwnership)
                foreach (var cls in ClassesOf(_ctx.FactoryClasses))
                    foreach (var m in cls.Methods)
                        AddFactoryCreations(records, new DomainMethod(cls, m.MethodDeclaration), m.MethodDeclaration.ReturnType);

            foreach (var cls in ClassesOf(_ctx.Entities))
                foreach (var ctor in cls.ClassDeclaration.Members.OfType<ConstructorDeclarationSyntax>())
                    AddEntityCreations(records, new DomainMethod(cls, ctor));

            return records;
        }

        /// Domain model yang dipakai semua method sebuah class, tanpa isi method class lain.
        public MethodUsage UsageOf(string className)
        {
            var cls = _ctx.Class(className)!;
            var usage = new MethodUsage();
            foreach (var m in cls.Methods)
                usage.UnionWith(Scan(new DomainMethod(cls, m.MethodDeclaration)).Usage);
            usage.DomainClasses.Remove(className);
            return usage;
        }

        // ---------------------------------------------------------------- CreationRecord

        private void AddEntityCreations(List<CreationRecord> records, DomainMethod method)
        {
            string self = method.Class.ClassName;
            string foundIn = FullName(method);
            var scan = Scan(method);

            // entity A memanggil constructor entity B (paper 4.2.1)
            foreach (var created in scan.Created.Where(c => c != self))
                records.Add(new CreationRecord(self, created, foundIn));

            // [EKSTENSI] lewat perantara: factory class / interface factory / static factory method
            if (!_opt.DelegatedCreationAsOwnership) return;
            foreach (var call in scan.FactoryCalls)
            {
                var made = call.Target is { } target ? CreatedBy(target) : null;
                foreach (var product in call.Products)
                {
                    if (product == self) continue;                                // membuat dirinya sendiri
                    if (made != null && !made.Contains(product)) continue;        // hanya mencari / mengembalikan
                    records.Add(new CreationRecord(self, product, $"{foundIn} via {call.Via}", FromFactory: true));
                }
            }
        }

        /// Factory class yang membuat beberapa entity: produk (tipe kembalian) → entity lain yang ikut dibuat.
        private void AddFactoryCreations(List<CreationRecord> records, DomainMethod method, TypeSyntax returnType)
        {
            var created = CreatedBy(method);
            if (created.Count < 2) return;

            var product = _ctx.EntityNamesIn(returnType).FirstOrDefault(created.Contains);
            if (product == null) return;
            foreach (var other in created.Where(x => x != product))
                records.Add(new CreationRecord(product, other, FullName(method), FromFactory: true));
        }

        /// Entity yang dibuat sebuah method, termasuk lewat method domain yang dipanggilnya
        /// (mis. Create() memanggil helper privat Build()). Aman untuk pemanggilan yang berputar.
        private HashSet<string> CreatedBy(DomainMethod start)
        {
            var created = new HashSet<string>(StringComparer.Ordinal);
            var visited = new HashSet<SyntaxNode>();
            var pending = new Stack<DomainMethod>();
            pending.Push(start);
            while (pending.Count > 0)
            {
                var method = pending.Pop();
                if (!visited.Add(method.Decl)) continue;
                var scan = Scan(method);
                created.UnionWith(scan.Created);
                foreach (var call in scan.Calls) pending.Push(call);
                if (_opt.DelegatedCreationAsOwnership && _ctx.IsEntity(method.Class.ClassName))
                    foreach (var call in scan.FactoryCalls.Where(c => c.Target == null)) created.UnionWith(call.Products);
            }
            return created;
        }

        private static string FullName(DomainMethod m) =>
            $"{m.Class.ClassName}.{(m.Decl is MethodDeclarationSyntax md ? md.Identifier.Text : ".ctor")}";

        private IEnumerable<ClassStructureInfo> ClassesOf(IEnumerable<string> names) =>
            names.OrderBy(x => x, StringComparer.Ordinal).Select(n => _ctx.Class(n)!);

        // ---------------------------------------------------------------- membaca satu method

        private MethodScan Scan(DomainMethod method)
        {
            var (cls, decl) = method;
            if (_scans.TryGetValue(decl, out var scan)) return scan;
            _scans[decl] = scan = new MethodScan();

            // method entity selalu menyentuh entity-nya sendiri
            if (_ctx.IsEntity(cls.ClassName)) scan.Usage.Entities.Add(cls.ClassName);

            // tipe parameter dan tipe kembalian ikut dihitung sebagai "dipakai"
            foreach (var p in decl.ParameterList.Parameters) Use(scan.Usage, p.Type);
            Use(scan.Usage, (decl as MethodDeclarationSyntax)?.ReturnType);

            SyntaxNode? body = (SyntaxNode?)decl.Body ?? decl.ExpressionBody;
            if (body == null) return scan;

            var sm = _ctx.Model(decl.SyntaxTree);
            foreach (var n in body.DescendantNodes())
            {
                switch (n)
                {
                    case BaseObjectCreationExpressionSyntax creation:
                        ReadCreation(scan, creation, sm);
                        break;
                    case InvocationExpressionSyntax inv:
                        ReadInvocation(scan, cls, inv, sm);
                        break;
                    case IdentifierNameSyntax id:
                        // variabel / properti / parameter bertipe entity (dan VO) yang dipakai
                        Use(scan.Usage, sm.GetTypeInfo(id).Type);
                        break;
                }
            }
            return scan;
        }

        private void Use(MethodUsage usage, ITypeSymbol? t)
        {
            usage.Entities.UnionWith(_ctx.EntityNamesIn(t));
            usage.ValueObjects.UnionWith(_ctx.ValueObjectNamesIn(t));
        }

        private void Use(MethodUsage usage, TypeSyntax? t)
        {
            usage.Entities.UnionWith(_ctx.EntityNamesIn(t));
            usage.ValueObjects.UnionWith(_ctx.ValueObjectNamesIn(t));
        }

        private void ReadCreation(MethodScan scan, BaseObjectCreationExpressionSyntax creation, SemanticModel sm)
        {
            string? name = sm.GetTypeInfo(creation).Type?.Name;
            if (string.IsNullOrEmpty(name) && creation is ObjectCreationExpressionSyntax oc)
                name = DomainContext.TypeNames(oc.Type).FirstOrDefault();
            if (string.IsNullOrEmpty(name)) return;

            if (_ctx.IsValueObject(name)) scan.Usage.ValueObjects.Add(name);
            else if (_ctx.IsEntity(name))
            {
                scan.Created.Add(name);
                scan.Usage.Entities.Add(name);
            }
        }

        private void ReadInvocation(MethodScan scan, ClassStructureInfo cls, InvocationExpressionSyntax inv, SemanticModel sm)
        {
            string? targetClass = null;
            MethodDeclarationSyntax? targetDecl = null;

            // 1) SemanticModel: akurat, termasuk overload
            var info = sm.GetSymbolInfo(inv);
            var ms = info.Symbol as IMethodSymbol ?? info.CandidateSymbols.OfType<IMethodSymbol>().FirstOrDefault();
            if (ms != null)
            {
                targetClass = ms.ContainingType?.Name;
                targetDecl = ms.DeclaringSyntaxReferences.Select(r => r.GetSyntax()).OfType<MethodDeclarationSyntax>().FirstOrDefault();
                Use(scan.Usage, ms.ReturnType);   // mis. order.Total() → Money ikut "dipakai"
            }

            // 2) cadangan: tipe penerima + nama method (overload pertama)
            if (targetClass == null || targetDecl == null)
            {
                string? methodName = null;
                switch (inv.Expression)
                {
                    case MemberAccessExpressionSyntax ma:
                        targetClass ??= sm.GetTypeInfo(ma.Expression).Type?.Name;
                        methodName = ma.Name.Identifier.Text;
                        break;
                    case IdentifierNameSyntax id:
                        targetClass ??= cls.ClassName;
                        methodName = id.Identifier.Text;
                        break;
                }
                if (targetClass != null && methodName != null && _ctx.Class(targetClass) is { } tc)
                    targetDecl ??= tc.Methods.FirstOrDefault(m => m.MethodName == methodName)?.MethodDeclaration;
            }

            if (targetClass == null) return;

            // entity yang disebut di tipe kembalian method yang dipanggil (untuk pembuatan lewat perantara)
            var products = (ms != null ? _ctx.EntityNamesIn(ms.ReturnType) : _ctx.EntityNamesIn(targetDecl?.ReturnType))
                .Distinct(StringComparer.Ordinal).ToList();
            string via = $"{targetClass}.{ms?.Name ?? targetDecl?.Identifier.Text}";

            if (_ctx.Class(targetClass) is not { } targetCls)
            {
                // lewat interface (DI): catat class implementasinya sebagai domain class yang dipakai
                if (ms?.ContainingType is { TypeKind: TypeKind.Interface } iface)
                {
                    var impls = _ctx.ImplementationsOf(iface);
                    foreach (var impl in impls)
                        if (impl != cls.ClassName) scan.Usage.DomainClasses.Add(impl);

                    // interface factory: isi implementasinya tidak dibaca, jadi tipe kembaliannya dipercaya
                    if (impls.Any(_ctx.FactoryClasses.Contains))
                        scan.FactoryCalls.Add(new FactoryCall(products, null, via));
                }
                return;   // di luar domain
            }

            if (_ctx.IsEntity(targetClass)) scan.Usage.Entities.Add(targetClass);
            else if (_ctx.IsValueObject(targetClass)) scan.Usage.ValueObjects.Add(targetClass);
            else if (targetClass != cls.ClassName) scan.Usage.DomainClasses.Add(targetClass);

            DomainMethod? target = targetDecl != null && targetCls.ClassDeclaration.Members.Contains(targetDecl)
                ? new DomainMethod(targetCls, targetDecl)
                : null;
            if (target is { } call) scan.Calls.Add(call);

            // pembuatan lewat factory class atau static factory method entity
            bool isStatic = ms?.IsStatic ?? targetDecl?.Modifiers.Any(SyntaxKind.StaticKeyword) ?? false;
            if (_ctx.FactoryClasses.Contains(targetClass) || (_ctx.IsEntity(targetClass) && isStatic))
                scan.FactoryCalls.Add(new FactoryCall(products, target, via));
        }
    }

    internal static class GraphEnhancer
    {
        /// OWNERSHIP dari CreationRecord yang ditemukan di method dan constructor entity (dan factory class).
        /// Mengembalikan log perubahan edge untuk laporan.
        public static List<string> Enhance(ClusteringGraph g, List<CreationRecord> creations)
        {
            var log = new List<string>();
            var seen = new HashSet<(string, string)>();
            foreach (var rec in creations)
            {
                if (!seen.Add((rec.Creator, rec.Created))) continue;
                var old = g.GetEdge(rec.Creator, rec.Created);
                g.SetEdge(rec.Creator, rec.Created, EdgeType.Ownership,
                          $"{rec.Creator} membuat {rec.Created} di {rec.FoundIn}", owner: rec.Creator);
                log.Add($"{rec.Creator} → {rec.Created}: {(old?.Type.ToText() ?? "(tidak ada)")} ⇒ OWNERSHIP (2.0)   " +
                        $"[ditemukan di {rec.FoundIn}{(rec.FromFactory ? ", lewat factory" : "")}]");
            }
            return log;
        }
    }

    internal static class DomainModelAccessResolver
    {
        private const string RepositoryKind = "repository";
        private const string DomainServiceKind = "domain service";

        /// Daftar domain model yang diakses, dari isi method class itu sendiri.
        public static List<DomainModelAccessInfo> FillAccessedModels(
            DomainModelList dms, DomainContext ctx, MethodScanner scanner)
        {
            var result = new List<DomainModelAccessInfo>();

            foreach (var dm in dms.DomainModels)
            {
                switch (dm)
                {
                    case DomainService s when ctx.DomainServices.Contains(s.Name):
                        {
                            var usage = scanner.UsageOf(s.Name);
                            s.DomainModelInvolved.Clear();
                            foreach (var target in Resolve(dms, usage, includeDomainClasses: true, self: s))
                                s.AddDomainModelInvolved(target);
                            result.Add(Info(s.Name, DomainServiceKind, null, usage));
                            break;
                        }
                    case Repository r when ctx.Repositories.Contains(r.Name):
                        {
                            var usage = scanner.UsageOf(r.Name);
                            // sesuai komentar di Repository: hanya entity / value object (/ aggregate)
                            r.AccessedDomainModels.Clear();
                            foreach (var target in Resolve(dms, usage, includeDomainClasses: false, self: r))
                                r.AddAccessedDomainModel(target);
                            result.Add(Info(r.Name, RepositoryKind, null, usage));
                            break;
                        }
                }
            }

            return result
                .GroupBy(a => (a.Kind, a.Owner)).Select(g => g.First())   // nama ganda di DomainModelList
                .OrderBy(a => a.Kind, StringComparer.Ordinal)
                .ThenBy(a => a.Owner, StringComparer.Ordinal)
                .ToList();
        }

        /// Tipe utama repository. Urutan: nama cocok (OrderRepository → Order) → entity lebih dulu
        /// daripada VO → paling sering muncul di signature → nama. Kandidat diambil dari signature, ditambah
        /// daftar akses di atas sebagai cadangan bila signature tidak menyebut entity/VO sama sekali.
        public static void FillRepositoryType(DomainModelList dms, DomainContext ctx, List<DomainModelAccessInfo> access)
        {
            for (int i = 0; i < access.Count; i++)
            {
                var a = access[i];
                if (a.Kind != RepositoryKind) continue;

                var hits = ctx.RepositorySignatureHits(a.Owner);
                string? primary = hits.Keys.Concat(a.Entities).Concat(a.ValueObjects)
                    .Distinct(StringComparer.Ordinal)
                    .OrderByDescending(t => NameMatch(a.Owner, t))
                    .ThenByDescending(t => ctx.IsEntity(t))
                    .ThenByDescending(t => hits.GetValueOrDefault(t))
                    .ThenBy(t => t, StringComparer.Ordinal)
                    .FirstOrDefault();

                access[i] = a with { PrimaryType = primary };
                foreach (var r in dms.DomainModels.OfType<Repository>().Where(r => r.Name == a.Owner))
                    r.AccessedType = primary;
            }
        }

        // ---------------------------------------------------------------- bantuan

        /// Nama → objek DomainModelStruct, dengan jenis yang cocok (entity hanya dipetakan ke Entity, dst.).
        private static IEnumerable<DomainModelStruct> Resolve(
            DomainModelList dms, MethodUsage u, bool includeDomainClasses, DomainModelStruct self)
        {
            foreach (var dm in dms.DomainModels)
            {
                if (ReferenceEquals(dm, self)) continue;
                bool hit = dm switch
                {
                    Entity => u.Entities.Contains(dm.Name),
                    ValueObject => u.ValueObjects.Contains(dm.Name),
                    DomainService or Repository => includeDomainClasses && u.DomainClasses.Contains(dm.Name),
                    Factory f => includeDomainClasses && f.IsClass && u.DomainClasses.Contains(dm.Name),
                    _ => false
                };
                if (hit) yield return dm;
            }
        }

        private static DomainModelAccessInfo Info(string owner, string kind, string? primary, MethodUsage u) =>
            new(owner, kind, primary, Sorted(u.Entities), Sorted(u.ValueObjects), Sorted(u.DomainClasses));

        private static IReadOnlyList<string> Sorted(IEnumerable<string> xs) =>
            xs.OrderBy(x => x, StringComparer.Ordinal).ToList();

        /// 2 = nama repository persis menunjuk tipe ini, 1 = berakhiran nama tipe (EfOrderRepository), 0 = tidak.
        private static int NameMatch(string repository, string type)
        {
            string stem = repository;
            if (stem.Length > 1 && stem[0] == 'I' && char.IsUpper(stem[1])) stem = stem[1..];
            foreach (var suffix in new[] { "Repository", "Repo" })
                if (stem.EndsWith(suffix, StringComparison.Ordinal)) { stem = stem[..^suffix.Length]; break; }
            if (stem.Length == 0) return 0;

            var forms = new List<string> { type, type + "s", type + "es" };
            if (type.EndsWith("y", StringComparison.Ordinal)) forms.Add(type[..^1] + "ies");

            if (forms.Contains(stem)) return 2;
            if (forms.Any(f => stem.EndsWith(f, StringComparison.Ordinal))) return 1;
            return 0;
        }
    }

    // =====================================================================================
    //  FASE 3 — Strict Aggregate Clustering (DFS + Union-Find)
    // =====================================================================================

    internal static class StrictAggregateClustering
    {
        public static List<HashSet<string>> Cluster(ClusteringGraph g)
        {
            var parent = g.Nodes.ToDictionary(n => n, n => n, StringComparer.Ordinal);

            string Find(string x)
            {
                while (parent[x] != x)
                {
                    parent[x] = parent[parent[x]];   // path halving
                    x = parent[x];
                }
                return x;
            }
            void Union(string a, string b)
            {
                string ra = Find(a), rb = Find(b);
                if (ra != rb) parent[rb] = ra;
            }

            // DFS iteratif: hanya mengikuti edge kuat
            var visited = new HashSet<string>(StringComparer.Ordinal);
            foreach (var start in g.Nodes)
            {
                if (visited.Contains(start)) continue;
                var stack = new Stack<string>();
                stack.Push(start);
                while (stack.Count > 0)
                {
                    var v = stack.Pop();
                    if (!visited.Add(v)) continue;
                    foreach (var e in g.EdgesOf(v).Where(e => e.Type.IsStrong()))
                    {
                        var u = e.Other(v);
                        Union(v, u);
                        if (!visited.Contains(u)) stack.Push(u);
                    }
                }
            }

            return g.Nodes.GroupBy(Find).Select(gr => gr.ToHashSet(StringComparer.Ordinal)).ToList();
        }
    }
}