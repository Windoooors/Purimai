#if !UNITY_EDITOR
using UnityEngine.Scripting;
#endif
using System.Collections;
using System.Linq;
using Game.NoteEffects;
using Game.Notes;
using Game.Notes.TapBasedNotes;
using Game.Theming;
using LitMotion;
using UI;
using UI.Settings;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
using Logger = Logging.Logger;
#if UNITY_EDITOR
using EditorScript;
#endif

#if !UNITY_EDITOR
using System;
#endif

namespace Game
{
    public class ChartPlayer : MonoBehaviour
    {
        private const float DefaultLandscapeSize = 5.5f;

        private const int GlobalInputOffset = 11;

        private static readonly int MainTexPropertyId = Shader.PropertyToID("_MainTex");
        private static readonly int BackgroundPropertyId = Shader.PropertyToID("_Background");
        private static readonly int WidthPropertyId = Shader.PropertyToID("_Width");
        private static readonly int HeightPropertyId = Shader.PropertyToID("_Height");
        private static readonly int TintPropertyId = Shader.PropertyToID("_Tint");

        public static ChartPlayer Instance;

        public RawImage backgroundImage;

        public Image backgroundBrightnessCover;

        public float flowSpeed;
        public float touchFlowSpeed;
        public float slideAppearanceDelay;

        public int slideJudgeDisplayAnimationDuration = 600;
        public int slideConcealDelay = 33;

        public int judgeDelay;

        public SpriteRenderer judgeCircleSpriteRenderer;
        public SpriteRenderer judgeCircleGlowSpriteRenderer;

        public Color[] judgeCircleColors;

        public int timeGapBeforeSlideStartsAppearing;
        [HideInInspector] public int slideFadeInDuration;

        public HoldRipperDisplayHandler[] holdRippleAnimators;
        public TapJudgeDisplayHandler fireworksAnimator;
        public Animator judgeCircleGlowAnimator;

        public AnimationClip judgeDisplayAnimationClip;

        public JudgeSettings tapJudgeSettings;
        public JudgeSettings touchJudgeSettings;
        public JudgeSettings slideJudgeSettings;
        public JudgeSettings holdTailJudgeSettings;

        public bool isPlaying;

        public int levelDifficultyIndex;

        private readonly float _generalPlaybackDelayInSeconds = 3f;
        private readonly float _maxCalibrationRate = 0.1f;
        private int _calibrationTimes;

        private Camera _camera;

        private bool _chartHasVideo;

        private CueSoundPlayerBase _cueSoundPlayer;

        private Coroutine _delayedAudioPlaybackRoutine;

        private Coroutine _delayedVideoPlaybackRoutine;
        private float _needCalibrationThreshold = 0.03f;
        private NoteGenerator _noteGenerator;

        private bool _paused;

        private AudioHandlerBase _songAudioHandler;

        private float _songLengthInSeconds;
        private float _songPositionWhenCalibrationThresholdChanged;

        private float _songVolume;

        private bool _startCalibrated;

        private float _timeInSeconds;

        private float _timeScale;
        private VideoPlayer _videoPlayer;
        private RenderTexture _videoTexture;

        public Maidata Maidata { get; private set; }

        public float TimeInMilliseconds => _timeInSeconds * 1000f;

        public void Awake()
        {
#if !UNITY_EDITOR
            GarbageCollector.GCMode = GarbageCollector.Mode.Disabled;
#endif
            Instance = this;
            _noteGenerator = NoteGenerator.Instance;

            _needCalibrationThreshold = PlayerPrefs.GetFloat("CalibrationDeltaTimeThreshold", 0.020f);

            Logger.LogInfo("Calibration Threshold: " + _needCalibrationThreshold);

            _camera = FindAnyObjectByType<Camera>();

            ScreenOrientationManager.Instance.ScreenChanged += UpdateCameraSize;

            judgeDelay = SettingsPool.GetValue("input_delay") + GlobalInputOffset;
            flowSpeed = SettingsPool.GetValue("flow_speed") * 0.25f + 1;

            touchFlowSpeed = SettingsPool.GetValue("touch_flow_speed") * 0.25f + 1;

            if (flowSpeed.Equals(10.25f)) flowSpeed = 49;
            if (touchFlowSpeed.Equals(10.25f)) touchFlowSpeed = 49;

            slideAppearanceDelay = (SettingsPool.GetValue("slide_appearance_delay") - 10) / 10f;

            if (judgeDisplayAnimationClip != null)
                slideJudgeDisplayAnimationDuration = (int)(judgeDisplayAnimationClip.length * 1000);

            SkinRuntimeBinder.BindChartPlayer(this);

            timeGapBeforeSlideStartsAppearing = (int)(2400 / flowSpeed * (1 - slideAppearanceDelay));
            slideFadeInDuration = timeGapBeforeSlideStartsAppearing > 200 ? timeGapBeforeSlideStartsAppearing : 200;

            SceneManager.sceneUnloaded += _ => { Destroy(_videoTexture); };

            _timeInSeconds = -_generalPlaybackDelayInSeconds;

            _songVolume = SettingsPool.GetValue("volume.song") / 10f;

            UpdateCameraSize();
        }

        private void Update()
        {
            if (!isPlaying || _paused)
                return;

            _timeInSeconds += Time.deltaTime;

            CalibrateTime();

            if (_timeInSeconds > math.max(_noteGenerator.endingTime / 1000f + 0.5f, _songLengthInSeconds))
            {
                isPlaying = false;
                LMotion.Create(_songVolume, 0, 0.5f).WithOnComplete(OnPlayCompleted)
                    .Bind(x =>
                    {
                        if (_songAudioHandler != null) _songAudioHandler.Volume = x;
                    });
            }

            var notes = _noteGenerator.notesList;
            var emergingThresholdMs = (_timeInSeconds + 0.1f) * 1000f;

            for (var i = 0; i < notes.Count; i++)
            {
                var noteBase = notes[i];
                if (emergingThresholdMs < noteBase.emergingTime)
                    continue;

                var judged = noteBase switch
                {
                    Tap tap => tap.headJudged,
                    Hold hold => hold.holdJudged,
                    _ => true
                };

                if (!judged || noteBase.manualUpdateEnabled)
                    noteBase.ManualUpdate();
            }
        }

        private void OnDestroy()
        {
            ScreenOrientationManager.Instance.ScreenChanged -= UpdateCameraSize;
            _cueSoundPlayer?.Dispose();
            DisposeSongAudioHandler();
        }

        public void DisposeSongAudioHandler()
        {
            _songAudioHandler?.Dispose();
            _songAudioHandler = null;
        }

        private void CalibrateTime()
        {
            if (!_songAudioHandler.IsPlaying)
                return;

            var songPosition = (float)_songAudioHandler.GetPosition();

            if (!_startCalibrated &&
                songPosition > 0)
            {
                _startCalibrated = true;
                _timeInSeconds = songPosition;
            }

            if (songPosition > 0 && math.abs(_timeInSeconds - songPosition) >
                _needCalibrationThreshold)
            {
                _calibrationTimes++;
                _timeInSeconds = songPosition;

                if (_calibrationTimes / (songPosition - _songPositionWhenCalibrationThresholdChanged) >
                    _maxCalibrationRate)
                {
                    _calibrationTimes = 0;
                    _songPositionWhenCalibrationThresholdChanged = songPosition;
                    _needCalibrationThreshold += 0.01f;

                    PlayerPrefs.SetFloat("CalibrationDeltaTimeThreshold", _needCalibrationThreshold);
                }
            }
        }

        private void ShowResult()
        {
            isPlaying = false;
            UIManager.Instance.ShowResult();
        }

        public void Pause(out bool succeed)
        {
            if (!isPlaying || _paused)
            {
                succeed = false;
                return;
            }

            SimulatedSensor.Enabled = false;

            SfxManager.Instance.PauseTouchHoldSound();

            if (_delayedVideoPlaybackRoutine != null)
            {
                StopCoroutine(_delayedVideoPlaybackRoutine);
                _delayedVideoPlaybackRoutine = null;
            }

            if (_delayedAudioPlaybackRoutine != null)
            {
                StopCoroutine(_delayedAudioPlaybackRoutine);
                _delayedAudioPlaybackRoutine = null;
            }

            _videoPlayer?.Pause();
            _songAudioHandler.Pause();
            _cueSoundPlayer?.Pause();

            _paused = true;

            succeed = true;

#if !UNITY_EDITOR
            GarbageCollector.GCMode = GarbageCollector.Mode.Enabled;
#endif
        }

        public void Resume()
        {
#if !UNITY_EDITOR
            GarbageCollector.GCMode = GarbageCollector.Mode.Disabled;
#endif

            StartCoroutine(ResumeRoutine());

            return;

            IEnumerator ResumeRoutine()
            {
                float scheduledDelay;
                var delay = 0.5f;

                if (_timeInSeconds > 0)
                    scheduledDelay = delay;
                else
                    scheduledDelay = -_timeInSeconds + delay;

                var scheduledDelayMs = Mathf.RoundToInt(scheduledDelay * 1000f);
                scheduledDelay = scheduledDelayMs / 1000f;

                _delayedVideoPlaybackRoutine = StartCoroutine(VideoPlaybackRoutine(scheduledDelay));
                _delayedAudioPlaybackRoutine = StartCoroutine(AudioPlaybackRoutine(scheduledDelay));
                _songAudioHandler.PlayDelayed(scheduledDelay);
                _cueSoundPlayer?.Play(scheduledDelayMs);

                yield return new WaitForSeconds(delay);

                if (SettingsPool.GetValue("auto_play") != 1)
                    SimulatedSensor.Enabled = true;

                _paused = false;

                SfxManager.Instance.UnpauseTouchHoldSound();
            }
        }

        private bool TryLoadVideo(string path)
        {
            if (path == "" || SettingsPool.GetValue("background_video_playback") == 0)
                return false;

            _chartHasVideo = true;

            _videoPlayer = backgroundImage.gameObject.AddComponent<VideoPlayer>();
            _videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
            _videoPlayer.playOnAwake = false;
            _videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            _videoPlayer.url = path;

            _videoPlayer.prepareCompleted += vp =>
            {
                _videoTexture = new RenderTexture((int)vp.width, (int)vp.height, 0, RenderTextureFormat.ARGB32)
                {
                    name = "VideoRT",
                    useMipMap = false,
                    autoGenerateMips = false,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };

                _videoTexture.Create();

                vp.targetTexture = _videoTexture;

                backgroundImage.texture = _videoTexture;
                backgroundImage.material.SetTexture(MainTexPropertyId, _videoTexture);
                judgeCircleGlowSpriteRenderer.material.SetTexture(BackgroundPropertyId, _videoTexture);

                judgeCircleGlowSpriteRenderer.material.SetFloat(WidthPropertyId, _videoPlayer.width);
                judgeCircleGlowSpriteRenderer.material.SetFloat(HeightPropertyId, _videoPlayer.height);

                backgroundImage.material.SetFloat(WidthPropertyId, _videoPlayer.width);
                backgroundImage.material.SetFloat(HeightPropertyId, _videoPlayer.height);
            };

            _videoPlayer.Prepare();

            return true;
        }

        private void InitializeCircleColor(int index, bool isUtage)
        {
            if (ThemeManager.HasJudgeCircleColor)
            {
                var targetIndex = isUtage ? 5 : index == 5 ? 4 : index;

                if (judgeCircleColors.Length <= targetIndex || targetIndex < 0)
                    targetIndex = 5;

                judgeCircleSpriteRenderer.color = judgeCircleColors[targetIndex];
                judgeCircleGlowSpriteRenderer.material.SetColor(TintPropertyId,
                    judgeCircleColors[targetIndex]);
            }
            else
            {
                judgeCircleSpriteRenderer.color = Color.white;
                judgeCircleGlowSpriteRenderer.material.SetColor(TintPropertyId, Color.white);
            }
        }

        private void OnPlayCompleted()
        {
            _songAudioHandler.Stop();
            _cueSoundPlayer?.Pause();

            ShowResult();
        }

        private void Play()
        {
            _delayedVideoPlaybackRoutine = StartCoroutine(VideoPlaybackRoutine(_generalPlaybackDelayInSeconds));

            isPlaying = true;

            PlayAudio();
        }


        private IEnumerator AudioPlaybackRoutine(float delay)
        {
            yield return new WaitForSeconds(delay);

            _timeInSeconds = (float)_songAudioHandler.GetPosition();
        }

        private IEnumerator VideoPlaybackRoutine(float delay)
        {
            yield return new WaitForSeconds(delay);

            if (_chartHasVideo)
            {
                _videoPlayer.Play();
                backgroundImage.color = Color.white;
            }
        }

        private void UpdateCameraSize()
        {
            var aspectRatio = (float)Screen.currentResolution.width / Screen.currentResolution.height;

            if (aspectRatio >= 1.0f)
                _camera.orthographicSize = DefaultLandscapeSize;
            else
                _camera.orthographicSize = DefaultLandscapeSize / aspectRatio;
        }

        private void PlayAudio()
        {
            isPlaying = true;

            _songLengthInSeconds = (float)_songAudioHandler.Duration;

            var delayMs = Mathf.RoundToInt(_generalPlaybackDelayInSeconds * 1000f);
            var delaySeconds = delayMs / 1000f;

            _delayedAudioPlaybackRoutine = StartCoroutine(AudioPlaybackRoutine(delaySeconds));
            _songAudioHandler.PlayDelayed(delaySeconds);
            _cueSoundPlayer?.Play(delayMs);
        }

        public void InitializeLevel(Maidata maidata, int difficultyIndex)
        {
#if !UNITY_EDITOR
            try
            {
#endif
            Logger.LogInfo("Loading Chart..");

            Maidata = maidata;

            _timeScale = SettingsPool.GetValue("time_scale") / 100f;
            if (!(_timeScale > 0))
            {
                Logger.LogError($"Invalid time scale {_timeScale}, falling back to 1.");
                _timeScale = 1f;
            }

            DisposeSongAudioHandler();
            _songAudioHandler = maidata.CreateSongAudioHandler(_timeScale);
            _songAudioHandler.Volume = _songVolume;

            levelDifficultyIndex = difficultyIndex;

            var chart = maidata.Charts.ToList().Find(x => x.DifficultyIndex == difficultyIndex);
            var simaiChart = maidata.ParseChart(chart?.DifficultyIndex ?? difficultyIndex);

            _noteGenerator = NoteGenerator.Instance;
            _noteGenerator.GenerateNotes(simaiChart, maidata.FirstNoteTime,
                difficultyIndex is 0 or 1 or 2);

            _cueSoundPlayer?.Dispose();
            _cueSoundPlayer = CueSoundPlayerBase.Create();
            _cueSoundPlayer.Initialize(_noteGenerator.CriticalTimeList.ToArray());

            var useBlurredCover = SettingsPool.GetValue("blurred_cover") != 0;

            if (!TryLoadVideo(maidata.PvPath))
            {
                backgroundImage.color = Color.white;
                var tex = useBlurredCover
                    ? maidata.BlurredSongCoverAsBackgroundDecodedImage.GetTexture2D()
                    : maidata.SongCoverDecodedImage.GetTexture2D();

                judgeCircleGlowSpriteRenderer.material.SetTexture(BackgroundPropertyId, tex);

                judgeCircleGlowSpriteRenderer.material.SetFloat(WidthPropertyId, tex.width);
                judgeCircleGlowSpriteRenderer.material.SetFloat(HeightPropertyId, tex.height);

                backgroundImage.texture = tex;
                backgroundImage.material.SetTexture(MainTexPropertyId, tex);

                backgroundImage.material.SetFloat(WidthPropertyId, tex.width);
                backgroundImage.material.SetFloat(HeightPropertyId, tex.height);

                Logger.LogInfo("Chart has no video.");
            }
            else
            {
                backgroundImage.texture = null;
                backgroundImage.color = Color.black;

                Logger.LogInfo("Chart video successfully loaded.");
            }

            InitializeCircleColor(difficultyIndex - 1, maidata.IsUtage);

            var darkness = SettingsPool.GetValue("background_brightness") switch
            {
                0 => 1f,
                1 => 0.7f,
                2 => 0.435f,
                3 => 0.3f,
                4 => 0.2f,
                5 => 0,
                _ => 0.435f
            };

            backgroundBrightnessCover.color = new Color(0, 0, 0, darkness);

            Play();
#if !UNITY_EDITOR
            }
            catch (Exception e)
            {
                Logger.LogError(
                    $"Chart Initialization failed: {e.Message}\nStack Trace: {e.StackTrace}");
            }
#endif
        }


#if UNITY_EDITOR
        [InspectorButton("Skip Playback")]
        public void Skip()
        {
            _timeInSeconds = math.max(_songLengthInSeconds, NoteGenerator.Instance.endingTime / 1000f + 0.5f);
            _songAudioHandler.Pause();
            _cueSoundPlayer?.Pause();
            _videoPlayer?.Stop();
            ShowResult();
        }
#endif
    }
}