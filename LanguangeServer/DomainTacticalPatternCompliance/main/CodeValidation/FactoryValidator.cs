using DomainTacticalPatternCompliance.main.Identifier;
using DomainTacticalPatternCompliance.main.StructureInfo;
using System;
using System.Linq;
using DomainTacticalPatternCompliance.parser;

namespace DomainTacticalPatternCompliance.main.CodeValidation
{
    public class FactoryValidator : DomainObjectValidate
    {
        public FactoryValidator(Parser par) : base(par)
        { }

        public override void Validate(DomainModelStruct domainModel, ViolationList vlist, DomainModelList domainList)
        {
            Factory fc = (Factory)domainModel;
            ValidateConstraintC15(fc, domainList, vlist);
            ValidateConstraintC16(fc, domainList, vlist);
        }

        private string WriteViolationDetailC15(string methodName, string returnType)
        {
            if (string.IsNullOrEmpty(returnType))
                return $"Factory method {methodName} does not return an object, so it does not specify the object it creates";
            return $"Factory method {methodName} returns {returnType}, which is not an entity, value object, or aggregate root";
        }

        private string WriteViolationDetailC15(string className, string methodName, string returnType)
        {
            if (string.IsNullOrEmpty(returnType))
                return $"Factory {className} has a method called {methodName} that does not return an object, so it does not specify the object it creates";
            return $"Factory {className} has a method called {methodName} that returns {returnType}, which is not an entity, value object, or aggregate root";
        }

        private string WriteViolationDetailC16(string factoryName, string otherPatterns)
        {
            return $"Factory {factoryName} is also designed as {otherPatterns}, but a factory should not be designed as other patterns at the same time";
        }

        private void ValidateConstraintC15(Factory fc, DomainModelList domainList, ViolationList vlist)
        {
            if (fc.IsMethod && fc.MethodInfo != null)
            {
                var returnType = fc.MethodInfo.Facts?.ReturnType;
                if (!IsEntityOrValueObjectOrAggregate(returnType, domainList))
                {
                    Violation violation = new Violation(
                        fc.MethodInfo.MethodName,
                        Constraint.CONSTRAINT_C15,
                        ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C15),
                        WriteViolationDetailC15(fc.MethodInfo.MethodName, returnType));
                    violation.SetLocation(parser.GetFilePath(fc.MethodInfo.MethodDeclaration), fc.MethodInfo.MethodDeclaration.GetLocation().GetLineSpan().StartLinePosition.Line + 1);
                    vlist.AddViolation(violation);
                }
                return;
            }

            if (fc.IsClass && fc.ClassInfo != null)
            {
                foreach (var method in fc.ClassInfo.Methods)
                {
                    if (parser.IsMethodPrivate(method.MethodDeclaration)) continue;
                    var returnType = method.Facts?.ReturnType;
                    if (!IsEntityOrValueObjectOrAggregate(returnType, domainList))
                    {
                        Violation violation = new Violation(
                             fc.ClassInfo.ClassName,
                             Constraint.CONSTRAINT_C15,
                             ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C15),
                             WriteViolationDetailC15(fc.ClassInfo.ClassName, method.MethodName, returnType));
                        violation.SetLocation(parser.GetFilePath(method.MethodDeclaration), method.MethodDeclaration.GetLocation().GetLineSpan().StartLinePosition.Line + 1);
                        vlist.AddViolation(violation);
                    }
                }
            }
        }

        private bool IsEntityOrValueObjectOrAggregate(string typeName, DomainModelList domainList)
        {
            if (typeName == null) return false;
            var domainModel = domainList.GetDomainModelFirst(typeName);
            if (domainModel == null) return false;
            return domainModel is Entity || domainModel is ValueObject || domainModel is Aggregate;
        }

        private void ValidateConstraintC16(Factory fc, DomainModelList domainList, ViolationList vlist)
        {
            if (fc.ClassInfo == null) return;
            var domainModels = domainList.GetDomainModel(fc.ClassInfo.ClassName);
            if (domainModels == null || domainModels.Count <= 1) return;

            string factoryName = fc.IsMethod && fc.MethodInfo != null
                ? fc.MethodInfo.MethodName
                : fc.ClassInfo.ClassName;

            // the other patterns this class is also designed as, e.g. "Entity, Repository"
            var otherPatterns = domainModels
                .Where(dm => !(dm is Factory))
                .Select(dm => dm.GetType().Name)
                .Distinct()
                .ToList();
            if (otherPatterns.Count != 0)
            {
                Violation violation = new Violation(
                   factoryName,
                   Constraint.CONSTRAINT_C16,
                   ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C16),
                   WriteViolationDetailC16(factoryName, string.Join(", ", otherPatterns)));
                 violation.SetLocation(parser.GetFilePath(fc.ClassInfo.ClassDeclaration), fc.ClassInfo.ClassDeclaration.GetLocation().GetLineSpan().StartLinePosition.Line + 1);
                 vlist.AddViolation(violation);

                return;
            }

            var otherKind = fc.ClassInfo.OtherKinds.Where(k => k.Kind != DomainModelKind.Factory).Select(k => k.Kind.ToString()).Distinct().ToList();
            if(otherKind.Count > 0)
            {
                Violation violation = new Violation(
                   factoryName,
                   Constraint.CONSTRAINT_C16,
                   ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C16),
                   WriteViolationDetailC16(factoryName, string.Join(", ", otherKind)));
                violation.SetLocation(parser.GetFilePath(fc.ClassInfo.ClassDeclaration), fc.ClassInfo.ClassDeclaration.GetLocation().GetLineSpan().StartLinePosition.Line + 1);
                vlist.AddViolation(violation);
            }
        }
    }
}