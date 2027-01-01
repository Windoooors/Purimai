using System.Collections.Generic;
using Game.NoteEffects;
using Game.Theming;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game
{
    public class AreaARipple : MonoBehaviour
    {
        private static readonly string[] LaneSensorIds = { "A1", "A2", "A3", "A4", "A5", "A6", "A7", "A8" };
        public static readonly List<AreaARipple> AreaARipples = new();
        public string sensorId;

        private TapJudgeDisplayHandler _handler;

        private bool _showRippleFlag = true;

        private void Start()
        {
            AreaARipples.Add(this);

            _handler = GetComponent<TapJudgeDisplayHandler>();

            SimulatedSensor.OnTap += Show;

            SceneManager.sceneLoaded += ClearList;
            return;

            void ClearList(Scene scene, LoadSceneMode mode)
            {
                SceneManager.sceneLoaded -= ClearList;
                AreaARipples.Clear();
            }
        }

        private void OnDestroy()
        {
            SimulatedSensor.OnTap -= Show;
        }

        public static void CancelByLane(int lane)
        {
            if (lane < 1 || lane > LaneSensorIds.Length)
                return;

            CancelBySensorId(LaneSensorIds[lane - 1]);
        }

        public static void CancelBySensorId(string targetSensorId)
        {
            for (var i = 0; i < AreaARipples.Count; i++)
                if (AreaARipples[i].sensorId == targetSensorId)
                {
                    AreaARipples[i]._showRippleFlag = false;
                    return;
                }
        }

        private void Show(object sender, TouchEventArgs e)
        {
            if (e.SensorId == sensorId)
            {
                if (_showRippleFlag)
                    _handler.ShowSingleEffect(SkinKeys.AreaARipple);
                else
                    _showRippleFlag = true;
            }
        }
    }
}