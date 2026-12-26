using DomainTacticalPatternCompliance.main.StructureInfo;
using DomainTacticalPatternCompliance.main.CodeValidation;
using DomainTacticalPatternCompliance.main.Identifier;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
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
                // Every argument is a folder (e.g. the Domain and the Infrastructure project);
                // without arguments the file list comes from stdin (the VS Code extension).
                List<string> files = args.Length > 0
                    ? FindCSharpFiles(args)
                    : ReadFilesFromStdin();
                files = DistinctFiles(files);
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
                var classInfo = new ClassStructureInfo(classDeclaration.Identifier.Text, classDeclaration);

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
                DomainModelIdentifier.IdentifyDomainModels(c, domainModelList, domainEvents);
                // method berstereotype "factory" di entity / value object → langsung disimpan sebagai factory method
                domainModelList.AddFactoryMethods(c);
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
            // Each validator sets File and Line itself; aggregate violations keep them null.
            aggregateValidator.Validate(aggResult, vlist, domainModelList);

            return vlist;
        }

        private static List<string> FindCSharpFiles(IEnumerable<string> folders)
        {
            var files = new List<string>();
            foreach (var folder in folders)
            {
                if (!Directory.Exists(folder))
                    throw new DirectoryNotFoundException($"Folder not found: {folder}");
                files.AddRange(FindCSharpFiles(folder));
            }
            return files;
        }

        private static List<string> DistinctFiles(IEnumerable<string> files)
        {
            var comparer = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) || RuntimeInformation.IsOSPlatform(OSPlatform.OSX)
                ? StringComparer.OrdinalIgnoreCase
                : StringComparer.Ordinal;
            return files
                .Where(f => !string.IsNullOrWhiteSpace(f))
                .Select(Path.GetFullPath)
                .Distinct(comparer)
                .ToList();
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