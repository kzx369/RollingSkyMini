using UnityEngine;

namespace RollingSkyMini
{
    /// <summary>
    /// 障碍物组件：挂载后撞到即失败；可勾选 isMoving 实现左右巡逻移动挡板。
    /// </summary>
    public class ObstacleHazard : MonoBehaviour, IChunkResettable
    {
        [Header("可选：左右移动机关")]
        [SerializeField] private bool isMoving;
        [SerializeField] private float moveDistance = 1.6f;
        [SerializeField] private float moveSpeed = 2.4f;
        [SerializeField] private float phaseOffset;

        private Vector3 _initialLocalPos;
        private bool _recordedInitial;

        private void Awake()
        {
            RecordInitialPosition();
        }

        private void RecordInitialPosition()
        {
            if (_recordedInitial) return;
            _initialLocalPos = transform.localPosition;
            _recordedInitial = true;
        }

        private void Update()
        {
            if (!isMoving) return;

            float offsetX = Mathf.Sin(Time.time * moveSpeed + phaseOffset) * moveDistance;
            transform.localPosition = _initialLocalPos + new Vector3(offsetX, 0f, 0f);
        }

        public void ResetElement()
        {
            RecordInitialPosition();
            transform.localPosition = _initialLocalPos;
        }
    }
}
