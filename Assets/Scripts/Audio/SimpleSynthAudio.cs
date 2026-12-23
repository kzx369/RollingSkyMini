using System;
using UnityEngine;

namespace RollingSkyMini
{
    /// <summary>
    /// 轻量级程序化音效管理器：通过 AudioClip.Create 在内存中合成基础音效与极简节拍，
    /// 无需导入外部音频文件即可立即获得反馈手感。
    /// </summary>
    public class SimpleSynthAudio : MonoBehaviour
    {
        public static SimpleSynthAudio Instance { get; private set; }

        [Header("音频开关")]
        [SerializeField] private bool soundEnabled = true;
        [SerializeField] private bool beatEnabled = true;
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.45f;
        [SerializeField, Range(0f, 1f)] private float beatVolume = 0.14f;
        [SerializeField] private float beatBpm = 128f;

        private AudioSource _sfxSource;
        private AudioSource _beatSource;

        private AudioClip _jumpClip;
        private AudioClip _jumpPadClip;
        private AudioClip _gemClip;
        private AudioClip _crashClip;
        private AudioClip _beatKickClip;
        private AudioClip _beatHatClip;

        private float _beatTimer;
        private int _beatStep;

        private void Awake()
        {
            Instance = this;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _beatSource = gameObject.AddComponent<AudioSource>();
            _beatSource.playOnAwake = false;
            _beatSource.spatialBlend = 0f;

            GenerateClips();
        }

        private void Update()
        {
            if (!soundEnabled || !beatEnabled) return;
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;

            // 按 8 分音符推进简单电子节拍，增强跑酷节奏感
            float stepInterval = 60f / Mathf.Max(60f, beatBpm) * 0.5f;
            _beatTimer += Time.deltaTime;
            if (_beatTimer >= stepInterval)
            {
                _beatTimer -= stepInterval;
                if (_beatStep % 2 == 0)
                {
                    _beatSource.PlayOneShot(_beatKickClip, beatVolume);
                }
                else
                {
                    _beatSource.PlayOneShot(_beatHatClip, beatVolume * 0.65f);
                }
                _beatStep = (_beatStep + 1) % 8;
            }
        }

        public void ResetBeat()
        {
            _beatTimer = 0f;
            _beatStep = 0;
        }

        public void PlayJump()
        {
            if (soundEnabled && _jumpClip != null) _sfxSource.PlayOneShot(_jumpClip, sfxVolume * 0.7f);
        }

        public void PlayJumpPad()
        {
            if (soundEnabled && _jumpPadClip != null) _sfxSource.PlayOneShot(_jumpPadClip, sfxVolume);
        }

        public void PlayGem()
        {
            if (soundEnabled && _gemClip != null) _sfxSource.PlayOneShot(_gemClip, sfxVolume * 0.85f);
        }

        public void PlayCrash()
        {
            if (soundEnabled && _crashClip != null) _sfxSource.PlayOneShot(_crashClip, sfxVolume);
        }

        private void GenerateClips()
        {
            _jumpClip = CreateSweepClip("SFX_Jump", 0.14f, 320f, 640f, 0.5f);
            _jumpPadClip = CreateSweepClip("SFX_JumpPad", 0.24f, 420f, 1080f, 0.7f);
            _gemClip = CreateChimeClip("SFX_Gem", 0.20f, 880f, 1320f);
            _crashClip = CreateCrashClip("SFX_Crash", 0.28f);
            _beatKickClip = CreateSweepClip("Beat_Kick", 0.10f, 140f, 48f, 0.9f);
            _beatHatClip = CreateChimeClip("Beat_Hat", 0.05f, 1100f, 1650f);
        }

        private static AudioClip CreateSweepClip(string name, float duration, float startFreq, float endFreq, float amp)
        {
            const int sampleRate = 44100;
            int length = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] samples = new float[length];
            double phase = 0.0;

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / length;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += 2.0 * Math.PI * freq / sampleRate;
                float env = 1f - t;
                samples[i] = Mathf.Sin((float)phase) * env * env * amp;
            }

            AudioClip clip = AudioClip.Create(name, length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateChimeClip(string name, float duration, float freqA, float freqB)
        {
            const int sampleRate = 44100;
            int length = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] samples = new float[length];

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / length;
                float freq = t < 0.38f ? freqA : freqB;
                float env = Mathf.Pow(1f - t, 1.5f);
                samples[i] = Mathf.Sin(2f * Mathf.PI * freq * (i / (float)sampleRate)) * env * 0.45f;
            }

            AudioClip clip = AudioClip.Create(name, length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateCrashClip(string name, float duration)
        {
            const int sampleRate = 44100;
            int length = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] samples = new float[length];
            System.Random rng = new System.Random(42);

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / length;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float low = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(160f, 55f, t) * (i / (float)sampleRate));
                float env = Mathf.Pow(1f - t, 1.8f);
                samples[i] = (noise * 0.45f + low * 0.55f) * env * 0.65f;
            }

            AudioClip clip = AudioClip.Create(name, length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
