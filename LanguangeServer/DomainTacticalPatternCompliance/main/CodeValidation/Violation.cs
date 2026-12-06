using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DomainTacticalPatternCompliance.main.CodeValidation
{
    public class Violation
    {
        public string ClassName { get; }
        public Constraint Constraint { get; }
        public string Message { get; }
        public string Detail { get; }
        public string File { get; private set; }
        public int? Line { get; private set; }   // 1-based, as the editor shows it

        public Violation(
            string className,
            Constraint constraint,
            string message,
            string detail
        )
        {
            ClassName = className;
            Constraint = constraint;
            Message = message;
            Detail = detail;
        }

        public void SetLocation(string file, int line)
        {
            File = file;
            Line = line;
        }

        public override string ToString()
        {
            return $"Class: {ClassName} " +
                $"violates constraint: {(int)Constraint}. " +
                $"Description: {Message} " +
                $"Detail: {Detail}" +
                (File != null ? $" ({File}:{Line})" : "");
        }
    }

    public class ViolationList
    {
        public ViolationList() { }
        public List<Violation> Violations { get; } = new List<Violation>();
        public void AddViolation(Violation violation)
        {
            Violations.Add(violation);
        }
    }

    public class ViolationsParams
    {
        public string Message { get; set; } = "Violations found";
        public List<Violation> Violations { get; set; }
    }

    public static class ViolationJsonRpcSender
    {
        public const string Method = "ddd/violations";

        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,

            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,

            Converters = { new JsonStringEnumConverter() }
        };

        public static void Send(ViolationList vlist, Stream output)
        {
            var message = new Dictionary<string, object>
            {
                ["jsonrpc"] = "2.0",
                ["method"] = Method,
            };

            if (vlist == null || vlist.Violations.Count == 0)
            {
                message.Add("params", new ViolationsParams { Violations = null, Message = "No violations found" });
            }
            else
            {
                message.Add("params", new ViolationsParams { Violations = vlist.Violations });
            }

            byte[] body = JsonSerializer.SerializeToUtf8Bytes(message, JsonOptions);
            byte[] header = Encoding.ASCII.GetBytes($"Content-Length: {body.Length}\r\n\r\n");
            output.Write(header, 0, header.Length);
            output.Write(body, 0, body.Length);
            output.Flush();
        }
    }
}