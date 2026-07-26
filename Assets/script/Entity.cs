using System;
using Unity.Collections;
using Unity.Entities;

namespace qwq
{
    public struct Entity : IEquatable<Entity>, IComparable<Entity>
    {
        public readonly int Index;
        public readonly int Version;
        public static readonly Entity Null = new Entity(-1, 0);

        public Entity(int index, int version)
        {
            Index = index;
            Version = version;
        }

        public bool IsNull => Index < 0;

        public static bool operator ==(Entity left, Entity right) =>
            left.Index == right.Index && left.Version == right.Version;

        public override int GetHashCode()
            => Index;

        public static bool operator !=(Entity left, Entity right) =>
            !(left == right);

        public int CompareTo(Entity other)
            => Index - other.Index;

        public override bool Equals(object compare) =>
            compare is Entity compareEntity && Equals(compareEntity);

        public override string ToString() =>
            Equals(Null) ? "Entity.Null" : $"Entity({Index}:{Version})";

        [GenerateTestsForBurstCompatibility]
        public FixedString64Bytes ToFixedString()
        {
            if (Equals(Null))
                return (FixedString64Bytes)"Entity.Null";

            var fs = new FixedString64Bytes();
            fs.Append((FixedString32Bytes)"Entity(");
            fs.Append(Index);
            fs.Append(':');
            fs.Append(Version);
            fs.Append(')');
            return fs;
        }

        public bool Equals(Entity entity) =>
            entity.Index == Index && entity.Version == Version;
    }
}
