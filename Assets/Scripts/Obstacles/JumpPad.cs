using UnityEngine;

namespace RollingSkyMini
{
    /// <summary>
    /// 黄色弹跳板：玩家踩上后自动向上弹起，并在原地做一个短暂缩放回弹动画。
    /// </summary>
    public class JumpPad : MonoBehaviour, IChunkResettable
    {
        [SerializeField] private float boostVelocity = 12.2f;

        private Vector3 _initialScale;
        private float _bounceTimer;
        private float _cooldownTimer;
        private bool _recordedScale;

        private void Awake()
        {
            RecordScale();
        }

        private void RecordScale()
        {
            if (_recordedScale) return;
            _initialScale = transform.localScale;
            _recordedScale = true;
        }

        private void Update()
        {
            if (_cooldownTimer > 0f)
            {
                _cooldownTimer -= Time.deltaTime;
            }

            if (_bounceTimer > 0f)
            {
                _bounceTimer -= Time.deltaTime;
                float t = Mathf.Clamp01(_bounceTimer / 0.18f);
                transform.localScale = Vector3.Lerp(_initialScale, new Vector3(_initialScale.x * 1.15f, _initialScale.y * 1.6f, _initialScale.z * 1.15f), t);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_cooldownTimer > 0f) return;

            PlayerController player = other.GetComponent<PlayerController>();
            if (player != null)
            {
                player.TriggerJumpPad(boostVelocity);
                _bounceTimer = 0.18f;
                _cooldownTimer = 0.15f;
            }
        }

        public void ResetElement()
        {
            RecordScale();
            _bounceTimer = 0f;
            _cooldownTimer = 0f;
            transform.localScale = _initialScale;
        }
    }
}
