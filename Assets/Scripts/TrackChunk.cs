using System.Collections.Generic;
using UnityEngine;

namespace RollingSkyMini
{
    /// <summary>
    /// 供路段内部元素（脆砖、宝石、移动障碍）实现的重置接口，保证对象池复用路段时状态干净。
    /// </summary>
    public interface IChunkResettable
    {
        void ResetElement();
    }

    /// <summary>
    /// 挂载在每个赛道段（TrackChunk）预制体根节点上，记录长度并负责复用时重置所有机关。
    /// </summary>
    public class TrackChunk : MonoBehaviour
    {
        [Tooltip("该段赛道沿 Z 轴的长度，用于前后拼接对齐")]
        public float chunkLength = 12f;

        [HideInInspector] public TrackChunk sourcePrefab;

        private readonly List<IChunkResettable> _resettables = new List<IChunkResettable>();
        private bool _cached;

        private void CacheResettables()
        {
            if (_cached) return;
            GetComponentsInChildren(true, _resettables);
            _cached = true;
        }

        public void ResetChunk()
        {
            CacheResettables();
            for (int i = 0; i < _resettables.Count; i++)
            {
                _resettables[i].ResetElement();
            }
        }
    }
}
