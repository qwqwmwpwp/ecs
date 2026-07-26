using System.Collections.Generic;
using UnityEngine;

namespace qwq
{
    // 读取 LocalToWorld + RenderComponent，提交 Unity 渲染
    // 运行在 TransformSystemGroup 末尾，确保读到本帧最新矩阵
    internal class RenderSystem : ISystem
    {
        private MeshRegistry _meshRegistry = new MeshRegistry();
        private MaterialRegistry _materialRegistry = new MaterialRegistry();

        // 通过 ID 注册 Mesh / Material
        public void RegisterMesh(int id, Mesh mesh) => _meshRegistry.Register(id, mesh);
        public void RegisterMaterial(int id, Material material) => _materialRegistry.Register(id, material);

        public void OnCreate(ref SystemState state) { }

        public void OnDestroy(ref SystemState state) { }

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

                // Graphics.DrawMesh 按矩阵渲染
                Graphics.DrawMesh(mesh, matrix, material, 0);
            }
        }

        // 简单的 ID→资源 映射
        private class MeshRegistry
        {
            private Dictionary<int, Mesh> _map = new Dictionary<int, Mesh>();
            public void Register(int id, Mesh mesh) => _map[id] = mesh;
            public Mesh Get(int id) => _map.TryGetValue(id, out var m) ? m : null;
        }

        private class MaterialRegistry
        {
            private Dictionary<int, Material> _map = new Dictionary<int, Material>();
            public void Register(int id, Material mat) => _map[id] = mat;
            public Material Get(int id) => _map.TryGetValue(id, out var m) ? m : null;
        }
    }
}
