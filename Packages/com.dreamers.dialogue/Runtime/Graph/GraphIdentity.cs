using System;

namespace Dreamers.Dialogue.Graph
{
    [Serializable]
    public readonly struct GraphId : IEquatable<GraphId>
    {
        public string Value { get; }

        private GraphId(string value)
        {
            Value = value;
        }

        public bool IsValid => !string.IsNullOrWhiteSpace(Value);

        public static GraphId From(string value)
        {
            return new GraphId(value);
        }

        public bool Equals(GraphId other)
        {
            return string.Equals(Value, other.Value, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return obj is GraphId other && Equals(other);
        }

        public override int GetHashCode()
        {
            return Value == null ? 0 : StringComparer.Ordinal.GetHashCode(Value);
        }

        public override string ToString()
        {
            return Value ?? string.Empty;
        }

        public static bool operator ==(GraphId left, GraphId right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(GraphId left, GraphId right)
        {
            return !left.Equals(right);
        }
    }

    [Serializable]
    public readonly struct NodeId : IEquatable<NodeId>
    {
        public string Value { get; }

        private NodeId(string value)
        {
            Value = value;
        }

        public bool IsValid => !string.IsNullOrWhiteSpace(Value);

        public static NodeId From(string value)
        {
            return new NodeId(value);
        }

        public bool Equals(NodeId other)
        {
            return string.Equals(Value, other.Value, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return obj is NodeId other && Equals(other);
        }

        public override int GetHashCode()
        {
            return Value == null ? 0 : StringComparer.Ordinal.GetHashCode(Value);
        }

        public override string ToString()
        {
            return Value ?? string.Empty;
        }

        public static bool operator ==(NodeId left, NodeId right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(NodeId left, NodeId right)
        {
            return !left.Equals(right);
        }
    }

    [Serializable]
    public readonly struct NodeTypeId : IEquatable<NodeTypeId>
    {
        public string Value { get; }

        private NodeTypeId(string value)
        {
            Value = value;
        }

        public bool IsValid => !string.IsNullOrWhiteSpace(Value);

        public static NodeTypeId From(string value)
        {
            return new NodeTypeId(value);
        }

        public bool Equals(NodeTypeId other)
        {
            return string.Equals(Value, other.Value, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return obj is NodeTypeId other && Equals(other);
        }

        public override int GetHashCode()
        {
            return Value == null ? 0 : StringComparer.Ordinal.GetHashCode(Value);
        }

        public override string ToString()
        {
            return Value ?? string.Empty;
        }

        public static bool operator ==(NodeTypeId left, NodeTypeId right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(NodeTypeId left, NodeTypeId right)
        {
            return !left.Equals(right);
        }
    }
}