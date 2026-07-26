using System.Collections.Generic;
using System;
using UnityEngine;
namespace qwq
{
    // 变换系统组：内部串行执行子系统，对外作为一个 ISystem 注册到 World
    public class TransformSystemGroup : ISystem
    {
        // 帧内共享的层级数据：父实体Index → 子实体Index列表
        internal Dictionary<int, List<int>> ChildrenMap;
        // 根节点实体Index列表
        internal List<int> RootIndices;

        private ParentSystem _parentSystem;
        private LocalToWorldSystem _localToWorldSystem;
        private RenderSystem _renderSystem;

        internal RenderSystem RenderSystem => _renderSystem;

        public bool RunOnMainThread => true;

        public void OnCreate(ref SystemState state)
        {
            _parentSystem = new ParentSystem { Group = this };
            _localToWorldSystem = new LocalToWorldSystem { Group = this };
            _renderSystem = new RenderSystem();

            _parentSystem.OnCreate(ref state);
            _localToWorldSystem.OnCreate(ref state);
            _renderSystem.OnCreate(ref state);
        }

        public void OnDestroy(ref SystemState state)
        {
            _parentSystem.OnDestroy(ref state);
            _localToWorldSystem.OnDestroy(ref state);
            _renderSystem.OnDestroy(ref state);
        }

        public void OnUpdate(ref SystemState state)
        {
            // 串行执行：ParentSystem → LocalToWorldSystem → RenderSystem
            _parentSystem.OnUpdate(ref state);
            _localToWorldSystem.OnUpdate(ref state);
            _renderSystem.OnUpdate(ref state);
        }
    }
}
