using System;
using Unity.Collections;
using Unity.Entities;

// 文件概述：定义 ECS 实体标识及其比较、格式化能力。
namespace qwq
{
    /// <summary>
    /// ECS 实体标识，由索引和版本组成，用于检测复用后的过期引用。
    /// </summary>
    public struct Entity : IEquatable<Entity>, IComparable<Entity>
    {
        /// <summary>实体在 EntityManager 中的索引。</summary>
        public readonly int Index;
        /// <summary>实体版本号，用于区分复用后的同一索引。</summary>
        public readonly int Version;
        /// <summary>空实体常量。</summary>
        public static readonly Entity Null = new Entity(-1, 0);

        /// <summary>
        /// 构造实体标识。
        /// </summary>
        public Entity(int index, int version)
        {
            Index = index;
            Version = version;
        }

        /// <summary>
        /// 是否为空实体。
        /// </summary>
        public bool IsNull => Index < 0;

        /// <summary>
        /// 比较两个实体标识是否完全相同。
        /// </summary>
        public static bool operator ==(Entity left, Entity right) =>
            left.Index == right.Index && left.Version == right.Version;

        /// <summary>
        /// 返回实体哈希值。
        /// </summary>
        public override int GetHashCode()
            => Index;

        /// <summary>
        /// 比较两个实体标识是否不同。
        /// </summary>
        public static bool operator !=(Entity left, Entity right) =>
            !(left == right);

        /// <summary>
        /// 按实体索引排序。
        /// </summary>
        public int CompareTo(Entity other)
            => Index - other.Index;

        /// <summary>
        /// 判断对象是否为同一实体标识。
        /// </summary>
        public override bool Equals(object compare) =>
            compare is Entity compareEntity && Equals(compareEntity);

        /// <summary>
        /// 返回便于调试的实体字符串。
        /// </summary>
        public override string ToString() =>
            Equals(Null) ? "Entity.Null" : $"Entity({Index}:{Version})";

        /// <summary>
        /// 返回 Burst 兼容的固定字符串表示。
        /// </summary>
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

        /// <summary>
        /// 判断两个实体标识是否完全相同。
        /// </summary>
        public bool Equals(Entity entity) =>
            entity.Index == Index && entity.Version == Version;
    }
}
