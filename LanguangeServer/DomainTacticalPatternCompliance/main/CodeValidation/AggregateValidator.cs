using DomainTacticalPatternCompliance.main.StructureInfo;
using DomainTacticalPatternCompliance.Main.Identifier;
using DomainTacticalPatternCompliance.Main.StructureInfo;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace DomainTacticalPatternCompliance.main.CodeValidation
{
    public class AggregateValidator
    {
        // Nama ID sebuah entity: OrderLineId, OrderLineIds, orderLineId, _orderLineId → "OrderLine".
        // Pola yang sama dengan ClusteringGraphInitializer (referensi ID pada field entity).
        private static readonly Regex IdPattern = new("^(.+?)Ids?$", RegexOptions.Compiled);

        private const string DomainServiceKind = "domain service";
        private const string RepositoryKind = "repository";

        /// C19 domain event: laporkan juga field/properti event yang memegang ID entity part.
        /// (Objek entity part selalu dilaporkan.) Matikan bila ID part di event dianggap wajar.
        public bool CheckDomainEventPartIds { get; init; } = true;

        /// Satu parameter method domain service / repository yang menyebut sebuah domain model.
        /// Target = nama tipe / entity yang disebut; ViaId = true bila yang dipegang adalah ID entity.
        /// Hanya referensi ke entity part yang dilaporkan C19 (parameter value object diabaikan).
        /// File / Line = lokasi nama method (Line dimulai dari 1); null bila tidak diketahui.
        private readonly record struct ParameterReference(
            string HolderKind, string Holder, string Method, string Parameter, string Target, bool ViaId,
            string? File, int? Line);

        public AggregateValidator()
        { }

        public void Validate(AggregateIdentificationResult aggResults, ViolationList vlist, DomainModelList domainList)
        {
            foreach (var aggregate in aggResults.StrictAggregates)
            {
                ValidateConstraintC17(aggregate, vlist, domainList);
            }

            foreach (var aggregate in aggResults.StrictAggregates)
            {
                ValidateConstraintC18(aggregate, vlist, domainList);
            }

            // parameter method domain service / repository dan field domain event
            // cukup dikumpulkan sekali untuk semua aggregate
            var parameterRefs = DomainClassParameterReferences(domainList);
            var eventMembers = DomainEventMembers(domainList);
            foreach (var aggregate in aggResults.StrictAggregates)
            {
                ValidateConstraintC19(aggregate, aggResults, domainList, parameterRefs, eventMembers, vlist);
            }

            foreach (var aggregate in aggResults.StrictAggregates)
            {
                ValidateConstraintC20(aggregate, vlist);
            }

            foreach (var aggregate in aggResults.StrictAggregates)
            {
                ValidateConstraintC21(aggregate, vlist, domainList);
            }

            ValidateConstraintC22(aggResults, vlist);

            ValidateConstraintC23(aggResults, vlist);
        }

        private static string VoTypeOf(string node)
        {
            int i = node.IndexOf('@');
            return i < 0 ? node : node[..i];
        }

        private string WriteViolationDetailC17(string rootName, string actualPattern)
        {
            return $"Aggregate root {rootName} is {actualPattern}, but an aggregate root must be an entity, which violates the aggregate root constraint";
        }

        private string WriteViolationDetailC18(string partName, string rootName, string actualPattern)
        {
            return $"Aggregate part {partName} of aggregate {rootName} is {actualPattern}, but an aggregate part must be an entity or a value object, which violates the aggregate part constraint";
        }

        // ---- C19: subjek kalimat adalah class PEMEGANG, bukan part-nya ----

        private string WriteViolationDetailC19Entity(string holder, string member, bool viaId, string partName, string rootName)
        {
            return $"Entity {holder} holds aggregate part {partName} of aggregate {rootName} {(viaId ? "by its ID" : "as an object")} in {holder}.{member} from outside the aggregate, which violates the aggregate boundary constraint";
        }

        private string WriteViolationDetailC19ValueObject(string holder, string? member, string voName, string rootName)
        {
            string where = member != null ? $" in {holder}.{member}" : "";
            return $"Entity {holder} holds value object {voName}, an aggregate part of aggregate {rootName},{where} from outside the aggregate, which violates the aggregate boundary constraint";
        }

        private string WriteViolationDetailC19RepositoryParameter(string holder, string method, string parameters, string partName, string rootName)
        {
            return $"Repository {holder} holds aggregate part {partName} of aggregate {rootName} through the parameters of method {method}({parameters}); a repository should access the aggregate only through its aggregate root {rootName}";
        }

        private string WriteViolationDetailC19DomainServiceParameter(string holder, string method, string parameters, string partName, string rootName)
        {
            return $"Domain service {holder} holds aggregate part {partName} of aggregate {rootName} through the parameters of method {method}({parameters}); a domain service should work with the aggregate root {rootName} and let it handle its parts";
        }

        private string WriteViolationDetailC19DomainEventEntity(string holder, string member, bool viaId, string partName, string rootName)
        {
            return $"Domain event {holder} holds aggregate part {partName} of aggregate {rootName} {(viaId ? "by its ID" : "as an object")} in {holder}.{member}; a domain event should refer to the aggregate through its aggregate root {rootName}";
        }

        private string WriteViolationDetailC20(string aggregateName, int rootCount, string roots)
        {
            return $"Aggregate {aggregateName} has {rootCount} aggregate roots ({roots}), which violates the single aggregate root constraint";
        }

        private string WriteViolationDetailC21(string aggregateName, bool hasRoot, int otherCount, string otherMembers)
        {
            if (!hasRoot)
                return $"Aggregate {aggregateName} does not have an aggregate root, so its members are not organized as a root with its parts, which violates the aggregate member constraint";
            if (otherCount == 1)
                return $"Aggregate {aggregateName} has a member {otherMembers} that is neither its root nor an aggregate part, which violates the aggregate member constraint";
            return $"Aggregate {aggregateName} has members {otherMembers} that are neither its root nor aggregate parts, which violates the aggregate member constraint";
        }

        private string WriteViolationDetailC21Part(string partName, string aggregateName, string actualPattern)
        {
            return $"Aggregate part {partName} of aggregate {aggregateName} is {actualPattern}, so it is not a valid member of the aggregate: every member other than the aggregate root must be an aggregate part that is an entity or a value object, which violates the aggregate member constraint";
        }

        private string WriteViolationDetailC22(string aggregateName)
        {
            return $"Aggregate {aggregateName} is not created by any factory. ";
        }

        private string WriteViolationDetailC23(string aggregateName)
        {
            return $"Aggregate {aggregateName} is not accessed by any repository. ";
        }

        // "designed as ValueObject" or "not identified as any domain object"
        private string DescribePattern(object domain)
        {
            return domain == null
                ? "not identified as any domain object"
                : $"designed as {domain.GetType().Name}";
        }

        // the root's name, or the member list when the aggregate has no root
        private string AggregateName(AggregateCandidate aggregate)
        {
            return aggregate.Root ?? $"[{string.Join(", ", aggregate.Members)}]";
        }

        /// C17. Lokasi: deklarasi class root; bila aggregate tanpa root, class anggota pertama yang ditemukan.
        private void ValidateConstraintC17(AggregateCandidate aggregate, ViolationList vlist, DomainModelList domainList)
        {
            var (file, line) = AggregateLocation(aggregate, domainList);

            if (aggregate.Root == null)
            {
                AddViolation(vlist, Constraint.CONSTRAINT_C17, AggregateName(aggregate),
                    WriteViolationDetailC17(AggregateName(aggregate), "not identified as any domain object"),
                    file, line);
                return;
            }
            var domain = domainList.GetDomainModelFirst(aggregate.Root);
            if (domain == null || domain is not Entity)
            {
                AddViolation(vlist, Constraint.CONSTRAINT_C17, aggregate.Root,
                    WriteViolationDetailC17(aggregate.Root, DescribePattern(domain)),
                    file, line);
            }
        }

        /// C18. Lokasi: deklarasi class part; bila class-nya tidak dikenal (bukan domain model),
        /// field/properti pertama di entity aggregate ini yang bertipe part tersebut.
        private void ValidateConstraintC18(AggregateCandidate aggregate, ViolationList vlist, DomainModelList domainList)
        {
            var parts = aggregate.Parts;

            foreach (var part in parts)
            {
                if (aggregate.Enums.Contains(part)) continue; // enums are not domain objects, but they are allowed as aggregate parts (They almost count as value objects)
                var domain = domainList.GetDomainModelFirst(part);
                if (domain is not Entity && domain is not ValueObject)
                {
                    var (file, line) = ClassLocation(ClassOf(domainList, part));
                    if (file == null)
                        (file, line) = UsageLocation(part, aggregate.Entities, domainList);

                    AddViolation(vlist, Constraint.CONSTRAINT_C18, part,
                        WriteViolationDetailC18(part, AggregateName(aggregate), DescribePattern(domain)),
                        file, line);
                }
            }
        }

        /// C19: setiap pelanggaran dicatat atas nama class PEMEGANG (entity / domain service / repository),
        /// dengan lokasi field/properti (entity) atau method (domain service / repository) yang memegang part.
        /// Entity di aggregate lain: tidak boleh memegang entity part maupun value object part.
        /// Domain service / repository: hanya parameter berupa ENTITY part (objek atau ID) yang dilaporkan.
        private void ValidateConstraintC19(AggregateCandidate aggregate, AggregateIdentificationResult aggResult,
                                           DomainModelList domainList, List<ParameterReference> parameterRefs,
                                           List<(string Event, string Name, SyntaxToken Identifier, TypeSyntax Type)> eventMembers,
                                           ViolationList vlist)
        {
            var aggregateName = AggregateName(aggregate);
            var entityParts = aggregate.Entities.Where(e => e != aggregate.Root).ToList();

            // ---- (a) entity part dipegang entity di aggregate LAIN (sebagai objek atau ID) ----
            // satu pelanggaran per (entity pemegang, field/properti)
            foreach (var part in entityParts)
            {
                var refs = aggResult.EntityReferences
                    .Where(r => r.ToEntity == part && !aggregate.Entities.Contains(r.FromEntity))
                    .Distinct()
                    .OrderBy(r => r.FromEntity, StringComparer.Ordinal)
                    .ThenBy(r => r.Member, StringComparer.Ordinal);

                foreach (var r in refs)
                {
                    var (file, line) = MemberLocation(EntityClass(domainList, r.FromEntity), r.Member);
                    AddC19(vlist, r.FromEntity,
                        WriteViolationDetailC19Entity(r.FromEntity, r.Member, r.ViaId, part, aggregateName),
                        file, line);
                }
            }

            // ---- (b) value object part dipegang entity di aggregate LAIN ----
            // satu pelanggaran per (entity pemegang, field/properti bertipe VO itu)
            var allEntities = aggResult.StrictAggregates
                .SelectMany(a => a.Entities)
                .ToHashSet(StringComparer.Ordinal);

            // pasangan (entity pemegang, tipe VO) dari setiap edge EMBEDDED / VALUE
            var voHolders = aggResult.EnhancedGraph.Edges
                .Where(e => e.Type == EdgeType.Embedded || e.Type == EdgeType.Value)
                .Where(e => allEntities.Contains(e.A) || allEntities.Contains(e.B))   // salah satu sisi harus entity
                .Select(e => allEntities.Contains(e.A)
                    ? (Holder: e.A, Vo: VoTypeOf(e.B))
                    : (Holder: e.B, Vo: VoTypeOf(e.A)))
                .ToList();

            foreach (var vo in aggregate.ValueObjects)
            {
                var holders = voHolders
                    .Where(h => h.Vo == vo && !aggregate.Entities.Contains(h.Holder))
                    .Select(h => h.Holder)
                    .Distinct()
                    .OrderBy(x => x, StringComparer.Ordinal);

                foreach (var holder in holders)
                {
                    var members = StateMembers(EntityClass(domainList, holder))
                        .Where(m => DomainContext.TypeNames(m.Type).Contains(vo))
                        .ToList();

                    if (members.Count == 0)   // field tidak ditemukan: tetap laporkan, tanpa lokasi
                    {
                        AddC19(vlist, holder, WriteViolationDetailC19ValueObject(holder, null, vo, aggregateName), null, null);
                        continue;
                    }

                    foreach (var m in members)
                    {
                        var (file, line) = LocationOf(m.Identifier);
                        AddC19(vlist, holder, WriteViolationDetailC19ValueObject(holder, m.Name, vo, aggregateName), file, line);
                    }
                }
            }

            // ---- (c) ENTITY part dipegang lewat PARAMETER method domain service / repository ----
            // Domain service & repository tidak pernah menjadi anggota aggregate, jadi setiap
            // parameter yang menyebut sebuah entity part berarti part itu dipegang dari luar aggregate:
            // sebagai objek (OrderLine, List<OrderLine>, ...) ATAU sebagai ID
            // (tipe OrderLineId / nama parameter orderLineId).
            // Value object part TIDAK dicek: VO tidak punya identitas, jadi parameter VO hanyalah
            // salinan nilai (mis. kriteria query / input perhitungan), bukan referensi ke isi
            // aggregate (Evans: root boleh menyerahkan salinan VO ke objek mana pun).
            // Factory TIDAK dicek: factory bertugas merakit aggregate beserta part-nya.
            foreach (var part in entityParts)
            {
                ReportParameterHolders(part, aggregateName,
                    parameterRefs.Where(r => r.Target == part), vlist);
            }

            // ---- (d) ENTITY part dipegang lewat FIELD / PROPERTI domain event ----
            //   objek entity part selalu dilaporkan; ID entity part bila CheckDomainEventPartIds.
            //   Value object part TIDAK dicek: VO adalah nilai immutable, wajar dibawa event.
            foreach (var m in eventMembers)
            {
                var typeNames = DomainContext.TypeNames(m.Type).Distinct(StringComparer.Ordinal).ToList();
                var (file, line) = LocationOf(m.Identifier);

                foreach (var part in entityParts)
                {
                    bool asObject = typeNames.Contains(part);
                    bool asId = !asObject && CheckDomainEventPartIds &&
                                (EntityNameOfId(m.Name) == part || typeNames.Any(t => EntityNameOfId(t) == part));
                    if (asObject || asId)
                        AddC19(vlist, m.Event,
                            WriteViolationDetailC19DomainEventEntity(m.Event, m.Name, asId, part, aggregateName),
                            file, line);
                }
            }
        }

        /// Satu pelanggaran per (class pemegang, method, part). Overload dibedakan lewat lokasinya.
        private void ReportParameterHolders(string part, string aggregateName,
                                            IEnumerable<ParameterReference> refs, ViolationList vlist)
        {
            var perMethod = refs
                .GroupBy(r => (r.HolderKind, r.Holder, r.Method, r.File, r.Line))
                .OrderBy(g => g.Key.Holder, StringComparer.Ordinal)
                .ThenBy(g => g.Key.Line ?? 0);

            foreach (var g in perMethod)
            {
                var parameters = string.Join(", ", g
                    .Select(r => $"{r.Parameter} [{(r.ViaId ? "ID" : "object")}]")
                    .Distinct()
                    .OrderBy(x => x, StringComparer.Ordinal));

                string detail = g.Key.HolderKind switch
                {
                    RepositoryKind => WriteViolationDetailC19RepositoryParameter(g.Key.Holder, g.Key.Method, parameters, part, aggregateName),
                    _ => WriteViolationDetailC19DomainServiceParameter(g.Key.Holder, g.Key.Method, parameters, part, aggregateName)
                };

                AddC19(vlist, g.Key.Holder, detail, g.Key.File, g.Key.Line);
            }
        }

        private static void AddC19(ViolationList vlist, string holderClass, string detail, string? file, int? line) =>
            AddViolation(vlist, Constraint.CONSTRAINT_C19, holderClass, detail, file, line);

        /// Membuat violation dan mengisi lokasinya bila diketahui.
        private static void AddViolation(ViolationList vlist, Constraint constraint, string className,
                                         string detail, string? file, int? line)
        {
            var violation = new Violation(
                className,
                constraint,
                ConstraintDescriptions.GetDescription(constraint),
                detail);
            if (file != null && line != null)
                violation.SetLocation(file, line.Value);
            vlist.AddViolation(violation);
        }

        /// Semua referensi ke domain model yang muncul di parameter method publik domain service
        /// dan repository. Setiap parameter dapat menghasilkan:
        ///   - referensi OBJEK untuk setiap nama tipe di dalam tipe parameter
        ///     (termasuk argumen generic, array, nullable: Task&lt;List&lt;OrderLine?&gt;&gt; → OrderLine)
        ///   - referensi ID bila nama tipe berbentuk &lt;Entity&gt;Id(s)  (strongly-typed ID: OrderLineId)
        ///   - referensi ID bila nama parameter berbentuk &lt;entity&gt;Id(s) (Guid orderLineId)
        /// Pencocokan dengan entity / VO dilakukan oleh pemanggil (lewat Target).
        private static List<ParameterReference> DomainClassParameterReferences(DomainModelList domainList)
        {
            var result = new List<ParameterReference>();
            var seen = new HashSet<string>(StringComparer.Ordinal);   // nama ganda di DomainModelList

            foreach (var dm in domainList.DomainModels)
            {
                string kind;
                ClassStructureInfo? cls;
                if (dm is DomainService s) { kind = DomainServiceKind; cls = s.ClassInfo; }
                else if (dm is Repository r) { kind = RepositoryKind; cls = r.ClassInfo; }
                else continue;

                if (cls == null || !seen.Add($"{kind}:{dm.Name}")) continue;

                foreach (var m in cls.Methods)
                {
                    var decl = m.MethodDeclaration;

                    // hanya method yang terlihat dari luar (publik atau implementasi interface eksplisit);
                    // helper privat repository memang boleh menyentuh part saat memetakan aggregate
                    if (!DomainContext.IsPublic(decl) && decl.ExplicitInterfaceSpecifier == null) continue;

                    var (file, line) = LocationOf(decl.Identifier);   // baris nama method

                    foreach (var p in decl.ParameterList.Parameters)
                    {
                        var paramName = p.Identifier.Text;

                        foreach (var typeName in DomainContext.TypeNames(p.Type).Distinct(StringComparer.Ordinal))
                        {
                            result.Add(new ParameterReference(kind, dm.Name, m.MethodName, paramName, typeName, false, file, line));

                            if (EntityNameOfId(typeName) is { } idTargetFromType)
                                result.Add(new ParameterReference(kind, dm.Name, m.MethodName, paramName, idTargetFromType, true, file, line));
                        }

                        if (EntityNameOfId(paramName) is { } idTargetFromName)
                            result.Add(new ParameterReference(kind, dm.Name, m.MethodName, paramName, idTargetFromName, true, file, line));
                    }
                }
            }

            return result;
        }

        /// Field & properti instance setiap domain event (yang punya ClassInfo), dengan nama event-nya.
        private static List<(string Event, string Name, SyntaxToken Identifier, TypeSyntax Type)> DomainEventMembers(DomainModelList domainList)
        {
            var result = new List<(string Event, string Name, SyntaxToken Identifier, TypeSyntax Type)>();
            var seen = new HashSet<string>(StringComparer.Ordinal);   // nama ganda di DomainModelList

            foreach (var ev in domainList.DomainModels.OfType<DomainEvent>())
            {
                if (ev.ClassInfo == null || !seen.Add(ev.Name)) continue;
                foreach (var m in StateMembers(ev.ClassInfo))
                    result.Add((ev.Name, m.Name, m.Identifier, m.Type));
            }
            return result;
        }

        /// "OrderLineId" / "orderLineIds" / "_orderLineId" → "OrderLine"; selain itu null.
        /// "id", "Ids", "Guid" tidak cocok (butuh minimal satu huruf sebelum "Id", dan "Id" peka huruf besar).
        private static string? EntityNameOfId(string name)
        {
            var n = name.TrimStart('_');
            if (n.Length == 0) return null;
            n = char.ToUpperInvariant(n[0]) + n[1..];
            var m = IdPattern.Match(n);
            return m.Success ? m.Groups[1].Value : null;
        }

        // ---------------------------------------------------------------- lokasi

        /// File dan baris (dimulai dari 1) sebuah token; (null, null) bila syntax tree tidak punya path.
        private static (string? File, int? Line) LocationOf(SyntaxToken token)
        {
            var span = token.GetLocation().GetLineSpan();
            if (string.IsNullOrEmpty(span.Path)) return (null, null);
            return (span.Path, span.StartLinePosition.Line + 1);
        }

        private static ClassStructureInfo? EntityClass(DomainModelList domainList, string name) =>
            domainList.DomainModels.OfType<Entity>().FirstOrDefault(e => e.Name == name)?.ClassInfo;

        /// Field & properti instance (bukan static/const), sama seperti StateMembers di ClusteringGraphInitializer,
        /// ditambah token identifier-nya untuk lokasi.
        private static IEnumerable<(string Name, SyntaxToken Identifier, TypeSyntax Type)> StateMembers(ClassStructureInfo? cls)
        {
            if (cls == null) yield break;
            foreach (var member in cls.ClassDeclaration.Members)
            {
                switch (member)
                {
                    case FieldDeclarationSyntax f when !f.Modifiers.Any(SyntaxKind.StaticKeyword) && !f.Modifiers.Any(SyntaxKind.ConstKeyword):
                        foreach (var v in f.Declaration.Variables)
                            yield return (v.Identifier.Text, v.Identifier, f.Declaration.Type);
                        break;
                    case PropertyDeclarationSyntax p when !p.Modifiers.Any(SyntaxKind.StaticKeyword):
                        yield return (p.Identifier.Text, p.Identifier, p.Type);
                        break;
                }
            }
        }

        private static (string? File, int? Line) MemberLocation(ClassStructureInfo? cls, string memberName)
        {
            foreach (var m in StateMembers(cls))
                if (m.Name == memberName) return LocationOf(m.Identifier);
            return (null, null);
        }

        /// ClassStructureInfo domain model bernama <paramref name="name"/>, apa pun jenisnya.
        private static ClassStructureInfo? ClassOf(DomainModelList domainList, string name) =>
            domainList.DomainModels
                .Where(d => d.Name == name)
                .Select(d => d switch
                {
                    Entity e => e.ClassInfo,
                    ValueObject v => v.ClassInfo,
                    DomainService s => s.ClassInfo,
                    DomainEvent ev => ev.ClassInfo,
                    Factory f => f.ClassInfo,
                    Repository r => r.ClassInfo,
                    Aggregate a => a.ClassInfo,
                    _ => null
                })
                .FirstOrDefault(c => c != null);

        /// Baris nama class pada deklarasinya.
        private static (string? File, int? Line) ClassLocation(ClassStructureInfo? cls) =>
            cls == null ? (null, null) : LocationOf(cls.ClassDeclaration.Identifier);

        /// Lokasi sebuah aggregate: class root-nya; bila tanpa root (atau root tidak ditemukan),
        /// class anggota pertama (urut nama) yang ditemukan.
        private (string? File, int? Line) AggregateLocation(AggregateCandidate aggregate, DomainModelList domainList)
        {
            var candidates = (aggregate.Root != null ? new[] { aggregate.Root } : Array.Empty<string>())
                .Concat(aggregate.Members.OrderBy(m => m, StringComparer.Ordinal));

            foreach (var name in candidates)
            {
                var loc = ClassLocation(ClassOf(domainList, name));
                if (loc.File != null) return loc;
            }
            return (null, null);
        }

        /// Field/properti pertama di salah satu <paramref name="entities"/> yang tipenya menyebut <paramref name="typeName"/>.
        private static (string? File, int? Line) UsageLocation(string typeName, IEnumerable<string> entities, DomainModelList domainList)
        {
            foreach (var entity in entities.OrderBy(e => e, StringComparer.Ordinal))
                foreach (var m in StateMembers(EntityClass(domainList, entity)))
                    if (DomainContext.TypeNames(m.Type).Contains(typeName))
                        return LocationOf(m.Identifier);
            return (null, null);
        }

        private void ValidateConstraintC20(AggregateCandidate aggregate, ViolationList vlist)
        {
            var roots = aggregate.MemberTypes.Where(a => a.Value == AggregateType.AGGREGATE_ROOT)
                .Select(a => a.Key).ToList();
            if (roots.Count == 1) return;

            var name = AggregateName(aggregate);
            Violation violation = new Violation(
                name,
                Constraint.CONSTRAINT_C20,
                ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C20),
                WriteViolationDetailC20(name, roots.Count, string.Join(", ", roots)));
            vlist.AddViolation(violation);
        }

        /// C21.
        /// (a) Aggregate harus punya root, dan anggota selain root harus berupa part.
        ///     Lokasi: sama seperti C17 (class root, atau class anggota pertama bila tanpa root).
        /// (b) Setiap aggregate part harus berpola entity atau value object (enum dilewati).
        ///     Lokasi: deklarasi class part; bila tidak ditemukan, field/properti pertama di entity
        ///     aggregate ini yang bertipe part tersebut (sama seperti C18).
        private void ValidateConstraintC21(AggregateCandidate aggregate, ViolationList vlist, DomainModelList domainList)
        {
            var name = AggregateName(aggregate);

            // ---- (a) anggota yang bukan root maupun part ----
            var otherMembers = aggregate.Members
                .Where(m => m != aggregate.Root)
                .Where(m => aggregate.TypeOf(m) != AggregateType.AGGREGATE_PART)
                .ToList();
            bool hasRoot = aggregate.Root != null;
            if (!hasRoot || otherMembers.Count > 0)
            {
                var (file, line) = AggregateLocation(aggregate, domainList);
                AddViolation(vlist, Constraint.CONSTRAINT_C21, name,
                    WriteViolationDetailC21(name, hasRoot, otherMembers.Count, string.Join(", ", otherMembers)),
                    file, line);
            }

            // ---- (b) aggregate part yang bukan entity / value object ----
            var parts = aggregate.Parts
                .Where(p => p != aggregate.Root)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(p => p, StringComparer.Ordinal);

            foreach (var part in parts)
            {
                if (aggregate.Enums.Contains(part)) continue;   // enum boleh menjadi part

                var domain = domainList.GetDomainModelFirst(part);
                if (domain is Entity || domain is ValueObject) continue;

                var (file, line) = ClassLocation(ClassOf(domainList, part));
                if (file == null)
                    (file, line) = UsageLocation(part, aggregate.Entities, domainList);

                AddViolation(vlist, Constraint.CONSTRAINT_C21, part,
                    WriteViolationDetailC21Part(part, name, DescribePattern(domain)),
                    file, line);
            }
        }

        private void ValidateConstraintC22(AggregateIdentificationResult aggResult, ViolationList vlist)
        {
            var aggregates = aggResult.StrictAggregates;
            foreach (var aggregate in aggregates)
            {
                var root = aggregate.Root;
                if (root == null) continue;

                if (aggResult.FactoriesCreating(root).Count == 0)
                {
                    Violation violation = new Violation(
                         root,
                         Constraint.CONSTRAINT_C22,
                         ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C22),
                         WriteViolationDetailC22(AggregateName(aggregate)));
                    vlist.AddViolation(violation);
                }
            }
        }

        private void ValidateConstraintC23(AggregateIdentificationResult aggResult, ViolationList vlist)
        {
            foreach (var aggregate in aggResult.StrictAggregates)
            {
                var root = aggregate.Root;
                if (root != null && aggResult.RepositoriesAccessing(root).Count == 0)
                {
                    Violation violation = new Violation(
                         root,
                         Constraint.CONSTRAINT_C23,
                         ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C23),
                         WriteViolationDetailC23(root));
                    vlist.AddViolation(violation);
                }
            }
        }
    }
}