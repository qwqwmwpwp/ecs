// 文件概述：定义实体管理器内部使用的实体元数据。
namespace qwq
{
    /// <summary>
    /// 实体元数据，记录版本、存活状态和组件计数。
    /// </summary>
    internal struct EntityData
    {
        /// <summary>当前实体版本号。</summary>
        public int Version;
        /// <summary>实体是否处于存活状态。</summary>
        public bool IsAlive;
        /// <summary>实体关联的组件数量。</summary>
        public int ComponentCount;
    }
}
