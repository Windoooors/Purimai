using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;

namespace Game
{
    public class SimulatedSensorManager : MonoBehaviour
    {
        public static SimulatedSensorManager Instance;
        public float offset;

        private void Awake()
        {
            Instance = this;
            EnhancedTouchSupport.Enable();

#if UNITY_6000_5_OR_NEWER
            if (FindObjectsByType<SimulatedSensorManager>(FindObjectsInactive.Exclude).Length != 1)
#else
            if (FindObjectsByType<SimulatedSensorManager>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                    .Length != 1)
#endif
                gameObject.SetActive(false);

            DontDestroyOnLoad(gameObject);
        }
    }

    public class TouchEventArgs : EventArgs
    {
        private static readonly Dictionary<string, TouchEventArgs> Cache = new(40);

        public readonly string SensorId;

        public TouchEventArgs(string sensorId)
        {
            SensorId = sensorId;
        }

        public static TouchEventArgs Get(string sensorId)
        {
            if (!Cache.TryGetValue(sensorId, out var args))
            {
                args = new TouchEventArgs(sensorId);
                Cache[sensorId] = args;
            }

            return args;
        }
    }
}