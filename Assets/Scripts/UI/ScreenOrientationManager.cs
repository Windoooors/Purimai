#if UNITY_ANDROID || UNITY_OPENHARMONY
using System.Collections;
#endif
using System;
using System.Collections;
using UnityEngine;
using Logger = Logging.Logger;

namespace UI
{
    public class ScreenOrientationManager : MonoBehaviour
    {
        private static ScreenOrientationManager _instance;

        public Action ScreenChanged;

        private ScreenOrientation _lastLandscapeOrientation = ScreenOrientation.LandscapeLeft;

        private ScreenOrientation _lastScreenOrientation = ScreenOrientation.AutoRotation;

        public static ScreenOrientationManager Instance =>
            _instance ??= FindAnyObjectByType<ScreenOrientationManager>();

        private void Awake()
        {
            _instance = this;
        }

        private void Update()
        {
            if (Screen.orientation != _lastScreenOrientation)
            {
                ScreenChanged?.Invoke();
                StartCoroutine(WaitAndEmit());
                if (_lastScreenOrientation is ScreenOrientation.LandscapeLeft or ScreenOrientation.LandscapeRight)
                    _lastLandscapeOrientation = _lastScreenOrientation;
            }

            _lastScreenOrientation = Screen.orientation;
            return;

            IEnumerator WaitAndEmit()
            {
                yield return new WaitForSeconds(1f);
                ScreenChanged?.Invoke();
            }
        }

        public void EnablePortrait()
        {
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = true;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;

            Screen.orientation = ScreenOrientation.AutoRotation;

            Logger.LogInfo("Screen rotation set to portrait-only.");
        }

        public void DisablePortrait()
        {
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;

#if UNITY_ANDROID || UNITY_OPENHARMONY
            Screen.orientation = _lastLandscapeOrientation;

            StartCoroutine(WaitAndEnableAutoRotation());
#endif

#if !(UNITY_ANDROID || UNITY_OPENHARMONY)
            Screen.orientation = ScreenOrientation.AutoRotation;
#endif

#if UNITY_ANDROID || UNITY_OPENHARMONY
            return;
            IEnumerator WaitAndEnableAutoRotation()
            {
                yield return new WaitForSeconds(0.5f);
                Screen.orientation = ScreenOrientation.AutoRotation;
            }
#endif
        }
    }
}