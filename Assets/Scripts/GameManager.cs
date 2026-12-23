using UnityEngine;
using UnityEngine.UI;

namespace RollingSkyMini
{
    /// <summary>
    /// 全局游戏流程管理器：控制开始/进行中/结算状态、积分与最高纪录、天空雾效渐变以及 UI 面板。
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public enum GameState
        {
            Ready,
            Playing,
            GameOver
        }

        private const string BestDistancePrefKey = "RollingSkyMini_BestDistance";

        [Header("核心对象引用")]
        [SerializeField] private PlayerController player;
        [SerializeField] private TrackGenerator trackGenerator;
        [SerializeField] private CameraFollow cameraFollow;
        [SerializeField] private Camera mainCamera;

        [Header("天空渐变配色（每跑一段距离平滑切换氛围）")]
        [SerializeField] private Color[] skyThemes = new Color[]
        {
            new Color(0.09f, 0.16f, 0.34f), // 深邃星空蓝
            new Color(0.11f, 0.25f, 0.38f), // 极光青蓝
            new Color(0.24f, 0.13f, 0.33f), // 暮色紫霓虹
            new Color(0.08f, 0.24f, 0.24f)  // 翡翠海风
        };
        [SerializeField] private float metersPerTheme = 120f;
        [SerializeField] private float themeLerpSpeed = 1.5f;

        [Header("UI 引用")]
        [SerializeField] private Text distanceText;
        [SerializeField] private Text gemText;
        [SerializeField] private Text speedText;
        [SerializeField] private Text bestText;
        [SerializeField] private GameObject startPanel;
        [SerializeField] private Button startButton;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private Text gameOverSummaryText;
        [SerializeField] private Button restartButton;

        private GameState _state = GameState.Ready;
        private float _distance;
        private float _bestDistance;
        private int _gems;
        private Color _currentSkyColor;
        private int _startFrame = -1;

        public bool IsPlaying => _state == GameState.Playing;
        public bool StartedThisFrame => _startFrame == Time.frameCount;

        private void Awake()
        {
            Instance = this;
            _bestDistance = PlayerPrefs.GetFloat(BestDistancePrefKey, 0f);

            if (startButton != null)
            {
                startButton.onClick.RemoveAllListeners();
                startButton.onClick.AddListener(StartGame);
            }

            if (restartButton != null)
            {
                restartButton.onClick.RemoveAllListeners();
                restartButton.onClick.AddListener(RestartGame);
            }
        }

        private void Start()
        {
            _state = GameState.Ready;
            _currentSkyColor = skyThemes != null && skyThemes.Length > 0 ? skyThemes[0] : new Color(0.09f, 0.16f, 0.34f);
            ApplySkyColor(_currentSkyColor);

            UpdatePanels();
            UpdateHud();
        }

        private void Update()
        {
            if (_state == GameState.Ready)
            {
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
                {
                    StartGame();
                }
            }
            else if (_state == GameState.Playing)
            {
                if (player != null)
                {
                    _distance = Mathf.Max(0f, player.transform.position.z);
                }

                if (Input.GetKeyDown(KeyCode.R))
                {
                    RestartGame();
                    return;
                }

                UpdateDynamicSkyTheme();
                UpdateHud();
            }
            else if (_state == GameState.GameOver)
            {
                if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
                {
                    RestartGame();
                }
            }
        }

        public void StartGame()
        {
            _state = GameState.Playing;
            _startFrame = Time.frameCount;
            _distance = 0f;
            _gems = 0;

            SimpleSynthAudio.Instance?.ResetBeat();
            UpdatePanels();
            UpdateHud();
        }

        public void RestartGame()
        {
            player?.ResetPlayer();
            trackGenerator?.ResetTrack();
            cameraFollow?.SnapToTarget();

            if (skyThemes != null && skyThemes.Length > 0)
            {
                _currentSkyColor = skyThemes[0];
                ApplySkyColor(_currentSkyColor);
            }

            StartGame();
        }

        public void AddGem(int amount)
        {
            if (_state != GameState.Playing) return;
            _gems += amount;
            UpdateHud();
        }

        public void GameOver(string reason)
        {
            if (_state != GameState.Playing) return;
            _state = GameState.GameOver;

            bool isNewRecord = _distance > _bestDistance;
            if (isNewRecord)
            {
                _bestDistance = _distance;
                PlayerPrefs.SetFloat(BestDistancePrefKey, _bestDistance);
                PlayerPrefs.Save();
            }

            UpdatePanels();
            UpdateHud();

            if (gameOverSummaryText != null)
            {
                string recordTag = isNewRecord ? "\n★ 新纪录！" : "";
                gameOverSummaryText.text = $"{reason}\n前进距离：{_distance:F0} m    收集钻石：{_gems}{recordTag}";
            }
        }

        private void UpdateDynamicSkyTheme()
        {
            if (skyThemes == null || skyThemes.Length == 0) return;

            int themeIndex = Mathf.FloorToInt(_distance / Mathf.Max(20f, metersPerTheme)) % skyThemes.Length;
            Color targetColor = skyThemes[themeIndex];
            _currentSkyColor = Color.Lerp(_currentSkyColor, targetColor, themeLerpSpeed * Time.deltaTime);
            ApplySkyColor(_currentSkyColor);
        }

        private void ApplySkyColor(Color color)
        {
            if (mainCamera != null)
            {
                mainCamera.backgroundColor = color;
            }
            RenderSettings.fogColor = color;
        }

        private void UpdatePanels()
        {
            if (startPanel != null) startPanel.SetActive(_state == GameState.Ready);
            if (gameOverPanel != null) gameOverPanel.SetActive(_state == GameState.GameOver);
        }

        private void UpdateHud()
        {
            if (distanceText != null)
            {
                distanceText.text = $"距离 {_distance:F0} m";
            }

            if (gemText != null)
            {
                gemText.text = $"钻石 {_gems}";
            }

            if (speedText != null && player != null)
            {
                speedText.text = $"速度 {player.CurrentForwardSpeed:F1}";
            }

            if (bestText != null)
            {
                bestText.text = $"最高 {_bestDistance:F0} m";
            }
        }
    }
}
