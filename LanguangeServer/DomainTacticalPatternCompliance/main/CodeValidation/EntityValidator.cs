using DomainTacticalPatternCompliance.main.Identifier;
using DomainTacticalPatternCompliance.main.StructureInfo;
using DomainTacticalPatternCompliance.parser;


namespace DomainTacticalPatternCompliance.main.CodeValidation
{
    public class EntityValidator : DomainObjectValidate
    {
        public EntityValidator(Parser par) : base(par)
        { }

        public override void Validate(DomainModelStruct domainModel, ViolationList vlist, DomainModelList domainList)
        {
            Entity entity = (Entity)domainModel;
            ValidateConstraintC1(entity, vlist);
            ValidateConstraintC2(entity, vlist);
        }

        private string WriteViolationDetailC1(string className)
        {
            return $"Entity {className} does not have a property or field that contains 'Id' in its name, so it has no identity to distinguish it from other entities";
        }

        private string WriteViolationDetailC2(string className)
        {
            return $"Entity {className} does not have a property or field that contains 'Id' in its name, so its identity is not composed of its own attributes";
        }

        private void ValidateConstraintC1(Entity entity, ViolationList vlist)
        {
            if (entity.ClassInfo == null) return;
            var properties = parser.GetProperties(entity.ClassInfo.ClassDeclaration);
            foreach (var property in properties)
            {
                if (Util.Util.ContainsId(property.Identifier.Text)) return;
            }
            var fields = parser.GetFields(entity.ClassInfo.ClassDeclaration);
            foreach (var field in fields)
            {
                foreach (var f in field.Declaration.Variables)
                {
                    if (Util.Util.ContainsId(f.Identifier.Text)) return;
                }
            }
            Violation violation = new Violation(
                entity.ClassInfo.ClassName,
                Constraint.CONSTRAINT_C1,
                ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C1),
                WriteViolationDetailC1(entity.ClassInfo.ClassName));
            violation.SetLocation(parser.GetFilePath(entity.ClassInfo.ClassDeclaration), entity.ClassInfo.ClassDeclaration.GetLocation().GetLineSpan().StartLinePosition.Line + 1);
            vlist.AddViolation(violation);
        }

        private void ValidateConstraintC2(Entity entity, ViolationList vlist)
        {
            if (entity.ClassInfo == null) return;
            var countPropertyId = 0;
            var properties = parser.GetProperties(entity.ClassInfo.ClassDeclaration);
            foreach (var property in properties)
            {
                if (Util.Util.ContainsId(property.Identifier.Text)) countPropertyId++;
            }
            var fields = parser.GetFields(entity.ClassInfo.ClassDeclaration);
            foreach (var field in fields)
            {
                foreach (var f in field.Declaration.Variables)
                {
                    if (Util.Util.ContainsId(f.Identifier.Text)) countPropertyId++;
                }
            }
            if (countPropertyId == 0)
            {
                Violation violation = new Violation(
                     entity.ClassInfo.ClassName,
                     Constraint.CONSTRAINT_C2,
                     ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C2),
                     WriteViolationDetailC2(entity.ClassInfo.ClassName));
                violation.SetLocation(parser.GetFilePath(entity.ClassInfo.ClassDeclaration), entity.ClassInfo.ClassDeclaration.GetLocation().GetLineSpan().StartLinePosition.Line + 1);
                vlist.AddViolation(violation);
            }
        }
    }
}