using System;
using System.Collections.Generic;
using System.IO;
using UI.Settings;
using UI.Settings.Managers;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game
{
    public class SfxManager : MonoBehaviour
    {
        private static SfxManager _instance;

        public readonly GameSoundNameData GameSoundNameData = new()
        {
            audioSoundNameDataDict = new Dictionary<string, AudioSoundNameData>
            {
                { "cue", new AudioSoundNameData("sfx/cue_sound.wav") },
                { "preparatory_beat", new AudioSoundNameData("sfx/preparatory_beat_sound.wav") },
                { "slide", new AudioSoundNameData("sfx/slide_sound.wav") },
                { "slided_break", new AudioSoundNameData("sfx/break_slide_slide_sound.wav") },
                { "break_extra", new AudioSoundNameData("sfx/break_extra_sound.wav") },
                { "break_perfect", new AudioSoundNameData("sfx/break_perfect_sound.wav") },
                { "break_great", new AudioSoundNameData("sfx/break_great_sound.wav") },
                { "perfect", new AudioSoundNameData("sfx/perfect_sound.wav") },
                { "great", new AudioSoundNameData("sfx/great_sound.wav") },
                { "good", new AudioSoundNameData("sfx/good_sound.wav") },
                { "ex", new AudioSoundNameData("sfx/ex_sound.wav") },
                { "break_slide_launch", new AudioSoundNameData("sfx/break_slide_launch_sound.wav") },
                { "touch_fireworks", new AudioSoundNameData("sfx/touch_fireworks.wav") },
                { "touch", new AudioSoundNameData("sfx/touch.wav") },
                { "touch_hold", new AudioSoundNameData("sfx/touch_hold.wav") }
            }
        };

        private readonly Dictionary<string, AudioHandlerBase> _audioHandlers = new();

        private readonly Dictionary<string, float> _volumes = new();

        private bool _holdingSoundPausing;

        private bool _holdingSoundPlaying;

        public static SfxManager Instance => _instance ??= FindAnyObjectByType<SfxManager>();

        private void Awake()
        {
            _instance = this;

            //AdaptToSettings();

            SettingsManager.OnSettingsChanged += AdaptToSettings;
        }

        private void Start()
        {
            SceneManager.sceneLoaded += (_, _) =>
            {
                _holdingSoundPlaying = false;
                _holdingSoundPausing = false;

                StopTouchHoldSound();
            };
        }

        private void Update()
        {
            if (!_holdingSoundPlaying || _holdingSoundPausing)
                return;

            var sound = _audioHandlers["touch_hold"];

            if (!sound.IsPlaying)
                ResetAndPlayTouchHoldSound();
        }

        private void LoadAllSoundData()
        {
            foreach (var handler in _audioHandlers.Values)
                handler.Dispose();

            _audioHandlers.Clear();

            foreach (var audioSoundNameData in GameSoundNameData.audioSoundNameDataDict)
                LoadSingleSoundData(audioSoundNameData.Value, audioSoundNameData.Key);
        }

        public void AdaptToSettings()
        {
            UpdatePair("tap", SettingsPool.GetValue("volume.tap") / 10f);
            UpdatePair("break", SettingsPool.GetValue("volume.break") / 10f);
            UpdatePair("slide", SettingsPool.GetValue("volume.slide") / 10f);
            UpdatePair("cue", SettingsPool.GetValue("volume.cue_sound") / 10f);
            UpdatePair("ex", SettingsPool.GetValue("volume.ex") / 10f);
            UpdatePair("break_slide_launch", SettingsPool.GetValue("volume.break_slide_launch") / 10f);
            UpdatePair("break_slide_slide", SettingsPool.GetValue("volume.break_slide_slide") / 10f);
            UpdatePair("break_slide_judge", SettingsPool.GetValue("volume.break_slide_judge") / 10f);
            UpdatePair("touch", SettingsPool.GetValue("volume.touch") / 10f);
            UpdatePair("touch_fireworks", SettingsPool.GetValue("volume.touch_fireworks") / 10f);

            LoadAllSoundData();

            return;

            void UpdatePair(string key, float value)
            {
                if (!_volumes.TryAdd(key, value))
                    _volumes[key] = value;
            }
        }

        public void PlayBreakSlideLaunchingSound()
        {
            var sound = _audioHandlers["break_slide_launch"];
            sound.Volume = _volumes["break_slide_launch"];
            sound.PlayOneShot();
        }

        public void StopTouchHoldSound()
        {
            _holdingSoundPlaying = false;

            var sound = _audioHandlers["touch_hold"];
            sound.Stop();
        }

        public void ResetAndPlayTouchHoldSound()
        {
            var sound = _audioHandlers["touch_hold"];
            sound.Volume = _volumes["touch"];
            sound.Stop();
            sound.Play();

            _holdingSoundPlaying = true;
        }

        public void PlayTouchSound()
        {
            var sound = _audioHandlers["touch"];
            sound.Volume = _volumes["touch"];
            sound.PlayOneShot();
        }

        public void PauseTouchHoldSound()
        {
            var sound = _audioHandlers["touch_hold"];
            _holdingSoundPausing = true;

            sound.Pause();
        }

        public void UnpauseTouchHoldSound()
        {
            _holdingSoundPausing = false;

            if (!_holdingSoundPlaying)
                return;

            var sound = _audioHandlers["touch_hold"];
            sound.Play();
        }

        public void PlayTouchFireworksSound()
        {
            var sound = _audioHandlers["touch_fireworks"];
            sound.Volume = _volumes["touch_fireworks"];
            sound.PlayOneShot();
        }

        public void PlayExSound()
        {
            var sound = _audioHandlers["ex"];
            sound.Volume = _volumes["ex"];
            sound.PlayOneShot();
        }

        public void PlaySlideSound()
        {
            var sound = _audioHandlers["slide"];
            sound.Volume = _volumes["slide"];
            sound.PlayOneShot();
        }

        public void PlayCueSound()
        {
            var sound = _audioHandlers["cue"];
            sound.Volume = _volumes["cue"];
            sound.PlayOneShot();
        }

        public void PlayBreakCriticalPerfectSound()
        {
            var sound = _audioHandlers["break_extra"];
            sound.Volume = _volumes["break"];
            sound.PlayOneShot();
            sound = _audioHandlers["break_perfect"];
            sound.Volume = _volumes["break"];
            sound.PlayOneShot();
        }

        public void PlaySlideBreakPerfectSound()
        {
            var sound = _audioHandlers["break_extra"];

            if (_volumes["break_slide_judge"] == 0)
                return;

            sound.Volume = _volumes["break_slide_judge"];
            sound.PlayOneShot();
        }

        public void PlaySlideBreakSlidedSound()
        {
            var sound = _audioHandlers["slided_break"];

            sound.Volume = _volumes["break_slide_judge"];
            sound.PlayOneShot();
        }

        public void PlayBreakPerfectSound()
        {
            var sound = _audioHandlers["break_perfect"];
            sound.Volume = _volumes["break"];
            sound.PlayOneShot();
        }

        public void PlayBreakGreatSound()
        {
            var sound = _audioHandlers["break_great"];
            sound.Volume = _volumes["break"];
            sound.PlayOneShot();
        }

        public void PlayPerfectSound()
        {
            var sound = _audioHandlers["perfect"];
            sound.Volume = _volumes["tap"];
            sound.PlayOneShot();
        }

        public void PlayGreatSound()
        {
            var sound = _audioHandlers["great"];
            sound.Volume = _volumes["tap"];
            sound.PlayOneShot();
        }

        public void PlayGoodSound()
        {
            var sound = _audioHandlers["good"];
            sound.Volume = _volumes["tap"];
            sound.PlayOneShot();
        }

        private void LoadSingleSoundData(AudioSoundNameData soundNameData, string dictKey)
        {
            if (soundNameData.inStreamingAssets)
            {
                var path = Path.Combine(soundNameData.directoryRelativeToStreamingAssets,
                    soundNameData.fileNameRelativeToDirectory);

                if (!BetterStreamingAssets.FileExists(path))
                    return;

                var data = BetterStreamingAssets.ReadAllBytes(path);

                var audioHandler = AudioHandlerBase.Create(data);

                UpdatePair(dictKey, audioHandler);
            }
            else
            {
                var path = soundNameData.fileNameRelativeToDirectory;

                if (!File.Exists(path))
                    return;

                var audioHandler = AudioHandlerBase.Create(path);

                UpdatePair(dictKey, audioHandler);
            }

            return;

            void UpdatePair(string key, AudioHandlerBase value)
            {
                if (!_audioHandlers.TryAdd(key, value))
                {
                    _audioHandlers[key].Dispose();
                    _audioHandlers[key] = value;
                }
            }
        }
    }

    [Serializable]
    public class AudioSoundNameData
    {
        public string fileNameRelativeToDirectory;
        public string directoryRelativeToStreamingAssets = "default_skin/";

        public bool inStreamingAssets = true;

        public AudioSoundNameData(string fileNameRelativeToDirectory)
        {
            this.fileNameRelativeToDirectory = fileNameRelativeToDirectory;
        }
    }

    public class GameSoundNameData
    {
        public Dictionary<string, AudioSoundNameData> audioSoundNameDataDict;
    }
}