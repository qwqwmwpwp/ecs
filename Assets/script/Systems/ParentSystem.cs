using System.Collections.Generic;

// 文件概述：构建变换层级中的父子关系缓存。
namespace qwq
{
    /// <summary>
    /// 父子关系系统：扫描 Parent 和 LocalTransform 组件，构建本帧层级拓扑数据。
    /// </summary>
    internal class ParentSystem : ISystem
    {
        // 所属变换系统组，用于写入共享层级数据。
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
        /// 构建父实体到子实体列表的映射，并找出没有父级的根节点。
        /// </summary>
        public void OnUpdate(ref SystemState state)
        {
            var world = state.World;
            var childrenMap = new Dictionary<int, List<int>>();
            var rootIndices = new List<int>();

            // 遍历 Parent 组件，建立 parentIndex → childIndices 映射。
            var parents = world.GetAll<Parent>();
            foreach (var (entity, parent) in parents)
            {
                int childIdx = entity.Index;
                int parentIdx = parent.Value.Index;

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

            // 遍历所有 LocalTransform 实体，未出现在任何子列表中的实体即根节点。
            var transforms = world.GetAll<LocalTransform>();
            foreach (var (entity, _) in transforms)
            {
                int idx = entity.Index;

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
