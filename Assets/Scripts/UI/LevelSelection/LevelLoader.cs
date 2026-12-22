using System;
using System.Threading.Tasks;
using Game;
using UI.Result;
using UnityEngine;
using UnityEngine.SceneManagement;
using Logger = Logging.Logger;

namespace UI.LevelSelection
{
    public class LevelLoader : MonoBehaviour
    {
        private static LevelLoader _instance;

        public Action PlayerPrefsSavingProcedure;

        public Action SceneLoaded;
        private int _levelIndex;

        private Maidata _maidata;

        private bool _resourceLoaded;

        public static LevelLoader Current { get; private set; }

        public static LevelLoader Instance =>
            !_instance
#if UNITY_6000_5_OR_NEWER
                ? FindObjectsByType<LevelLoader>(FindObjectsInactive.Include)[^1]
#else
                ? FindObjectsByType<LevelLoader>(FindObjectsInactive.Include, FindObjectsSortMode.None)[^1]
#endif
                : _instance;

        public bool IsEnteringLevel { get; private set; }

        private void Awake()
        {
            _instance = this;
            Current = this;

            Initialize();
        }

        private void Update()
        {
            if (!IsEnteringLevel)
                return;

            if (_maidata.SongLoaded && _maidata.BlurredSongCoverGenerated && _maidata.CoverDataLoaded &&
                !_resourceLoaded)
            {
                _resourceLoaded = true;

                SceneManager.LoadSceneAsync("Game");
                SceneManager.sceneLoaded += OnSceneLoaded;
            }
        }

        private void Initialize()
        {
            _resourceLoaded = false;
            IsEnteringLevel = false;
            _maidata = null;
            _levelIndex = 0;
        }

        public void EnterLevel(Maidata maidata, int difficultyIndex)
        {
            Logger.LogInfo("Entering level: " + maidata.MaidataDirectoryName + ", Diff:" + difficultyIndex);

#if !UNITY_EDITOR
            try
            {
#endif
            SimulatedSensor.Clear();

            Scoreboard.Reset();

            _maidata = maidata;
            _levelIndex = difficultyIndex;

            if (LevelSelectionManager.Instance)
                LevelSelectionManager.Instance.StopSongPreview(maidata);

            _maidata.SongAudioHandler?.Stop();

            if (!maidata.SongLoaded)
                maidata.LoadSongClip();

            Task.Run(maidata.GenerateBlurredCover);

            ScreenOrientationManager.Instance.EnablePortrait();

            PlayerPrefsSavingProcedure?.Invoke();

            IsEnteringLevel = true;
#if !UNITY_EDITOR
        }
            catch (Exception e)
            {
                var error = "Entering level failed: " + maidata.MaidataDirectoryName + ", Diff:" +
                            difficultyIndex + ", Exception:" +
                            $"\n{e.Message}\nStack Trace:{e.StackTrace}";
                
                Logger.LogError(error);
            }
#endif
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;

            SimulatedSensor.Enabled = true;

            ChartPlayer.Instance.InitializeLevel(_maidata, _levelIndex);

            Initialize();

            SceneLoaded?.Invoke();

            UIManager.Instance.ShowCircleMask();
        }
    }
}