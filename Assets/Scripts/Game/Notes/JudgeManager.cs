using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Notes
{
    public class JudgeManager : MonoBehaviour
    {
        private static JudgeManager _instance;
        private readonly List<JudgeAction> _holdJudgeActions = new();
        private readonly List<JudgeAction> _leaveJudgeActions = new();

        private readonly List<JudgeAction> _tapJudgeActions = new();
        public static JudgeManager Instance => _instance ??= FindAnyObjectByType<JudgeManager>();

        private void Awake()
        {
            _instance = this;

            SimulatedSensor.OnTap += OnTap;
            SimulatedSensor.OnLeave += OnLeave;
            SimulatedSensor.OnHold += OnHold;
        }

        private void OnDestroy()
        {
            SimulatedSensor.OnTap -= OnTap;
            SimulatedSensor.OnLeave -= OnLeave;
            SimulatedSensor.OnHold -= OnHold;
        }

        private void OnTap(object sender, TouchEventArgs e)
        {
            var currentTime = ChartPlayer.Instance.TimeInMilliseconds;
            for (var i = 0; i < _tapJudgeActions.Count; i++)
            {
                var x = _tapJudgeActions[i];
                if (x.Enabled && currentTime >= x.EnableTiming && currentTime <= x.DisableTiming)
                    x.Callback(sender, e);
            }
        }

        private void OnLeave(object sender, TouchEventArgs e)
        {
            var currentTime = ChartPlayer.Instance.TimeInMilliseconds;
            for (var i = 0; i < _leaveJudgeActions.Count; i++)
            {
                var x = _leaveJudgeActions[i];
                if (x.Enabled && currentTime >= x.EnableTiming && currentTime <= x.DisableTiming)
                    x.Callback(sender, e);
            }
        }

        private void OnHold(object sender, TouchEventArgs e)
        {
            var currentTime = ChartPlayer.Instance.TimeInMilliseconds;
            for (var i = 0; i < _holdJudgeActions.Count; i++)
            {
                var x = _holdJudgeActions[i];
                if (x.Enabled && currentTime >= x.EnableTiming && currentTime <= x.DisableTiming)
                    x.Callback(sender, e);
            }
        }

        public void RegisterTap(int enableTiming, int disableTiming, Action<object, TouchEventArgs> callback,
            out JudgeAction action)
        {
            action = new JudgeAction
                { EnableTiming = enableTiming, DisableTiming = disableTiming, Callback = callback };
            _tapJudgeActions.Add(action);
        }

        public void RegisterHold(int enableTiming, int disableTiming, Action<object, TouchEventArgs> callback,
            out JudgeAction action)
        {
            action = new JudgeAction
                { EnableTiming = enableTiming, DisableTiming = disableTiming, Callback = callback };
            _holdJudgeActions.Add(action);
        }

        public void RegisterLeave(int enableTiming, int disableTiming, Action<object, TouchEventArgs> callback,
            out JudgeAction action)
        {
            action = new JudgeAction
                { EnableTiming = enableTiming, DisableTiming = disableTiming, Callback = callback };
            _leaveJudgeActions.Add(action);
        }

        public class JudgeAction
        {
            public Action<object, TouchEventArgs> Callback;
            public int DisableTiming;
            public int EnableTiming;

            public bool Enabled = true;
        }
    }
}