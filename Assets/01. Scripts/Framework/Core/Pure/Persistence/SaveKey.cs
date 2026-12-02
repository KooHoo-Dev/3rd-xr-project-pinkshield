using System;

namespace Core.Pure.Persistence
{
    public readonly struct SaveKey : IEquatable<SaveKey>
    {
        public SaveKey(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Save key must not be blank.", nameof(value));
            }

            Value = value;
        }

        public string Value { get; }

        public bool Equals(SaveKey other)
        {
            return string.Equals(Value, other.Value, StringComparison.Ordinal);
        }

        public override bool Equals(object? obj)
        {
            return obj is SaveKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            return Value == null ? 0 : StringComparer.Ordinal.GetHashCode(Value);
        }

        public override string ToString()
        {
            return Value;
        }
    }
}
