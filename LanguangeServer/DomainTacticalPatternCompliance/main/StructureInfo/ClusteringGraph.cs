using System;
using System.Collections.Generic;
using System.Linq;

namespace DomainTacticalPatternCompliance.Main.StructureInfo
{
    public enum EdgeType
    {
        Reference,   // 0.1
        Ownership,   // 2.0
        Embedded,    // 2.0
        Value        // 2.0
    }

    public static class EdgeTypeInfo
    {
        /// Bobot bawaan. SAC tidak memakainya; hanya untuk derajat saat memilih root aggregate.
        public static double Baseline(this EdgeType t) => t switch
        {
            EdgeType.Reference => 0.1,
            _ => 2.0
        };

        /// Edge kuat: dipakai SAC untuk menyatukan node.
        public static bool IsStrong(this EdgeType t) =>
            t is EdgeType.Ownership or EdgeType.Embedded or EdgeType.Value;

        public static string ToText(this EdgeType t) => t.ToString().ToUpperInvariant();
    }

    public sealed class ClusterEdge
    {
        /// Ujung edge, selalu terurut (A &lt; B) karena graf tak berarah.
        public string A { get; }
        public string B { get; }
        public EdgeType Type { get; }
        public double Weight => Type.Baseline();
        /// Untuk OWNERSHIP: entity pembuat (arah creator → created). Null untuk jenis lain.
        public string? Owner { get; set; }
        public string Reason { get; set; }

        public ClusterEdge(string a, string b, EdgeType type, string reason, string? owner = null)
        {
            (A, B) = string.CompareOrdinal(a, b) <= 0 ? (a, b) : (b, a);
            Type = type; Reason = reason; Owner = owner;
        }

        public string Other(string v) => v == A ? B : A;
        public ClusterEdge Clone() => new(A, B, Type, Reason, Owner);
    }

    public class ClusteringGraph
    {
        private readonly Dictionary<(string, string), ClusterEdge> _edges = new();
        public SortedSet<string> Nodes { get; } = new(StringComparer.Ordinal);
        public IEnumerable<ClusterEdge> Edges => _edges.Values;

        private static (string, string) Key(string a, string b) =>
            string.CompareOrdinal(a, b) <= 0 ? (a, b) : (b, a);

        public void AddNode(string n) => Nodes.Add(n);

        public ClusterEdge? GetEdge(string a, string b) =>
            _edges.TryGetValue(Key(a, b), out var e) ? e : null;

        /// Tambah atau timpa edge a–b.
        public ClusterEdge SetEdge(string a, string b, EdgeType type, string reason, string? owner = null)
        {
            Nodes.Add(a); Nodes.Add(b);
            var e = new ClusterEdge(a, b, type, reason, owner);
            _edges[Key(a, b)] = e;
            return e;
        }

        public IEnumerable<ClusterEdge> EdgesOf(string v) => _edges.Values.Where(e => e.A == v || e.B == v);

        public ClusteringGraph Clone()
        {
            var g = new ClusteringGraph();
            foreach (var n in Nodes) g.AddNode(n);
            foreach (var e in _edges.Values) g._edges[(e.A, e.B)] = e.Clone();
            return g;
        }
    }
}