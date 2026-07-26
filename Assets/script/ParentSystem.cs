using System.Collections.Generic;

namespace qwq
{
    // 构建父子层级映射，为 LocalToWorldSystem 提供拓扑数据
    internal class ParentSystem : ISystem
    {
        internal TransformSystemGroup Group;

        public void OnCreate(ref SystemState state) { }

        public void OnDestroy(ref SystemState state) { }

        public void OnUpdate(ref SystemState state)
        {
            var world = state.World;
            var childrenMap = new Dictionary<int, List<int>>();
            var rootIndices = new List<int>();

            // 1. 遍历所有拥有 Parent 组件的实体，建立 parentIndex → childIndices 映射
            var parents = world.GetAll<Parent>();
            foreach (var (entity, parent) in parents)
            {
                int childIdx = entity.Index;
                int parentIdx = parent.Value.Index;

                // 只有父实体有效（Index >= 0）才建立父子关系
                if (parentIdx >= 0)
                {
                    if (!childrenMap.TryGetValue(parentIdx, out var list))
                    {
                        list = new List<int>();
                        childrenMap[parentIdx] = list;
                    }
                    list.Add(childIdx);
                }
            }

            // 2. 找出根节点：有 LocalTransform 但父实体不在 childrenMap 的 key 中
            var transforms = world.GetAll<LocalTransform>();
            foreach (var (entity, _) in transforms)
            {
                int idx = entity.Index;

                // 检查此实体是否被标记为某实体的子节点
                bool isChild = false;
                foreach (var children in childrenMap.Values)
                {
                    if (children.Contains(idx))
                    {
                        isChild = true;
                        break;
                    }
                }

                if (!isChild)
                {
                    rootIndices.Add(idx);
                }
            }

            Group.ChildrenMap = childrenMap;
            Group.RootIndices = rootIndices;
        }
    }
}
