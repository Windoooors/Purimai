using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.SceneManagement;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace Game
{
    public class SimulatedSensor : MonoBehaviour
    {
        public static EventHandler<TouchEventArgs> OnTap;
        public static EventHandler<TouchEventArgs> OnHold;
        public static EventHandler<TouchEventArgs> OnLeave;

        public static bool Enabled = true;

        public static readonly List<SimulatedSensor> Sensors = new();

        [HideInInspector] public SimulatedSensorSettings settings;
        private readonly List<Finger> _activeFingers = new();

        private TouchEventArgs _cachedEventArgs;
        private Collider2D _collider;
        private Finger _currentFinger;
        private Camera _mainCamera;

        private void Start()
        {
            Touch.onFingerDown += OnFingerDown;
            Touch.onFingerMove += OnFingerMove;
            Touch.onFingerUp += OnFingerUp;

            _collider = GetComponent<Collider2D>();
            settings = GetComponent<SimulatedSensorSettings>();
            _cachedEventArgs = TouchEventArgs.Get(settings.sensorId);
            _mainCamera = Camera.main;

            Sensors.Add(this);

            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void Update()
        {
            if (_activeFingers.Count > 0 && Enabled)
                OnHold?.Invoke(this, _cachedEventArgs);
        }

        private void OnDestroy()
        {
            Touch.onFingerDown -= OnFingerDown;
            Touch.onFingerMove -= OnFingerMove;
            Touch.onFingerUp -= OnFingerUp;
            SceneManager.sceneLoaded -= OnSceneLoaded;

            Sensors.Clear();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _mainCamera = Camera.main;
        }

        public static void Clear()
        {
            OnTap = null;
            OnHold = null;
            OnLeave = null;
        }

        private void OnFingerDown(Finger finger)
        {
            Vector2 worldPos = _mainCamera.ScreenToWorldPoint(finger.screenPosition);
            if (!_collider.OverlapPoint(worldPos) || _activeFingers.Contains(finger))
                return;

            _activeFingers.Add(finger);
            if (Enabled)
                OnTap?.Invoke(this, _cachedEventArgs);
        }

        private void OnFingerUp(Finger finger)
        {
            if (!_activeFingers.Contains(finger)) return;

            _activeFingers.Remove(finger);

            if (_activeFingers.Count == 0)
                if (Enabled)
                    OnLeave?.Invoke(this, _cachedEventArgs);
        }

        private void OnFingerMove(Finger finger)
        {
            Vector2 worldPos = _mainCamera.ScreenToWorldPoint(finger.screenPosition);
            var isInside = _collider.OverlapPoint(worldPos);
            var isTracked = _activeFingers.Contains(finger);

            if (isInside && !isTracked)
            {
                _activeFingers.Add(finger);
                if (Enabled) OnTap?.Invoke(this, _cachedEventArgs);
            }
            else if (!isInside && isTracked)
            {
                _activeFingers.Remove(finger);
                if (_activeFingers.Count == 0)
                    if (Enabled)
                        OnLeave?.Invoke(this, _cachedEventArgs);
            }
        }
    }
}