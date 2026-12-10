using DomainTacticalPatternCompliance.main.Identifier;
using System;
using DomainTacticalPatternCompliance.main.StructureInfo;
using DomainTacticalPatternCompliance.parser;
using System.Linq;

namespace DomainTacticalPatternCompliance.main.CodeValidation
{
    public class DomainServiceValidator : DomainObjectValidate
    {
        public DomainServiceValidator(Parser par) : base(par)
        { }

        public override void Validate(DomainModelStruct domainModel, ViolationList vlist, DomainModelList domainList)
        {
            DomainService ds = (DomainService)domainModel;
            ValidateConstraintC10(ds, vlist);
            ValidateConstraintC11(ds, domainList, vlist);
        }

        private string WriteViolationDetailC10(string className, string memberName)
        {
            return $"Domain Service {className} has a property or field called {memberName} that holds state, which violates the stateless constraint";
        }

        private string WriteViolationDetailC11(string className, string otherPatterns)
        {
            return $"Domain Service {className} is also designed as {otherPatterns}, but a domain service should not be designed as other patterns at the same time";
        }

        private void ValidateConstraintC10(DomainService ds, ViolationList vlist)
        {
            if (ds.ClassInfo == null) return;
            var properties = parser.GetProperties(ds.ClassInfo.ClassDeclaration);
            foreach (var property in properties)
            {
                Violation violation = new Violation(
                    ds.ClassInfo.ClassName,
                    Constraint.CONSTRAINT_C10,
                    ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C10),
                    WriteViolationDetailC10(ds.ClassInfo.ClassName, property.Identifier.Text));
                violation.SetLocation(parser.GetFilePath(ds.ClassInfo.ClassDeclaration), property.GetLocation().GetLineSpan().StartLinePosition.Line + 1);
                vlist.AddViolation(violation);
            }
            var fields = parser.GetFields(ds.ClassInfo.ClassDeclaration);
            foreach (var field in fields)
            {
                foreach (var f in field.Declaration.Variables)
                {
                    Violation violation = new Violation(
                        ds.ClassInfo.ClassName,
                        Constraint.CONSTRAINT_C10,
                        ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C10),
                        WriteViolationDetailC10(ds.ClassInfo.ClassName, f.Identifier.Text));
                    violation.SetLocation(parser.GetFilePath(ds.ClassInfo.ClassDeclaration), f.GetLocation().GetLineSpan().StartLinePosition.Line + 1);
                    vlist.AddViolation(violation);
                }
            }
        }

        private void ValidateConstraintC11(DomainService ds, DomainModelList domainModelList, ViolationList vlist)
        {
            var domainModels = domainModelList.GetDomainModel(ds.Name);
            if (domainModels == null || domainModels.Count() <= 1) return;

            // the other patterns this class is also designed as, e.g. "Entity, Repository"
            var otherPatterns = domainModels
                .Where(dm => !(dm is DomainService))
                .Select(dm => dm.GetType().Name)
                .Distinct()
                .ToList();
            if (otherPatterns.Count != 0)
            {
                Violation violation = new Violation(
                   ds.ClassInfo.ClassName,
                   Constraint.CONSTRAINT_C11,
                   ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C11),
                   WriteViolationDetailC11(ds.ClassInfo.ClassName, string.Join(", ", otherPatterns)));
                violation.SetLocation(parser.GetFilePath(ds.ClassInfo.ClassDeclaration), ds.ClassInfo.ClassDeclaration.GetLocation().GetLineSpan().StartLinePosition.Line + 1);
                vlist.AddViolation(violation);
            } 

            var otherKind = ds.ClassInfo.OtherKinds.Where(k => k.Kind != DomainModelKind.DomainService).Select(k => k.Kind.ToString()).Distinct().ToList();
            if (otherKind.Count > 0)
            {
                Violation violation = new Violation(
                   ds.ClassInfo.ClassName,
                   Constraint.CONSTRAINT_C11,
                   ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C11),
                   WriteViolationDetailC11(ds.ClassInfo.ClassName, string.Join(", ", otherKind)));
                violation.SetLocation(parser.GetFilePath(ds.ClassInfo.ClassDeclaration), ds.ClassInfo.ClassDeclaration.GetLocation().GetLineSpan().StartLinePosition.Line + 1);
                vlist.AddViolation(violation);
            }
        }
    }
}