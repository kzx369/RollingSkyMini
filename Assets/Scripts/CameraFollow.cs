using UnityEngine;

namespace RollingSkyMini
{
    /// <summary>
    /// 第三人称平滑跟拍摄像机：紧密跟随 Z 轴推进，柔和跟随 X/Y 轴避免晕眩，并支持撞击微震屏。
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        public static CameraFollow Instance { get; private set; }

        [Header("跟随目标与偏移")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 5.4f, -7.2f);
        [SerializeField] private Vector3 lookAtOffset = new Vector3(0f, 0.4f, 5.5f);

        [Header("平滑参数")]
        [SerializeField, Range(0f, 1f)] private float horizontalFollowRatio = 0.42f;
        [SerializeField] private float horizontalSmoothSpeed = 8f;
        [SerializeField] private float verticalSmoothSpeed = 5f;

        private float _shakeTimer;
        private float _shakeIntensity;
        private float _currentFollowX;
        private float _currentFollowY;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            SnapToTarget();
        }

        private void LateUpdate()
        {
            if (target == null) return;

            float desiredX = target.position.x * horizontalFollowRatio;
            _currentFollowX = Mathf.Lerp(_currentFollowX, desiredX, horizontalSmoothSpeed * Time.deltaTime);

            // 玩家掉落虚空时，摄像机高度锁定在最低阈值附近，呈现球体下坠的戏剧感
            float clampedTargetY = Mathf.Max(0.2f, target.position.y);
            _currentFollowY = Mathf.Lerp(_currentFollowY, clampedTargetY, verticalSmoothSpeed * Time.deltaTime);

            Vector3 basePos = new Vector3(
                _currentFollowX + offset.x,
                _currentFollowY + offset.y,
                target.position.z + offset.z
            );

            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                basePos += Random.insideUnitSphere * _shakeIntensity;
            }

            transform.position = basePos;

            Vector3 lookTarget = new Vector3(
                _currentFollowX * 0.6f + lookAtOffset.x,
                _currentFollowY * 0.5f + lookAtOffset.y,
                target.position.z + lookAtOffset.z
            );
            transform.LookAt(lookTarget);
        }

        /// <summary>
        /// 重开时瞬间复位摄像机位置，避免出现平滑飞回的拖影。
        /// </summary>
        public void SnapToTarget()
        {
            if (target == null) return;

            _shakeTimer = 0f;
            _currentFollowX = target.position.x * horizontalFollowRatio;
            _currentFollowY = Mathf.Max(0.2f, target.position.y);

            transform.position = new Vector3(
                _currentFollowX + offset.x,
                _currentFollowY + offset.y,
                target.position.z + offset.z
            );

            Vector3 lookTarget = new Vector3(
                _currentFollowX * 0.6f + lookAtOffset.x,
                _currentFollowY * 0.5f + lookAtOffset.y,
                target.position.z + lookAtOffset.z
            );
            transform.LookAt(lookTarget);
        }

        public void Shake(float intensity, float duration)
        {
            _shakeIntensity = intensity;
            _shakeTimer = duration;
        }
    }
}
