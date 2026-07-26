using System.Collections.Generic;
using UnityEngine;

namespace qwq
{
    // 从根节点 BFS 遍历层级，累乘计算每个实体的 LocalToWorld 矩阵
    internal class LocalToWorldSystem : ISystem
    {
        internal TransformSystemGroup Group;

        public void OnCreate(ref SystemState state) { }

        public void OnDestroy(ref SystemState state) { }

        public void OnUpdate(ref SystemState state)
        {
            var world = state.World;
            var childrenMap = Group.ChildrenMap;
            var rootIndices = Group.RootIndices;

            if (rootIndices == null || rootIndices.Count == 0)
                return;

            // BFS 队列：(entityIndex, parentWorldMatrix)
            var queue = new Queue<(int entityIndex, Matrix4x4 parentWorldMatrix)>();
            var visited = new HashSet<int>();

            // 根节点的父矩阵为单位矩阵
            foreach (int rootIdx in rootIndices)
            {
                queue.Enqueue((rootIdx, Matrix4x4.identity));
            }

            while (queue.Count > 0)
            {
                var (entityIdx, parentMatrix) = queue.Dequeue();

                if (!visited.Add(entityIdx))
                    continue; // 防止循环引用

                // 检查实体是否存活并有必需组件
                if (!world.EntityManager.TryGetAliveInfo(entityIdx, out int version))
                    continue;

                var entity = new Entity(entityIdx, version);

                if (!world.HasComponent<LocalTransform>(entity))
                    continue;

                if (!world.HasComponent<LocalToWorld>(entity))
                    continue;

                // 读取本地变换
                var local = world.GetComponent<LocalTransform>(entity);

                // 计算本地 TRS 矩阵
                var localMatrix = Matrix4x4.TRS(local.Position, local.Rotation, local.Scale);

                // 累乘：worldMatrix = parentMatrix * localMatrix
                var worldMatrix = parentMatrix * localMatrix;

                // 写入 LocalToWorld
                ref var ltw = ref world.GetComponent<LocalToWorld>(entity);
                ltw.Value = worldMatrix;

                // 将子实体加入队列
                if (childrenMap != null && childrenMap.TryGetValue(entityIdx, out var children))
                {
                    foreach (int childIdx in children)
                    {
                        queue.Enqueue((childIdx, worldMatrix));
                    }
                }
            }
        }
    }
}
