using System.Collections.Generic;
using System;
using UnityEngine;

// 文件概述：组织变换层级、矩阵计算和渲染子系统的执行顺序。
namespace qwq
{
    /// <summary>
    /// 变换系统组：按固定顺序串行执行父子关系、矩阵计算和渲染系统。
    /// </summary>
    public class TransformSystemGroup : ISystem
    {
        // 帧内共享的层级数据：父实体 Index 到子实体 Index 列表。
        internal Dictionary<int, List<int>> ChildrenMap;
        // 本帧所有根节点实体 Index。
        internal List<int> RootIndices;

        // 构建实体层级关系的子系统。
        private ParentSystem _parentSystem;
        // 根据层级关系计算 LocalToWorld 的子系统。
        private LocalToWorldSystem _localToWorldSystem;
        // 根据矩阵提交 Unity 渲染的子系统。
        private RenderSystem _renderSystem;

        internal RenderSystem RenderSystem => _renderSystem;

        /// <summary>
        /// 该系统组访问 Unity 渲染 API，必须运行在主线程。
        /// </summary>
        public bool RunOnMainThread => true;

        /// <summary>
        /// 创建子系统并依次初始化。
        /// </summary>
        public void OnCreate(ref SystemState state)
        {
            _parentSystem = new ParentSystem { Group = this };
            _localToWorldSystem = new LocalToWorldSystem { Group = this };
            _renderSystem = new RenderSystem();

            _parentSystem.OnCreate(ref state);
            _localToWorldSystem.OnCreate(ref state);
            _renderSystem.OnCreate(ref state);
        }

        /// <summary>
        /// 按创建顺序销毁子系统。
        /// </summary>
        public void OnDestroy(ref SystemState state)
        {
            _parentSystem.OnDestroy(ref state);
            _localToWorldSystem.OnDestroy(ref state);
            _renderSystem.OnDestroy(ref state);
        }

        /// <summary>
        /// 每帧串行执行子系统，确保渲染读取到最新的世界矩阵。
        /// </summary>
        public void OnUpdate(ref SystemState state)
        {
            // 执行顺序固定为：ParentSystem → LocalToWorldSystem → RenderSystem。
            _parentSystem.OnUpdate(ref state);
            _localToWorldSystem.OnUpdate(ref state);
            _renderSystem.OnUpdate(ref state);
        }
    }
}
