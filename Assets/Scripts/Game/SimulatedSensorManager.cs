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

            if (FindObjectsByType<SimulatedSensorManager>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                    .Length != 1)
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