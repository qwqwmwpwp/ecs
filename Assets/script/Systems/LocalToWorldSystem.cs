using System.Collections.Generic;
using UnityEngine;

// 文件概述：根据 LocalTransform 和父子层级计算世界矩阵。
namespace qwq
{
    /// <summary>
    /// LocalToWorld 计算系统：从根节点广度遍历层级，累乘生成世界矩阵。
    /// </summary>
    internal class LocalToWorldSystem : ISystem
    {
        // 所属变换系统组，提供本帧父子映射和根节点列表。
        internal TransformSystemGroup Group;

        /// <summary>
        /// 系统无额外初始化。
        /// </summary>
        public void OnCreate(ref SystemState state) { }

        /// <summary>
        /// 系统无额外资源释放。
        /// </summary>
        public void OnDestroy(ref SystemState state) { }

        /// <summary>
        /// 从根节点开始遍历层级，将本地 TRS 矩阵与父矩阵相乘写入 LocalToWorld。
        /// </summary>
        public void OnUpdate(ref SystemState state)
        {
            var world = state.World;
            var childrenMap = Group.ChildrenMap;
            var rootIndices = Group.RootIndices;

            if (rootIndices == null || rootIndices.Count == 0)
                return;

            // BFS 队列携带实体索引和父级世界矩阵，保证子节点基于父节点结果计算。
            var queue = new Queue<(int entityIndex, Matrix4x4 parentWorldMatrix)>();
            var visited = new HashSet<int>();

            // 根节点没有父级，父矩阵使用单位矩阵。
            foreach (int rootIdx in rootIndices)
            {
                queue.Enqueue((rootIdx, Matrix4x4.identity));
            }

            while (queue.Count > 0)
            {
                var (entityIdx, parentMatrix) = queue.Dequeue();

                if (!visited.Add(entityIdx))
                    continue; // 防止错误层级数据造成循环引用。

                // 通过 EntityManager 校验实体仍存活，并取回当前版本构造实体引用。
                if (!world.EntityManager.TryGetAliveInfo(entityIdx, out int version))
                    continue;

                var entity = new Entity(entityIdx, version);

                if (!world.HasComponent<LocalTransform>(entity))
                    continue;

                if (!world.HasComponent<LocalToWorld>(entity))
                    continue;

                var local = world.GetComponent<LocalTransform>(entity);
                var localMatrix = Matrix4x4.TRS(local.Position, local.Rotation, local.Scale);
                var worldMatrix = parentMatrix * localMatrix;

                ref var ltw = ref world.GetComponent<LocalToWorld>(entity);
                ltw.Value = worldMatrix;

                // 将子实体连同当前世界矩阵入队，继续向下传播层级变换。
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
