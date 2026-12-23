using UnityEngine;

namespace RollingSkyMini
{
    /// <summary>
    /// 可收集钻石：悬浮自转，被球触碰后加分并隐藏，直到所属路段被对象池复用时重置显示。
    /// </summary>
    public class CollectibleGem : MonoBehaviour, IChunkResettable
    {
        [SerializeField] private int gemValue = 1;
        [SerializeField] private float rotateSpeed = 120f;
        [SerializeField] private float bobAmplitude = 0.12f;
        [SerializeField] private float bobSpeed = 3.2f;

        private Vector3 _initialLocalPos;
        private bool _recorded;
        private bool _collected;

        private void Awake()
        {
            RecordInitial();
        }

        private void RecordInitial()
        {
            if (_recorded) return;
            _initialLocalPos = transform.localPosition;
            _recorded = true;
        }

        private void Update()
        {
            if (_collected) return;

            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
            float bobY = Mathf.Sin(Time.time * bobSpeed + _initialLocalPos.z) * bobAmplitude;
            transform.localPosition = _initialLocalPos + new Vector3(0f, bobY, 0f);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected) return;

            if (other.GetComponent<PlayerController>() != null)
            {
                _collected = true;
                gameObject.SetActive(false);
                GameManager.Instance?.AddGem(gemValue);
                SimpleSynthAudio.Instance?.PlayGem();
            }
        }

        public void ResetElement()
        {
            RecordInitial();
            _collected = false;
            transform.localPosition = _initialLocalPos;
            gameObject.SetActive(true);
        }
    }
}
