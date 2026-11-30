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
            bool c1 = ValidateConstraintC1(entity);
            bool c2 = ValidateConstraintC2(entity);

            if (!c1) Util.Util.AddViolation(vlist, entity.Name, Constraint.CONSTRAINT_C1);
            if (!c2) Util.Util.AddViolation(vlist, entity.Name, Constraint.CONSTRAINT_C2);
        }

        private bool ValidateConstraintC1(Entity entity)
        {
            if (entity.ClassInfo == null) return false;
            var properties = parser.GetProperties(entity.ClassInfo.ClassDeclaration);
            foreach(var property in properties)
            {
                if(Util.Util.ContainsId(property.Identifier.Text)) return true;
            }
            var fields = parser.GetFields(entity.ClassInfo.ClassDeclaration);
            foreach (var field in fields)
            {
                foreach (var f in field.Declaration.Variables)
                {
                    if (Util.Util.ContainsId(f.Identifier.Text)) return true;
                }
            }
            return false;
        }

        private bool ValidateConstraintC2(Entity entity)
        {
            var countPropertyId = 0;
            if (entity.ClassInfo == null) return false;
            var properties = parser.GetProperties(entity.ClassInfo.ClassDeclaration);
            foreach (var property in properties)
            {
                if(Util.Util.ContainsId(property.Identifier.Text)) countPropertyId++;
            }
            var fields = parser.GetFields(entity.ClassInfo.ClassDeclaration);
            foreach (var field in fields)
            {
                foreach (var f in field.Declaration.Variables)
                {
                    if (Util.Util.ContainsId(f.Identifier.Text)) countPropertyId++;
                }
            }
            return countPropertyId > 0;
        }
    }
}
