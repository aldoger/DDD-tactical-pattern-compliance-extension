using DomainTacticalPatternCompliance.main.Identifier;
using DomainTacticalPatternCompliance.main.StructureInfo;
using DomainTacticalPatternCompliance.parser;
using System;
using System.Xml.Linq;

namespace DomainTacticalPatternCompliance.main.CodeValidation
{
    public class DomainEventValidator : DomainObjectValidate
    {
        public DomainEventValidator(Parser par) : base(par)
        { }
        public override void Validate(DomainModelStruct domainModel, ViolationList vlist, DomainModelList domainList)
        {
            DomainEvent de = (DomainEvent)domainModel;
            bool c5 = ValidateConstraintC5(de);
            bool c6 = ValidateConstraintC6(de);
            bool c7 = ValidateConstraintC7(de);
            bool c8 = ValidateConstraintC8(de);
            bool c9 = ValidateConstraintC9(de);

            if (!c5) Util.Util.AddViolation(vlist, de.ClassInfo.ClassName, Constraint.CONSTRAINT_C5);
            if (!c6) Util.Util.AddViolation(vlist, de.ClassInfo.ClassName, Constraint.CONSTRAINT_C6);
            if (!c7) Util.Util.AddViolation(vlist, de.ClassInfo.ClassName, Constraint.CONSTRAINT_C7);
            if (!c8) Util.Util.AddViolation(vlist, de.ClassInfo.ClassName, Constraint.CONSTRAINT_C8);
            if (!c9) Util.Util.AddViolation(vlist, de.ClassInfo.ClassName, Constraint.CONSTRAINT_C9);
        }

        private bool ValidateConstraintC5(DomainEvent de)
        {
            if (de.ClassInfo == null) return false;
            var properties = parser.GetProperties(de.ClassInfo.ClassDeclaration);
            foreach(var property in properties)
            {
                if (Util.Util.ContainsId(property.Identifier.Text)) return true;
            }
            var fields = parser.GetFields(de.ClassInfo.ClassDeclaration);
            foreach (var field in fields)
            {
                foreach (var f in field.Declaration.Variables)
                {
                    if (Util.Util.ContainsId(f.Identifier.Text)) return true;
                }
            }
            return false;
        }

        private bool ValidateConstraintC6(DomainEvent de)
        {
            if (de.ClassInfo == null) return false;
            var properties = parser.GetProperties(de.ClassInfo.ClassDeclaration);
            var totalIdProperties = 0;
            foreach (var property in properties)
            {
                if (Util.Util.ContainsId(property.Identifier.Text)) totalIdProperties++;
            }
            var fields = parser.GetFields(de.ClassInfo.ClassDeclaration);
            foreach (var field in fields)
            {
                foreach (var f in field.Declaration.Variables)
                {
                    if (Util.Util.ContainsId(f.Identifier.Text)) totalIdProperties++;
                }
            }
            return totalIdProperties > 0;
        }

        private bool ValidateConstraintC7(DomainEvent de)
        {
            if (de.ClassInfo == null) return false;
            var properties = parser.GetProperties(de.ClassInfo.ClassDeclaration);
            foreach(var property in properties)
            {
                if (parser.IsTemporalSyntax(property)) return true;
            }
            var fields = parser.GetFields(de.ClassInfo.ClassDeclaration);
            foreach (var field in fields)
            {
                if (parser.IsTemporalSyntax(field)) return true;
            }
            return false;
        }

        private bool ValidateConstraintC8(DomainEvent de)
        {
            if (de.ClassInfo == null) return false;
            var properties = parser.GetProperties(de.ClassInfo.ClassDeclaration);
            foreach (var property in properties)
            {
                if (!parser.IsPropertyImmutable(property)) return false;
            }
            var fields = parser.GetFields(de.ClassInfo.ClassDeclaration);
            foreach (var field in fields)
            {
                if (!parser.IsFieldImmutable(field)) return false;
            }
            return true;
        }

        private bool ValidateConstraintC9(DomainEvent de)
        {
            
            return true;
        }
    }
}
