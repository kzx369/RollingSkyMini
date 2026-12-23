using UnityEngine;

namespace RollingSkyMini
{
    /// <summary>
    /// 《滚动的天空》经典脆砖：小球踩上后会短暂抖动，随后整块向下掉落消失。
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class FallingTile : MonoBehaviour, IChunkResettable
    {
        [SerializeField] private float delayBeforeFall = 0.22f;
        [SerializeField] private float fallSpeed = 12f;

        private Vector3 _initialLocalPos;
        private Collider _col;
        private bool _recorded;
        private bool _triggered;
        private bool _isFalling;
        private float _timer;

        private void Awake()
        {
            RecordInitial();
        }

        private void RecordInitial()
        {
            if (_recorded) return;
            _initialLocalPos = transform.localPosition;
            _col = GetComponent<Collider>();
            _recorded = true;
        }

        public void TriggerFall()
        {
            if (_triggered) return;
            _triggered = true;
            _timer = delayBeforeFall;
        }

        private void Update()
        {
            if (!_triggered) return;

            if (!_isFalling)
            {
                _timer -= Time.deltaTime;
                // 掉落前轻微抖动提示玩家尽快离开
                float jitterX = Mathf.Sin(Time.time * 65f) * 0.04f;
                transform.localPosition = _initialLocalPos + new Vector3(jitterX, -0.04f, 0f);

                if (_timer <= 0f)
                {
                    _isFalling = true;
                    if (_col != null) _col.enabled = false;
                }
            }
            else
            {
                transform.localPosition += Vector3.down * (fallSpeed * Time.deltaTime);
            }
        }

        public void ResetElement()
        {
            RecordInitial();
            _triggered = false;
            _isFalling = false;
            _timer = 0f;
            transform.localPosition = _initialLocalPos;
            if (_col != null) _col.enabled = true;
        }
    }
}
