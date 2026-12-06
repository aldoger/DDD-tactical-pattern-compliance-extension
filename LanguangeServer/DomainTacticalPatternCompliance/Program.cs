using DomainTacticalPatternCompliance.main.StructureInfo;
using DomainTacticalPatternCompliance.main.CodeValidation;
using DomainTacticalPatternCompliance.main.Identifier;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using DomainTacticalPatternCompliance.Main.Identifier;

namespace DomainTacticalPatternCompliance
{
    internal class Program
    {
        private static readonly HashSet<string> SkippedDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "bin", "obj", ".git", ".vs", ".vscode"
        };

        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            Converters = { new JsonStringEnumConverter() }
        };

        static int Main(string[] args)
        {
            try
            {
                List<string> files = args.Length > 0
                    ? FindCSharpFiles(args[0])
                    : ReadFilesFromStdin();
                Console.Error.WriteLine($"Analyzing {files.Count} files");

                ViolationList vlist = Analyze(files);

                WriteJson(vlist.Violations);
                return 0;
            }
            catch (Exception ex)
            {
                // The extension shows the first stderr line when the exit code is not 0.
                Console.Error.WriteLine($"{ex.GetType().Name}: {ex.Message}");
                Console.Error.WriteLine(ex.StackTrace);
                return 1;
            }
        }

        private static ViolationList Analyze(List<string> files)
        {
            var parser = new parser.Parser();
            parser.ParseFiles(files);
            var classes = parser.GetClasses().ToList();

            ClassStructureInfoList classStructureInfoList = new ClassStructureInfoList();
            foreach (var classDeclaration in classes)
            {
                var baseClassName = parser.GetBaseClassNameType(classDeclaration);
                var classInfo = new ClassStructureInfo(classDeclaration.Identifier.Text, baseClassName, classDeclaration);

                foreach (var method in parser.GetMethods(classDeclaration))
                {
                    var methodInfo = new MethodStructureInfo(method.Identifier.Text, method);
                    classInfo.AddMethod(methodInfo);
                }
                classStructureInfoList.AddClass(classInfo);
            }

            DomainModelList domainModelList = new DomainModelList();

            var domainEvents = DomainEventTypeCollector.CollectDetailed(parser.SyntaxTrees);

            foreach (var c in classStructureInfoList.Classes)
            {
                DomainModelIdentifier.IdentifyDomainModels(c, domainModelList, domainEvents: domainEvents);
            }

            var aggregateIdentifier = new AggregateIdentifier(parser.Compilation);
            var aggResult = aggregateIdentifier.Identify(domainModelList);

            var vlist = new ViolationList();

            foreach (var dm in domainModelList.DomainModels)
            {
                var validator = ValidatorFactory.GetValidator(dm, parser);
                validator.Validate(dm, vlist, domainModelList);
            }

            AggregateValidator aggregateValidator = new AggregateValidator();
            aggregateValidator.Validate(aggResult, vlist, domainModelList);

            AddLocations(vlist.Violations, classes);
            return vlist;
        }

        private static List<string> FindCSharpFiles(string folder)
        {
            var files = Directory.EnumerateFiles(folder, "*.cs")
                .Select(Path.GetFullPath)
                .ToList();
            foreach (var dir in Directory.EnumerateDirectories(folder))
            {
                if (!SkippedDirs.Contains(Path.GetFileName(dir)))
                    files.AddRange(FindCSharpFiles(dir));
            }
            return files;
        }

        private static List<string> ReadFilesFromStdin()
        {
            string text;
            using (var reader = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false)))
            {
                text = reader.ReadToEnd();
            }
            using (var doc = JsonDocument.Parse(text))
            {
                return doc.RootElement.GetProperty("files")
                    .EnumerateArray()
                    .Select(e => e.GetString())
                    .ToList();
            }
        }

        // Fills in File and Line for each violation from the declaration of its class.
        // A violation whose ClassName is not a class in the analyzed files (a factory method,
        // an aggregate without a root such as "[Tag]") keeps File and Line as null.
        private static void AddLocations(IEnumerable<Violation> violations, IEnumerable<BaseTypeDeclarationSyntax> classes)
        {
            var byName = new Dictionary<string, BaseTypeDeclarationSyntax>();
            foreach (var c in classes)
            {
                // partial classes: the first declaration wins
                if (!byName.ContainsKey(c.Identifier.Text)) byName.Add(c.Identifier.Text, c);
            }

            foreach (var v in violations)
            {
                if (v.ClassName == null || !byName.TryGetValue(v.ClassName, out var cls)) continue;

                var span = cls.Identifier.GetLocation().GetLineSpan();
                if (string.IsNullOrEmpty(span.Path)) continue;   // parsed without a file path

                // Roslyn counts lines from 0; editors show them from 1.
                v.SetLocation(span.Path, span.StartLinePosition.Line + 1);
            }
        }

        private static void WriteJson(List<Violation> violations)
        {
            byte[] json = JsonSerializer.SerializeToUtf8Bytes(violations, JsonOptions);
            using (var stdout = Console.OpenStandardOutput())
            {
                stdout.Write(json, 0, json.Length);
                stdout.Flush();
            }
        }
    }
}