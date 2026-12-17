using DomainTacticalPatternCompliance.main.StructureInfo;
using DomainTacticalPatternCompliance.Main.Identifier;
using DomainTacticalPatternCompliance.Main.StructureInfo;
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

        /// Satu parameter method domain service / repository yang menyebut sebuah domain model.
        /// Target = nama entity / value object; ViaId = true bila yang dipegang adalah ID entity.
        private readonly record struct ParameterReference(
            string HolderKind, string Holder, string Method, string Parameter, string Target, bool ViaId);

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

            // parameter method domain service & repository cukup dikumpulkan sekali untuk semua aggregate
            var parameterRefs = ServiceAndRepositoryParameterReferences(domainList);
            foreach (var aggregate in aggResults.StrictAggregates)
            {
                ValidateConstraintC19(aggregate, aggResults, parameterRefs, vlist);
            }

            foreach (var aggregate in aggResults.StrictAggregates)
            {
                ValidateConstraintC20(aggregate, vlist);
            }

            foreach (var aggregate in aggResults.StrictAggregates)
            {
                ValidateConstraintC21(aggregate, vlist);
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

        private string WriteViolationDetailC19(string partName, string rootName, string outsideHolders)
        {
            return $"Aggregate part {partName} of aggregate {rootName} is held by {outsideHolders} from outside the aggregate, which violates the aggregate boundary constraint";
        }

        private string WriteViolationDetailC19RepositoryParameter(string partName, string rootName, string holders)
        {
            return $"Aggregate part {partName} of aggregate {rootName} is held through the method parameters of repository {holders}; a repository should access the aggregate only through its aggregate root {rootName}";
        }

        private string WriteViolationDetailC19Parameter(string partName, string rootName, string holderKind, string holders)
        {
            return $"Aggregate part {partName} of aggregate {rootName} is held through the method parameters of {holderKind} {holders} from outside the aggregate, which violates the aggregate boundary constraint";
        }


        private string WriteViolationDetailC19DomainServiceParameter(string partName, string rootName, string holders)
        {
            return $"Aggregate part {partName} of aggregate {rootName} is held through the method parameters of domain service {holders}; a domain service should work with the aggregate root {rootName} and let it handle its parts";
        }

        private string WriteViolationDetailC20(string aggregateName, int rootCount, string roots)
        {
            if (rootCount == 0)
                return $"Aggregate {aggregateName} does not have an aggregate root, which violates the single aggregate root constraint";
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

        private string WriteViolationDetailC22(string memberName, string rootName)
        {
            if (memberName == rootName)
                return $"Aggregate root {rootName} is not created by any factory, which violates the aggregate creation constraint";
            return $"Aggregate part {memberName} of aggregate {rootName} is not created by any factory, which violates the aggregate creation constraint";
        }

        private string WriteViolationDetailC23(string rootName)
        {
            return $"Aggregate root {rootName} is not accessed by any repository, which violates the aggregate access constraint";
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

        private void ValidateConstraintC17(AggregateCandidate aggregate, ViolationList vlist, DomainModelList domainList)
        {
            if (aggregate.Root == null)
            {
                vlist.AddViolation(new Violation(
                    AggregateName(aggregate),
                    Constraint.CONSTRAINT_C17,
                    ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C17),
                    WriteViolationDetailC17(AggregateName(aggregate), "not identified as any domain object")));
                return;
            }
            var domain = domainList.GetDomainModelFirst(aggregate.Root);
            if (domain == null || domain is not Entity)
            {
                Violation violation = new Violation(
                    aggregate.Root,
                    Constraint.CONSTRAINT_C17,
                    ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C17),
                    WriteViolationDetailC17(aggregate.Root, DescribePattern(domain)));
                vlist.AddViolation(violation);
            }
        }

        private void ValidateConstraintC18(AggregateCandidate aggregate, ViolationList vlist, DomainModelList domainList)
        {
            var parts = aggregate.Parts;

            foreach (var part in parts)
            {
                if (aggregate.Enums.Contains(part)) continue; // enums are not domain objects, but they are allowed as aggregate parts (They almost count as value objects)
                var domain = domainList.GetDomainModelFirst(part);
                if (domain is not Entity && domain is not ValueObject)
                {
                    Violation violation = new Violation(
                        part,
                        Constraint.CONSTRAINT_C18,
                        ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C18),
                        WriteViolationDetailC18(part, AggregateName(aggregate), DescribePattern(domain)));
                    vlist.AddViolation(violation);
                }
            }
        }

        private void ValidateConstraintC19(AggregateCandidate aggregate, AggregateIdentificationResult aggResult,
                                           List<ParameterReference> parameterRefs, ViolationList vlist)
        {
            var aggregateName = AggregateName(aggregate);
            var entityParts = aggregate.Entities.Where(e => e != aggregate.Root).ToList();

            // ---- (a) entity part dipegang entity di aggregate LAIN (sebagai objek atau ID) ----
            foreach (var part in entityParts)
            {
                var outsideHolders = aggResult.EntityReferences
                    .Where(r => r.ToEntity == part && !aggregate.Entities.Contains(r.FromEntity))
                    .Select(r => r.FromEntity)
                    .Distinct()
                    .ToList();

                if (outsideHolders.Count > 0)
                {
                    Violation violation = new Violation(
                        part,
                        Constraint.CONSTRAINT_C19,
                        ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C19),
                        WriteViolationDetailC19(part, aggregateName, string.Join(", ", outsideHolders)));
                    vlist.AddViolation(violation);
                }
            }

            // ---- (b) value object part dipegang entity di aggregate LAIN ----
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
                var outsideHolders = voHolders
                    .Where(h => h.Vo == vo && !aggregate.Entities.Contains(h.Holder))
                    .Select(h => h.Holder)
                    .Distinct()
                    .OrderBy(x => x, StringComparer.Ordinal)
                    .ToList();

                if (outsideHolders.Count > 0)
                {
                    Violation violation = new Violation(
                        vo,
                        Constraint.CONSTRAINT_C19,
                        ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C19),
                        WriteViolationDetailC19(vo, aggregateName, string.Join(", ", outsideHolders)));
                    vlist.AddViolation(violation);
                }
            }

            // ---- (c) part dipegang lewat PARAMETER method domain service / repository ----
            // Domain service & repository tidak pernah menjadi anggota aggregate, jadi setiap
            // parameter yang menyebut sebuah part berarti part itu dipegang dari luar aggregate.
            //   entity part : sebagai objek (OrderLine, List<OrderLine>, ...) ATAU sebagai ID
            //                 (tipe OrderLineId / nama parameter orderLineId)
            //   VO part     : hanya sebagai objek (Address, IEnumerable<Address>, ...)
            foreach (var part in entityParts)
            {
                ReportParameterHolders(part, aggregateName,
                    parameterRefs.Where(r => r.Target == part), vlist);
            }

            foreach (var vo in aggregate.ValueObjects)
            {
                ReportParameterHolders(vo, aggregateName,
                    parameterRefs.Where(r => r.Target == vo && !r.ViaId), vlist);
            }
        }

        /// Satu pelanggaran per (part, jenis pemegang): satu untuk domain service, satu untuk repository.
        /// Satu pelanggaran per (part, jenis pemegang): satu untuk domain service, satu untuk repository.
        private void ReportParameterHolders(string part, string aggregateName,
                                            IEnumerable<ParameterReference> refs, ViolationList vlist)
        {
            foreach (var group in refs.GroupBy(r => r.HolderKind).OrderBy(g => g.Key, StringComparer.Ordinal))
            {
                var holders = string.Join(", ", group
                    .Select(r => $"{r.Holder}.{r.Method}({r.Parameter}) [{(r.ViaId ? "ID" : "object")}]")
                    .Distinct()
                    .OrderBy(x => x, StringComparer.Ordinal));

                string detail = group.Key switch
                {
                    RepositoryKind => WriteViolationDetailC19RepositoryParameter(part, aggregateName, holders),
                    DomainServiceKind => WriteViolationDetailC19DomainServiceParameter(part, aggregateName, holders),
                    _ => WriteViolationDetailC19Parameter(part, aggregateName, group.Key, holders)
                };

                vlist.AddViolation(new Violation(
                    part,
                    Constraint.CONSTRAINT_C19,
                    ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C19),
                    detail));
            }
        }

        /// Semua referensi ke domain model yang muncul di parameter method publik domain service
        /// dan repository. Setiap parameter dapat menghasilkan:
        ///   - referensi OBJEK untuk setiap nama tipe di dalam tipe parameter
        ///     (termasuk argumen generic, array, nullable: Task&lt;List&lt;OrderLine?&gt;&gt; → OrderLine)
        ///   - referensi ID bila nama tipe berbentuk &lt;Entity&gt;Id(s)  (strongly-typed ID: OrderLineId)
        ///   - referensi ID bila nama parameter berbentuk &lt;entity&gt;Id(s) (Guid orderLineId)
        /// Pencocokan dengan entity / VO dilakukan oleh pemanggil (lewat Target).
        private static List<ParameterReference> ServiceAndRepositoryParameterReferences(DomainModelList domainList)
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

                    foreach (var p in decl.ParameterList.Parameters)
                    {
                        var paramName = p.Identifier.Text;

                        foreach (var typeName in DomainContext.TypeNames(p.Type).Distinct(StringComparer.Ordinal))
                        {
                            result.Add(new ParameterReference(kind, dm.Name, m.MethodName, paramName, typeName, ViaId: false));

                            if (EntityNameOfId(typeName) is { } idTargetFromType)
                                result.Add(new ParameterReference(kind, dm.Name, m.MethodName, paramName, idTargetFromType, ViaId: true));
                        }

                        if (EntityNameOfId(paramName) is { } idTargetFromName)
                            result.Add(new ParameterReference(kind, dm.Name, m.MethodName, paramName, idTargetFromName, ViaId: true));
                    }
                }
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

        private void ValidateConstraintC21(AggregateCandidate aggregate, ViolationList vlist)
        {
            var otherMembers = aggregate.Members
                .Where(m => m != aggregate.Root)
                .Where(m => aggregate.TypeOf(m) != AggregateType.AGGREGATE_PART)
                .ToList();
            bool hasRoot = aggregate.Root != null;
            if (hasRoot && otherMembers.Count == 0) return;

            var name = AggregateName(aggregate);
            Violation violation = new Violation(
                 name,
                 Constraint.CONSTRAINT_C21,
                 ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C21),
                 WriteViolationDetailC21(name, hasRoot, otherMembers.Count, string.Join(", ", otherMembers)));
            vlist.AddViolation(violation);
        }

        private void ValidateConstraintC22(AggregateIdentificationResult aggResult, ViolationList vlist)
        {
            var aggregates = aggResult.StrictAggregates;
            foreach (var aggregate in aggregates)
            {
                var root = aggregate.Root;
                if (root != null && aggResult.FactoriesCreating(root).Count == 0)
                {
                    Violation violation = new Violation(
                         root,
                         Constraint.CONSTRAINT_C22,
                         ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C22),
                         WriteViolationDetailC22(root, AggregateName(aggregate)));
                    vlist.AddViolation(violation);
                }

                var parts = aggregate.Parts;
                foreach (var part in parts)
                {
                    if (aggregate.Enums.Contains(part)) continue; // enums doesn't need to be created by factory
                    if (aggResult.FactoriesCreating(part).Count == 0)
                    {
                        Violation violation = new Violation(
                             part,
                             Constraint.CONSTRAINT_C22,
                             ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C22),
                             WriteViolationDetailC22(part, AggregateName(aggregate)));
                        vlist.AddViolation(violation);
                    }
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
