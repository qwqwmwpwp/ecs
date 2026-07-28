using System;
using Unity.Entities;
using UnityEngine;

// 文件概述：定义 ECS 示例组件和物理、变换、渲染数据结构。
namespace qwq
{
    /// <summary>
    /// 渲染组件，保存 Mesh、Material 注册 ID 和可见性。
    /// </summary>
    public struct RenderComponent
    {
        /// <summary>Mesh 注册表 ID。</summary>
        public int MeshId;
        /// <summary>Material 注册表 ID。</summary>
        public int MaterialId;
        /// <summary>是否参与渲染。</summary>
        public bool Visible;
    }

    /// <summary>
    /// 物理基础参数组件。
    /// </summary>
    public struct PhysicsComponent
    {
        /// <summary>线性和角向阻尼。</summary>
        public float Drag;
    }

    /// <summary>
    /// Unity Physics 碰撞体组件，持有可复用的 Blob 碰撞体资源。
    /// </summary>
    public struct PhysicsColliderComponent
    {
        /// <summary>Unity Physics 碰撞体 Blob 引用。</summary>
        public BlobAssetReference<Unity.Physics.Collider> Value;
    }

    /// <summary>
    /// Unity Physics 速度组件。
    /// </summary>
    public struct PhysicsVelocityComponent
    {
        /// <summary>物理线速度。</summary>
        public Vector3 Linear;
        /// <summary>物理角速度。</summary>
        public Vector3 Angular;
    }

    /// <summary>
    /// Unity Physics 质量组件，描述质量、重力缩放和运动类型。
    /// </summary>
    public struct PhysicsMassComponent
    {
        /// <summary>刚体质量。</summary>
        public float Mass;
        /// <summary>重力影响倍率。</summary>
        public float GravityScale;
        /// <summary>是否按静态/运动学刚体处理。</summary>
        public bool IsKinematic;
    }

    /// <summary>
    /// 本地变换组件，保存相对于父实体的位置、旋转和缩放。
    /// </summary>
    [Serializable]
    public struct LocalTransform
    {
        /// <summary>本地位置。</summary>
        public Vector3 Position;
        /// <summary>本地旋转。</summary>
        public Quaternion Rotation;
        /// <summary>本地缩放。</summary>
        public Vector3 Scale;
    }

    /// <summary>
    /// 世界空间矩阵组件，由变换系统计算，渲染等系统只读使用。
    /// </summary>
    public struct LocalToWorld
    {
        /// <summary>实体的世界变换矩阵。</summary>
        public Matrix4x4 Value;
    }

    /// <summary>
    /// 父实体引用组件，用于表达变换层级关系。
    /// </summary>
    public struct Parent
    {
        /// <summary>父实体。</summary>
        public Entity Value;
    }
}
