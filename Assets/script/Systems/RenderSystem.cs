using System.Collections.Generic;
using UnityEngine;

// 文件概述：根据 ECS 渲染组件提交 Unity Mesh 绘制。
namespace qwq
{
    /// <summary>
    /// 渲染系统：读取 LocalToWorld 和 RenderComponent，通过 Unity Graphics 提交网格绘制。
    /// </summary>
    internal class RenderSystem : ISystem
    {
        // Mesh 资源注册表，按业务 ID 查询。
        private MeshRegistry _meshRegistry = new MeshRegistry();
        // Material 资源注册表，按业务 ID 查询。
        private MaterialRegistry _materialRegistry = new MaterialRegistry();

        /// <summary>
        /// 注册 Mesh 资源供 RenderComponent 引用。
        /// </summary>
        public void RegisterMesh(int id, Mesh mesh) => _meshRegistry.Register(id, mesh);
        /// <summary>
        /// 注册 Material 资源供 RenderComponent 引用。
        /// </summary>
        public void RegisterMaterial(int id, Material material) => _materialRegistry.Register(id, material);

        /// <summary>
        /// 渲染系统无额外初始化。
        /// </summary>
        public void OnCreate(ref SystemState state) { }

        /// <summary>
        /// 渲染系统无额外资源释放。
        /// </summary>
        public void OnDestroy(ref SystemState state) { }

        /// <summary>
        /// 遍历可渲染实体，并使用 LocalToWorld 矩阵绘制 Mesh。
        /// </summary>
        public void OnUpdate(ref SystemState state)
        {
            var world = state.World;
            var renderables = world.GetAll<RenderComponent>();

            foreach (var (entity, render) in renderables)
            {
                if (!render.Visible)
                    continue;

                if (!world.HasComponent<LocalToWorld>(entity))
                    continue;

                var mesh = _meshRegistry.Get(render.MeshId);
                var material = _materialRegistry.Get(render.MaterialId);

                if (mesh == null || material == null)
                    continue;

                var ltw = world.GetComponent<LocalToWorld>(entity);
                var matrix = ltw.Value;

                // Graphics.DrawMesh 使用矩阵直接提交绘制，不依赖 GameObject Transform。
                Graphics.DrawMesh(mesh, matrix, material, 0);
            }
        }

        /// <summary>
        /// Mesh ID 到 Unity Mesh 的简单映射表。
        /// </summary>
        private class MeshRegistry
        {
            private Dictionary<int, Mesh> _map = new Dictionary<int, Mesh>();
            /// <summary>注册或覆盖 Mesh。</summary>
            public void Register(int id, Mesh mesh) => _map[id] = mesh;
            /// <summary>按 ID 获取 Mesh，不存在时返回 null。</summary>
            public Mesh Get(int id) => _map.TryGetValue(id, out var m) ? m : null;
        }

        /// <summary>
        /// Material ID 到 Unity Material 的简单映射表。
        /// </summary>
        private class MaterialRegistry
        {
            private Dictionary<int, Material> _map = new Dictionary<int, Material>();
            /// <summary>注册或覆盖 Material。</summary>
            public void Register(int id, Material mat) => _map[id] = mat;
            /// <summary>按 ID 获取 Material，不存在时返回 null。</summary>
            public Material Get(int id) => _map.TryGetValue(id, out var m) ? m : null;
        }
    }
}
