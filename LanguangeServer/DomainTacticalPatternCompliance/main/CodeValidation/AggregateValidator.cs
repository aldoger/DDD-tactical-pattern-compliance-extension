using DomainTacticalPatternCompliance.main.StructureInfo;
using DomainTacticalPatternCompliance.Main.Identifier;
using System.Linq;

namespace DomainTacticalPatternCompliance.main.CodeValidation
{
    public class AggregateValidator
    {
        public AggregateValidator()
        { }

        public void Validate(AggregateIdentificationResult aggResults, ViolationList vlist, DomainModelList domainList)
        {
            // Validate constraint C17
            foreach (var aggregate in aggResults.StrictAggregates)
            {
                ValidateConstraintC17(aggregate, vlist, domainList);
            }

            // Validate constraint C18
            foreach (var aggregate in aggResults.StrictAggregates)
            {
                ValidateConstraintC18(aggregate, vlist, domainList);
            }

            // Validate constraint C19
            foreach (var aggregate in aggResults.StrictAggregates)
            {
                ValidateConstraintC19(aggregate, aggResults, vlist);
            }

            // Validate constraint C20
            foreach (var aggregate in aggResults.StrictAggregates)
            {
                ValidateConstraintC20(aggregate, vlist);
            }

            // Validate constraint C21
            foreach (var aggregate in aggResults.StrictAggregates)
            {
                ValidateConstraintC21(aggregate, vlist);
            }

            // Validate constraint C22
            ValidateConstraintC22(aggResults, vlist);

            // Validate constraint C23
            ValidateConstraintC23(aggResults, vlist);

            // Validate constraint C24
            foreach (var aggregate in aggResults.StrictAggregates)
            {
                ValidateConstraintC24(aggregate, vlist);
            }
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

        private string WriteViolationDetailC24(string memberName, string rootName)
        {
            return $"Aggregate member {memberName} of aggregate {rootName} belongs to a different bounded context, which violates the aggregate bounded context constraint";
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
            if (aggregate.Root == null) return;   // a missing root is reported by C20
            var domain = domainList.GetDomainModelFirst(aggregate.Root);
            if (domain == null || domain is not Entity)
            {
                vlist.AddViolation(new Violation(
                    aggregate.Root,
                    Constraint.CONSTRAINT_C17,
                    ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C17),
                    WriteViolationDetailC17(aggregate.Root, DescribePattern(domain))));
            }
        }

        private void ValidateConstraintC18(AggregateCandidate aggregate, ViolationList vlist, DomainModelList domainList)
        {
            var parts = aggregate.Parts;
            foreach (var part in parts)
            {
                var domain = domainList.GetDomainModelFirst(part);
                if (domain is not Entity && domain is not ValueObject)
                {
                    vlist.AddViolation(new Violation(
                        part,
                        Constraint.CONSTRAINT_C18,
                        ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C18),
                        WriteViolationDetailC18(part, AggregateName(aggregate), DescribePattern(domain))));
                }
            }
        }

        private void ValidateConstraintC19(AggregateCandidate aggregate, AggregateIdentificationResult aggResult, ViolationList vlist)
        {
            var entityParts = aggregate.Entities.Where(e => e != aggregate.Root);

            foreach (var part in entityParts)
            {
                // entities in OTHER aggregates that hold this part (as an object or as an ID)
                var outsideHolders = aggResult.EntityReferences
                    .Where(r => r.ToEntity == part && !aggregate.Entities.Contains(r.FromEntity))
                    .Select(r => r.FromEntity)
                    .Distinct()
                    .ToList();

                if (outsideHolders.Count > 0)
                {
                    vlist.AddViolation(new Violation(
                        part,
                        Constraint.CONSTRAINT_C19,
                        ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C19),
                        WriteViolationDetailC19(part, AggregateName(aggregate), string.Join(", ", outsideHolders))));
                }
            }
        }

        private void ValidateConstraintC20(AggregateCandidate aggregate, ViolationList vlist)
        {
            var roots = aggregate.MemberTypes.Where(a => a.Value == AggregateType.AGGREGATE_ROOT)
                .Select(a => a.Key).ToList();
            if (roots.Count == 1) return;

            var name = AggregateName(aggregate);
            vlist.AddViolation(new Violation(
                name,
                Constraint.CONSTRAINT_C20,
                ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C20),
                WriteViolationDetailC20(name, roots.Count, string.Join(", ", roots))));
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
            vlist.AddViolation(new Violation(
                name,
                Constraint.CONSTRAINT_C21,
                ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C21),
                WriteViolationDetailC21(name, hasRoot, otherMembers.Count, string.Join(", ", otherMembers))));
        }

        private void ValidateConstraintC22(AggregateIdentificationResult aggResult, ViolationList vlist)
        {
            var aggregates = aggResult.StrictAggregates;
            foreach (var aggregate in aggregates)
            {
                var root = aggregate.Root;
                if (root != null && aggResult.FactoriesCreating(root).Count == 0)
                {
                    vlist.AddViolation(new Violation(
                        root,
                        Constraint.CONSTRAINT_C22,
                        ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C22),
                        WriteViolationDetailC22(root, root)));
                }

                var parts = aggregate.Parts;
                foreach (var part in parts)
                {
                    if (aggResult.FactoriesCreating(part).Count == 0)
                    {
                        vlist.AddViolation(new Violation(
                            part,
                            Constraint.CONSTRAINT_C22,
                            ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C22),
                            WriteViolationDetailC22(part, AggregateName(aggregate))));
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
                    vlist.AddViolation(new Violation(
                        root,
                        Constraint.CONSTRAINT_C23,
                        ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C23),
                        WriteViolationDetailC23(root)));
                }
            }
        }

        private void ValidateConstraintC24(AggregateCandidate aggregate, ViolationList vlist)
        {
            /*
             The objects within an aggregate should not
             be crosscutting different bounded contexts.
             */
            foreach (var member in aggregate.Members)
            {
                // TODO: bounded-context detection is not implemented yet.
                // Set this to true when the member's bounded context differs from the root's.
                bool inOtherBoundedContext = false;

                if (inOtherBoundedContext)
                {
                    vlist.AddViolation(new Violation(
                        member,
                        Constraint.CONSTRAINT_C24,
                        ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C24),
                        WriteViolationDetailC24(member, AggregateName(aggregate))));
                }
            }
        }
    }
}