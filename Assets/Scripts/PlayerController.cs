using UnityEngine;

namespace RollingSkyMini
{
    /// <summary>
    /// 控制小球自动向前滚动、横向移动（支持平滑拖拽/按键或分道切换）以及跳跃手感调优。
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public class PlayerController : MonoBehaviour
    {
        public enum LateralControlMode
        {
            SmoothDragAndKeys = 0, // 类似《滚动的天空》：鼠标拖拽 + A/D 连续平滑横移
            LaneSwitch = 1         // 类似《地铁跑酷》：按一下 A/D 切换固定跑道
        }

        [Header("前进速度设置")]
        [SerializeField] private float initialForwardSpeed = 10.5f;
        [SerializeField] private float maxForwardSpeed = 18.5f;
        [SerializeField] private float speedIncreasePerSecond = 0.12f;

        [Header("横向操作手感")]
        [SerializeField] private LateralControlMode controlMode = LateralControlMode.SmoothDragAndKeys;
        [SerializeField] private float keyLateralSpeed = 13.5f;
        [SerializeField] private float keyLateralAccelTime = 0.025f;
        [SerializeField] private float dragSensitivity = 11.5f;
        [SerializeField] private float lateralSmoothTime = 0.028f;
        [Tooltip("横向活动极限（略大于赛道半宽 2.5，以便滑出边缘时真的掉落）")]
        [SerializeField] private float maxHorizontalLimit = 3.4f;

        [Header("分道模式参数（切换到 LaneSwitch 时生效）")]
        [SerializeField] private int totalLanes = 5;
        [SerializeField] private float laneWidth = 1.0f;
        [SerializeField] private float laneSwitchSpeed = 16f;

        [Header("跳跃与重力调优")]
        [SerializeField] private float ballRadius = 0.45f;
        [SerializeField] private float jumpVelocity = 9.8f;
        [SerializeField] private float gravity = -28f;
        [SerializeField] private float fallGravityMultiplier = 2.0f;
        [Tooltip("土狼时间：离开地面瞬间仍允许起跳的宽限时间")]
        [SerializeField] private float coyoteTime = 0.12f;
        [Tooltip("跳跃缓冲：落地前提前按空格，落地瞬间立即起跳")]
        [SerializeField] private float jumpBufferTime = 0.12f;
        [SerializeField] private LayerMask groundLayer = 1 << 6;
        [SerializeField] private float fallOutY = -3.5f;

        [Header("视觉表现引用")]
        [SerializeField] private Transform visualMesh;
        [SerializeField] private TrailRenderer trailRenderer;
        [SerializeField] private ParticleSystem crashEffect;

        private Rigidbody _rb;
        private float _currentForwardSpeed;
        private float _targetX;
        private float _keyInputX;
        private float _currentLateralVel;
        private float _lateralVelocityRef;
        private float _verticalVelocity;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private bool _isGrounded;
        private bool _isDragging;
        private float _lastMouseX;
        private int _currentLaneIndex;
        private bool _isAlive = true;
        private Vector3 _spawnPosition;

        public float CurrentForwardSpeed => _currentForwardSpeed;
        public bool IsAlive => _isAlive;
        public bool IsGrounded => _isGrounded;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            // 通过代码精确控制位置与重力，防止物理摩擦导致球碰墙乱弹
            _rb.useGravity = false;
            _rb.isKinematic = true;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;

            _spawnPosition = transform.position;
            _currentLaneIndex = totalLanes / 2;
        }

        private void Start()
        {
            ResetPlayer();
        }

        private void Update()
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying || !_isAlive)
            {
                return;
            }

            HandleLateralInput();
            HandleJumpInput();
            CheckFallOut();
        }

        private void FixedUpdate()
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying || !_isAlive)
            {
                return;
            }

            MoveBall(Time.fixedDeltaTime);
        }

        /// <summary>
        /// 重置玩家状态，用于开局或重开一局。
        /// </summary>
        public void ResetPlayer()
        {
            if (_rb == null) _rb = GetComponent<Rigidbody>();

            // 必须同时重置 Rigidbody.position 并刷新插值缓存，否则 FixedUpdate 里 _rb.position 仍停留在死亡前的 Z 坐标，导致球瞬移回空无一物的远处
            _rb.interpolation = RigidbodyInterpolation.None;
            _rb.position = _spawnPosition;
            transform.position = _spawnPosition;
            Physics.SyncTransforms();
            _rb.interpolation = RigidbodyInterpolation.Interpolate;

            _targetX = _spawnPosition.x;
            _keyInputX = 0f;
            _currentLateralVel = 0f;
            _lateralVelocityRef = 0f;
            _verticalVelocity = 0f;
            _coyoteTimer = coyoteTime;
            _jumpBufferTimer = 0f;
            _isGrounded = true;
            _currentForwardSpeed = initialForwardSpeed;
            _currentLaneIndex = totalLanes / 2;
            _isDragging = false;
            _isAlive = true;

            if (crashEffect != null)
            {
                crashEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            if (visualMesh != null)
            {
                visualMesh.localRotation = Quaternion.identity;
                visualMesh.gameObject.SetActive(true);
            }

            if (trailRenderer != null)
            {
                trailRenderer.Clear();
                trailRenderer.emitting = true;
            }
        }

        /// <summary>
        /// 由黄色弹跳板（JumpPad）触发的高弹跳。
        /// </summary>
        public void TriggerJumpPad(float boostVelocity)
        {
            if (!_isAlive) return;

            _verticalVelocity = boostVelocity;
            _isGrounded = false;
            _coyoteTimer = 0f;
            _jumpBufferTimer = 0f;

            SimpleSynthAudio.Instance?.PlayJumpPad();
        }

        private void HandleLateralInput()
        {
            if (controlMode == LateralControlMode.SmoothDragAndKeys)
            {
                _keyInputX = Input.GetAxisRaw("Horizontal");

                // 鼠标按住左右拖动，还原《滚动的天空》触屏滑球手感，反向拖拽瞬间立刻响应无回弹延迟
                if (Input.GetMouseButtonDown(0))
                {
                    _isDragging = true;
                    _lastMouseX = Input.mousePosition.x;
                    _targetX = _rb.position.x;
                }
                else if (Input.GetMouseButtonUp(0))
                {
                    _isDragging = false;
                    _targetX = _rb.position.x;
                }

                if (_isDragging && Input.GetMouseButton(0))
                {
                    float deltaScreenX = (Input.mousePosition.x - _lastMouseX) / Mathf.Max(1f, Screen.width);
                    float deltaWorldX = deltaScreenX * dragSensitivity;
                    float currentLead = _targetX - _rb.position.x;

                    // 如果拖拽反向，先把目标点拉回当前球位置，避免“先往回走旧滞后量”才反向
                    if (deltaWorldX * currentLead < 0f)
                    {
                        _targetX = _rb.position.x;
                    }

                    _targetX = Mathf.Clamp(_targetX + deltaWorldX, _rb.position.x - 0.9f, _rb.position.x + 0.9f);
                    _targetX = Mathf.Clamp(_targetX, -maxHorizontalLimit, maxHorizontalLimit);
                    _lastMouseX = Input.mousePosition.x;
                }
            }
            else
            {
                if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
                {
                    _currentLaneIndex = Mathf.Max(0, _currentLaneIndex - 1);
                }
                else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
                {
                    _currentLaneIndex = Mathf.Min(totalLanes - 1, _currentLaneIndex + 1);
                }

                float centerOffset = (totalLanes - 1) * 0.5f;
                _targetX = (_currentLaneIndex - centerOffset) * laneWidth;
            }
        }

        private void HandleJumpInput()
        {
            if (GameManager.Instance != null && GameManager.Instance.StartedThisFrame)
            {
                return;
            }

            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
            {
                _jumpBufferTimer = jumpBufferTime;
            }
            else
            {
                _jumpBufferTimer -= Time.deltaTime;
            }
        }

        private void MoveBall(float dt)
        {
            // 随时间缓慢提升前进速度
            _currentForwardSpeed = Mathf.Min(maxForwardSpeed, _currentForwardSpeed + speedIncreasePerSecond * dt);

            Vector3 pos = _rb.position;

            // 横向移动：键盘采用零过冲速度阻尼（松手/反拉零延迟），鼠标采用紧致平滑跟踪
            float nextX;
            if (controlMode == LateralControlMode.SmoothDragAndKeys)
            {
                if (_isDragging)
                {
                    nextX = Mathf.SmoothDamp(pos.x, _targetX, ref _lateralVelocityRef, lateralSmoothTime, Mathf.Infinity, dt);
                    _currentLateralVel = (nextX - pos.x) / dt;
                }
                else
                {
                    float desiredVelX = _keyInputX * keyLateralSpeed;
                    _currentLateralVel = Mathf.SmoothDamp(_currentLateralVel, desiredVelX, ref _lateralVelocityRef, keyLateralAccelTime, Mathf.Infinity, dt);
                    nextX = Mathf.Clamp(pos.x + _currentLateralVel * dt, -maxHorizontalLimit, maxHorizontalLimit);
                    _targetX = nextX;
                }
            }
            else
            {
                nextX = Mathf.Lerp(pos.x, _targetX, laneSwitchSpeed * dt);
            }

            float nextZ = pos.z + _currentForwardSpeed * dt;

            // 处理跳跃缓冲 + 土狼时间
            if (_jumpBufferTimer > 0f && _coyoteTimer > 0f)
            {
                _verticalVelocity = jumpVelocity;
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
                _isGrounded = false;
                SimpleSynthAudio.Instance?.PlayJump();
            }

            // 应用重力（下落阶段重力加倍，让落地更干脆）
            float g = _verticalVelocity < 0f ? gravity * fallGravityMultiplier : gravity;
            _verticalVelocity += g * dt;
            float nextY = pos.y + _verticalVelocity * dt;

            // 使用 SphereCast 向下检测地面支撑（避免高速穿透地板，同时保证边缘悬空能够正常掉落）
            bool landedThisFrame = false;
            if (_verticalVelocity <= 0f)
            {
                Vector3 castOrigin = new Vector3(nextX, pos.y + 0.1f, nextZ);
                float castRadius = ballRadius * 0.55f;
                float castDistance = 0.1f + ballRadius + Mathf.Max(0.12f, -_verticalVelocity * dt);

                if (Physics.SphereCast(castOrigin, castRadius, Vector3.down, out RaycastHit hit, castDistance, groundLayer, QueryTriggerInteraction.Ignore))
                {
                    // 只认表面法线朝上的顶面，不把坑洞侧面当成地面
                    if (hit.normal.y > 0.7f && (pos.y - ballRadius) >= hit.point.y - 0.18f)
                    {
                        float surfaceY = hit.point.y + ballRadius;
                        if (nextY <= surfaceY)
                        {
                            nextY = surfaceY;
                            _verticalVelocity = 0f;
                            landedThisFrame = true;

                            // 若踩到会下落的脆砖，通知它开始倒计时坍塌
                            FallingTile fragile = hit.collider.GetComponent<FallingTile>();
                            if (fragile != null)
                            {
                                fragile.TriggerFall();
                            }
                        }
                    }
                }
            }

            _isGrounded = landedThisFrame;
            if (_isGrounded)
            {
                _coyoteTimer = coyoteTime;
            }
            else
            {
                _coyoteTimer -= dt;
            }

            _rb.MovePosition(new Vector3(nextX, nextY, nextZ));
            UpdateVisualRoll(nextX - pos.x, dt);
        }

        private void UpdateVisualRoll(float deltaX, float dt)
        {
            if (visualMesh == null) return;

            // 根据前进距离换算球体滚动角度（弧长 / 半径 * 角度转换）
            float rollDegrees = (_currentForwardSpeed * dt / ballRadius) * Mathf.Rad2Deg;
            visualMesh.Rotate(Vector3.right, rollDegrees, Space.World);

            // 左右移动时加入轻微的横向滚动视觉感
            float lateralDegrees = (-deltaX / ballRadius) * Mathf.Rad2Deg;
            visualMesh.Rotate(Vector3.forward, lateralDegrees, Space.World);
        }

        private void CheckFallOut()
        {
            if (transform.position.y < fallOutY)
            {
                Die("跌落虚空！");
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_isAlive) return;

            if (other.CompareTag("Obstacle") || other.GetComponent<ObstacleHazard>() != null)
            {
                Die("撞到障碍物！");
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!_isAlive) return;

            if (collision.collider.CompareTag("Obstacle") || collision.collider.GetComponent<ObstacleHazard>() != null)
            {
                Die("撞到障碍物！");
            }
        }

        private void Die(string reason)
        {
            if (!_isAlive) return;
            _isAlive = false;

            if (trailRenderer != null)
            {
                trailRenderer.emitting = false;
            }

            if (visualMesh != null)
            {
                visualMesh.gameObject.SetActive(false);
            }

            if (crashEffect != null)
            {
                crashEffect.transform.position = transform.position;
                crashEffect.Play();
            }

            SimpleSynthAudio.Instance?.PlayCrash();
            CameraFollow.Instance?.Shake(0.28f, 0.25f);
            GameManager.Instance?.GameOver(reason);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position + Vector3.down * (ballRadius * 0.45f), ballRadius * 0.55f);
        }
    }
}
