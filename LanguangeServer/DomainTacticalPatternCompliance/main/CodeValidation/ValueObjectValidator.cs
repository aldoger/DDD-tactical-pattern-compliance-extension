using DomainTacticalPatternCompliance.main.Identifier;
using System;
using DomainTacticalPatternCompliance.main.StructureInfo;
using DomainTacticalPatternCompliance.parser;

namespace DomainTacticalPatternCompliance.main.CodeValidation
{
    public class ValueObjectValidator : DomainObjectValidate
    {
        public ValueObjectValidator(Parser par) : base(par)
        { }

        public override void Validate(DomainModelStruct domainModel, ViolationList vlist, DomainModelList domainList)
        {
            ValueObject vo = (ValueObject)domainModel;
            ValidateConstraintC3(vo, vlist);
            ValidateConstraintC4(vo, vlist);
        }

        private string WriteViolationDetailC3(string className, string memberName)
        {
            return $"Value Object {className} has a property or field called {memberName} that contains 'Id' in its name, which is identified as an identity";
        }

        private string WriteViolationDetailC4(string className, string memberName)
        {
            return $"Value Object {className} has a property or field called {memberName} that is mutable, which violates the immutability constraint";
        }

        private void ValidateConstraintC3(ValueObject vo, ViolationList vlist)
        {
            if (vo.ClassInfo == null) return;
            var properties = parser.GetProperties(vo.ClassInfo.ClassDeclaration);
            foreach (var property in properties)
            {
                if (Util.Util.ContainsId(property.Identifier.Text))
                {
                    vlist.AddViolation(new Violation(
                        vo.ClassInfo.ClassName,
                        Constraint.CONSTRAINT_C3,
                        ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C3),
                        WriteViolationDetailC3(vo.ClassInfo.ClassName, property.Identifier.Text)));
                }
            }
            var fields = parser.GetFields(vo.ClassInfo.ClassDeclaration);
            foreach (var field in fields)
            {
                foreach (var f in field.Declaration.Variables)
                {
                    if (Util.Util.ContainsId(f.Identifier.Text))
                    {
                        vlist.AddViolation(new Violation(
                            vo.ClassInfo.ClassName,
                            Constraint.CONSTRAINT_C3,
                            ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C3),
                            WriteViolationDetailC3(vo.ClassInfo.ClassName, f.Identifier.Text)));
                    }
                }
            }
        }

        private void ValidateConstraintC4(ValueObject vo, ViolationList vlist)
        {
            if (vo.ClassInfo == null) return;
            var properties = parser.GetProperties(vo.ClassInfo.ClassDeclaration);
            foreach (var property in properties)
            {
                if (!parser.IsPropertyImmutable(property))
                {
                    vlist.AddViolation(new Violation(
                        vo.ClassInfo.ClassName,
                        Constraint.CONSTRAINT_C4,
                        ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C4),
                        WriteViolationDetailC4(vo.ClassInfo.ClassName, property.Identifier.Text)));
                }
            }
            var fields = parser.GetFields(vo.ClassInfo.ClassDeclaration);
            foreach (var field in fields)
            {
                if (!parser.IsFieldImmutable(field))
                {
                    // one field declaration can declare several variables (private int a, b;)
                    foreach (var f in field.Declaration.Variables)
                    {
                        vlist.AddViolation(new Violation(
                            vo.ClassInfo.ClassName,
                            Constraint.CONSTRAINT_C4,
                            ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C4),
                            WriteViolationDetailC4(vo.ClassInfo.ClassName, f.Identifier.Text)));
                    }
                }
            }
        }
    }
}