using System.Collections.Generic;
using UnityEngine;

namespace RollingSkyMini
{
    /// <summary>
    /// 赛道动态生成与销毁控制器：
    /// 在玩家前方不断拼接赛道，在玩家身后自动回收或销毁，支持一键切换对象池优化。
    /// </summary>
    public class TrackGenerator : MonoBehaviour
    {
        [Header("核心引用")]
        [SerializeField] private Transform player;
        [SerializeField] private TrackChunk safeStartChunkPrefab;
        [SerializeField] private List<TrackChunk> obstacleChunkPrefabs = new List<TrackChunk>();

        [Header("动态生成与销毁距离")]
        [Tooltip("始终在玩家前方保持生成的赛道距离")]
        [SerializeField] private float spawnDistanceAhead = 72f;
        [Tooltip("赛道落后玩家多远后销毁/回收")]
        [SerializeField] private float destroyDistanceBehind = 18f;
        [Tooltip("开局先生成几段无障碍安全路，让玩家适应节奏")]
        [SerializeField] private int initialSafeChunkCount = 2;

        [Header("性能优化开关")]
        [Tooltip("开启后使用对象池复用路段，避免频繁 Instantiate/Destroy 产生内存垃圾卡顿")]
        [SerializeField] private bool useObjectPool = true;

        private readonly Queue<TrackChunk> _activeChunks = new Queue<TrackChunk>();
        private readonly Dictionary<TrackChunk, Queue<TrackChunk>> _pool = new Dictionary<TrackChunk, Queue<TrackChunk>>();

        private float _nextSpawnZ;
        private int _lastChunkIndex = -1;

        private void Start()
        {
            ResetTrack();
        }

        private void Update()
        {
            if (player == null) return;

            // 1. 前方不够长了，继续拼接生成新路段
            while (player.position.z + spawnDistanceAhead > _nextSpawnZ)
            {
                SpawnRandomObstacleChunk();
            }

            // 2. 后方已经甩开足够远，销毁或回收到对象池
            while (_activeChunks.Count > 0)
            {
                TrackChunk oldest = _activeChunks.Peek();
                float chunkEndZ = oldest.transform.position.z + oldest.chunkLength;
                if (player.position.z - chunkEndZ > destroyDistanceBehind)
                {
                    _activeChunks.Dequeue();
                    ReleaseChunk(oldest);
                }
                else
                {
                    break;
                }
            }
        }

        /// <summary>
        /// 清空当前场上所有路段并重新生成初始赛道。
        /// </summary>
        public void ResetTrack()
        {
            while (_activeChunks.Count > 0)
            {
                ReleaseChunk(_activeChunks.Dequeue());
            }

            _nextSpawnZ = -6f; // 起点略微往球后方延伸，画面更饱满
            _lastChunkIndex = -1;

            for (int i = 0; i < initialSafeChunkCount; i++)
            {
                SpawnChunk(safeStartChunkPrefab);
            }

            while (_nextSpawnZ < spawnDistanceAhead)
            {
                SpawnRandomObstacleChunk();
            }
        }

        private void SpawnRandomObstacleChunk()
        {
            if (obstacleChunkPrefabs == null || obstacleChunkPrefabs.Count == 0)
            {
                if (safeStartChunkPrefab != null)
                {
                    SpawnChunk(safeStartChunkPrefab);
                }
                return;
            }

            int index = Random.Range(0, obstacleChunkPrefabs.Count);
            // 尽量避免连续两次抽到完全一样的关卡片段
            if (obstacleChunkPrefabs.Count > 1 && index == _lastChunkIndex)
            {
                index = (index + Random.Range(1, obstacleChunkPrefabs.Count)) % obstacleChunkPrefabs.Count;
            }

            _lastChunkIndex = index;
            SpawnChunk(obstacleChunkPrefabs[index]);
        }

        private void SpawnChunk(TrackChunk prefab)
        {
            if (prefab == null) return;

            TrackChunk instance = AcquireChunk(prefab);
            instance.transform.position = new Vector3(0f, 0f, _nextSpawnZ);
            instance.transform.rotation = Quaternion.identity;
            instance.gameObject.SetActive(true);
            instance.ResetChunk();

            _activeChunks.Enqueue(instance);
            _nextSpawnZ += instance.chunkLength;
        }

        private TrackChunk AcquireChunk(TrackChunk prefab)
        {
            if (useObjectPool && _pool.TryGetValue(prefab, out Queue<TrackChunk> queue) && queue.Count > 0)
            {
                return queue.Dequeue();
            }

            TrackChunk created = Instantiate(prefab, transform);
            created.sourcePrefab = prefab;
            return created;
        }

        private void ReleaseChunk(TrackChunk instance)
        {
            if (instance == null) return;

            if (useObjectPool && instance.sourcePrefab != null)
            {
                instance.gameObject.SetActive(false);
                if (!_pool.TryGetValue(instance.sourcePrefab, out Queue<TrackChunk> queue))
                {
                    queue = new Queue<TrackChunk>();
                    _pool[instance.sourcePrefab] = queue;
                }
                queue.Enqueue(instance);
            }
            else
            {
                Destroy(instance.gameObject);
            }
        }
    }
}
