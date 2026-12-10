using DomainTacticalPatternCompliance.main.Identifier;
using DomainTacticalPatternCompliance.main.StructureInfo;
using DomainTacticalPatternCompliance.parser;
using System;

namespace DomainTacticalPatternCompliance.main.CodeValidation
{
    public class DomainEventValidator : DomainObjectValidate
    {
        public DomainEventValidator(Parser par) : base(par)
        { }

        public override void Validate(DomainModelStruct domainModel, ViolationList vlist, DomainModelList domainList)
        {
            DomainEvent de = (DomainEvent)domainModel;
            ValidateConstraintC5(de, vlist);
            ValidateConstraintC6(de, vlist);
            ValidateConstraintC7(de, vlist);
            ValidateConstraintC8(de, vlist);
            ValidateConstraintC9(de, domainList, vlist);
        }

        private string WriteViolationDetailC5(string className)
        {
            return $"Domain Event {className} does not have a property or field that contains 'Id' in its name, so it has no identity to distinguish it from other events";
        }

        private string WriteViolationDetailC6(string className)
        {
            return $"Domain Event {className} does not have a property or field that contains 'Id' in its name, so its identity is not composed of its own attributes";
        }

        private string WriteViolationDetailC7(string className)
        {
            return $"Domain Event {className} does not have a timestamp property or field (e.g. DateTime), so it does not record when the event happened";
        }

        private string WriteViolationDetailC8(string className, string memberName)
        {
            return $"Domain Event {className} has a property or field called {memberName} that is mutable, which violates the immutability constraint";
        }

        private string WriteViolationDetailC9(string className, bool hasPublisher, bool hasSubscriber)
        {
            if (!hasPublisher && !hasSubscriber)
                return $"Domain Event {className} does not specify a publisher that raises it or a subscriber that handles it";
            if (!hasPublisher)
                return $"Domain Event {className} does not specify a publisher that raises it";
            return $"Domain Event {className} does not specify a subscriber that handles it";
        }

        private void ValidateConstraintC5(DomainEvent de, ViolationList vlist)
        {
            if (de.ClassInfo == null) return;
            var properties = parser.GetProperties(de.ClassInfo.ClassDeclaration);
            foreach (var property in properties)
            {
                if (Util.Util.ContainsId(property.Identifier.Text)) return;
            }
            var fields = parser.GetFields(de.ClassInfo.ClassDeclaration);
            foreach (var field in fields)
            {
                foreach (var f in field.Declaration.Variables)
                {
                    if (Util.Util.ContainsId(f.Identifier.Text)) return;
                }
            }
            Violation violation = new Violation(
                de.ClassInfo.ClassName,
                Constraint.CONSTRAINT_C5,
                ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C5),
                WriteViolationDetailC5(de.ClassInfo.ClassName));
            violation.SetLocation(parser.GetFilePath(de.ClassInfo.ClassDeclaration), de.ClassInfo.ClassDeclaration.GetLocation().GetLineSpan().StartLinePosition.Line + 1);
            vlist.AddViolation(violation);
        }

        private void ValidateConstraintC6(DomainEvent de, ViolationList vlist)
        {
            if (de.ClassInfo == null) return;
            var totalIdProperties = 0;
            var properties = parser.GetProperties(de.ClassInfo.ClassDeclaration);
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
            if (totalIdProperties == 0)
            {
                Violation violation = new Violation(
                     de.ClassInfo.ClassName,
                     Constraint.CONSTRAINT_C6,
                     ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C6),
                     WriteViolationDetailC6(de.ClassInfo.ClassName));
                violation.SetLocation(parser.GetFilePath(de.ClassInfo.ClassDeclaration), de.ClassInfo.ClassDeclaration.GetLocation().GetLineSpan().StartLinePosition.Line + 1);
                vlist.AddViolation(violation);
            }
        }

        private void ValidateConstraintC7(DomainEvent de, ViolationList vlist)
        {
            if (de.ClassInfo == null) return;
            var properties = parser.GetProperties(de.ClassInfo.ClassDeclaration);
            foreach (var property in properties)
            {
                if (parser.IsTemporalSyntax(property)) return;
            }
            var fields = parser.GetFields(de.ClassInfo.ClassDeclaration);
            foreach (var field in fields)
            {
                if (parser.IsTemporalSyntax(field)) return;
            }
            Violation violation = new Violation(
                 de.ClassInfo.ClassName,
                 Constraint.CONSTRAINT_C7,
                 ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C7),
                 WriteViolationDetailC7(de.ClassInfo.ClassName));
            violation.SetLocation(parser.GetFilePath(de.ClassInfo.ClassDeclaration), de.ClassInfo.ClassDeclaration.GetLocation().GetLineSpan().StartLinePosition.Line + 1);
            vlist.AddViolation(violation);
        }

        private void ValidateConstraintC8(DomainEvent de, ViolationList vlist)
        {
            if (de.ClassInfo == null) return;
            var properties = parser.GetProperties(de.ClassInfo.ClassDeclaration);
            foreach (var property in properties)
            {
                if (!parser.IsPropertyImmutable(property))
                {
                    Violation violation = new Violation(
                        de.ClassInfo.ClassName,
                        Constraint.CONSTRAINT_C8,
                        ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C8),
                        WriteViolationDetailC8(de.ClassInfo.ClassName, property.Identifier.Text));
                    violation.SetLocation(parser.GetFilePath(de.ClassInfo.ClassDeclaration), property.GetLocation().GetLineSpan().StartLinePosition.Line + 1);
                    vlist.AddViolation(violation);
                }
            }
            var fields = parser.GetFields(de.ClassInfo.ClassDeclaration);
            foreach (var field in fields)
            {
                if (!parser.IsFieldImmutable(field))
                {
                    // one field declaration can declare several variables (private int a, b;)
                    foreach (var f in field.Declaration.Variables)
                    {
                        Violation violation = new Violation(
                            de.ClassInfo.ClassName,
                            Constraint.CONSTRAINT_C8,
                            ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C8),
                            WriteViolationDetailC8(de.ClassInfo.ClassName, f.Identifier.Text));
                        violation.SetLocation(parser.GetFilePath(de.ClassInfo.ClassDeclaration), f.GetLocation().GetLineSpan().StartLinePosition.Line + 1);
                        vlist.AddViolation(violation);
                    }
                }
            }
        }

        private void ValidateConstraintC9(DomainEvent de, DomainModelList domainList, ViolationList vlist)
        {
            if (de.ClassInfo == null) return;

            bool hasPublisher = de.HasPublisher;
            bool hasSubscriber = de.HasSubscriber;

            if (!hasPublisher || !hasSubscriber)
            {
                Violation violation = new Violation(
                    de.ClassInfo.ClassName,
                    Constraint.CONSTRAINT_C9,
                    ConstraintDescriptions.GetDescription(Constraint.CONSTRAINT_C9),
                    WriteViolationDetailC9(de.ClassInfo.ClassName, hasPublisher, hasSubscriber));
                violation.SetLocation(parser.GetFilePath(de.ClassInfo.ClassDeclaration), de.ClassInfo.ClassDeclaration.GetLocation().GetLineSpan().StartLinePosition.Line + 1);
                vlist.AddViolation(violation);
            }
        }
    }
}