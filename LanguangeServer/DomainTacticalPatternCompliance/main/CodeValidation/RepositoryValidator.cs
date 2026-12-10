using DomainTacticalPatternCompliance.main.Identifier;
using DomainTacticalPatternCompliance.main.StructureInfo;
using DomainTacticalPatternCompliance.parser;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DomainTacticalPatternCompliance.main.CodeValidation
{
    public class RepositoryValidator : DomainObjectValidate
    {
        public RepositoryValidator(Parser par) : base(par)
        { }

        public override void Validate(DomainModelStruct domainModel, ViolationList vlist, DomainModelList domainList)
        {
            Repository rp = (Repository)domainModel;
            ValidateConstraintC12(rp, domainList, vlist);
            ValidateConstraintC13(rp, vlist);
            ValidateConstraintC14(rp, domainList, vlist);
        }

        private string WriteViolationDetailC12(string className)
        {
            return $"Repository {className} does not have a method that takes or returns an entity, value object, or aggregate root, so it does not specify the object it accesses";
        }

        private string WriteViolationDetailC13(string className, string memberName)
        {
            return $"Repository {className} has a property or field called {memberName}, but a repository should not have attributes of its own";
        }

        private string WriteViolationDetailC14(string className, string otherPatterns)
        {
            return $"Repository {className} is also designed as {otherPatterns}, but a repository should not be designed as other patterns at the same time";
        }

        private void ValidateConstraintC12(Repository rp, DomainModelList domainList, ViolationList vlist)
        {
            if (rp.ClassInfo == null) return;
            var found = new HashSet<string>();

            foreach (var method in rp.ClassInfo.Methods)
            {
                var decl = method.MethodDeclaration;

                var typeNames = parser.GetMethodParameters(decl)
                    .SelectMany(p => parser.GetTypeNames(p.Type))
                    .Concat(parser.GetTypeNames(decl.ReturnType));

                foreach (var name in typeNames)
                {
                    var dm = domainList.GetDomainModelFirst(name);
                    if (dm != null && (dm is Entity || dm is ValueObject || dm is Aggregate))
                        found.Add(name);
                }
            }

            if (found.Count == 0)
            {
                vlist.AddViolation(new Violation(
                    rp.ClassInfo.ClassName,
                    Constraint.CONSTRAINT_C12,
                    ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C12),
                    WriteViolationDetailC12(rp.ClassInfo.ClassName)));
            }
        }

        private void ValidateConstraintC13(Repository rp, ViolationList vlist)
        {
            if (rp.ClassInfo == null) return;
            var properties = parser.GetProperties(rp.ClassInfo.ClassDeclaration);
            foreach (var property in properties)
            {
                Violation violation = new Violation(
                    rp.ClassInfo.ClassName,
                    Constraint.CONSTRAINT_C13,
                    ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C13),
                    WriteViolationDetailC13(rp.ClassInfo.ClassName, property.Identifier.Text));
                violation.SetLocation(parser.GetFilePath(rp.ClassInfo.ClassDeclaration), property.GetLocation().GetLineSpan().StartLinePosition.Line + 1);
                vlist.AddViolation(violation);
            }
            var fields = parser.GetFields(rp.ClassInfo.ClassDeclaration);
            foreach (var field in fields)
            {
                foreach (var f in field.Declaration.Variables)
                {
                    Violation violation = new Violation(
                        rp.ClassInfo.ClassName,
                        Constraint.CONSTRAINT_C13,
                        ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C13),
                        WriteViolationDetailC13(rp.ClassInfo.ClassName, f.Identifier.Text));
                    violation.SetLocation(parser.GetFilePath(rp.ClassInfo.ClassDeclaration), f.GetLocation().GetLineSpan().StartLinePosition.Line + 1);
                    vlist.AddViolation(violation);
                }
            }
        }

        private void ValidateConstraintC14(Repository rp, DomainModelList domainList, ViolationList vlist)
        {
            if (rp.ClassInfo == null) return;
            var domainModels = domainList.GetDomainModel(rp.ClassInfo.ClassName);
            if (domainModels == null || domainModels.Count() <= 1) return;

            var otherPatterns = domainModels
                .Where(dm => !(dm is Repository))
                .Select(dm => dm.GetType().Name)
                .Distinct()
                .ToList();
            if (otherPatterns.Count != 0)
            {
                Violation violation = new Violation(
                   rp.ClassInfo.ClassName,
                   Constraint.CONSTRAINT_C14,
                   ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C14),
                   WriteViolationDetailC14(rp.ClassInfo.ClassName, string.Join(", ", otherPatterns)));
                violation.SetLocation(parser.GetFilePath(rp.ClassInfo.ClassDeclaration), rp.ClassInfo.ClassDeclaration.GetLocation().GetLineSpan().StartLinePosition.Line + 1);
                vlist.AddViolation(violation);
            }

            var otherKind = rp.ClassInfo.OtherKinds.Where(k => k.Kind != DomainModelKind.Repository).Select(k => k.Kind.ToString()).Distinct().ToList();
            if (otherKind.Count > 0)
            {
                Violation violation = new Violation(
                   rp.ClassInfo.ClassName,
                   Constraint.CONSTRAINT_C14,
                   ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C14),
                   WriteViolationDetailC14(rp.ClassInfo.ClassName, string.Join(", ", otherKind)));
                violation.SetLocation(parser.GetFilePath(rp.ClassInfo.ClassDeclaration), rp.ClassInfo.ClassDeclaration.GetLocation().GetLineSpan().StartLinePosition.Line + 1);
                vlist.AddViolation(violation);
            }
        }
    }
}