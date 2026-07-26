using System;
using UnityEngine;

namespace qwq
{
    public struct TransformComponent
    {
        public Vector3 Position;
        public Quaternion Rotation;
        public Vector3 Scale;
    }

    public struct VelocityComponent
    {
        public Vector3 Linear;
        public Vector3 Angular;
    }

    public struct HealthComponent
    {
        public float Current;
        public float Max;
        public bool IsDead;
    }

    public struct NameComponent
    {
        public string Value;
    }

    public struct TagComponent
    {
        public int Value;
    }

    public struct RenderComponent
    {
        public int MeshId;
        public int MaterialId;
        public bool Visible;
    }

    public struct PhysicsComponent
    {
        public float Mass;
        public float Drag;
        public bool IsKinematic;
    }

    public struct TimerComponent
    {
        public float Duration;
        public float Elapsed;
        public bool IsRunning;
    }

    // 本地变换（用户写入，相对于父节点的位置/旋转/缩放）
    public struct LocalTransform
    {
        public Vector3 Position;
        public Quaternion Rotation;
        public Vector3 Scale;
    }

    // 世界空间矩阵（系统计算输出，渲染等系统只读）
    public struct LocalToWorld
    {
        public Matrix4x4 Value;
    }

    // 父实体引用（层级关系）
    public struct Parent
    {
        public Entity Value;
    }
}
