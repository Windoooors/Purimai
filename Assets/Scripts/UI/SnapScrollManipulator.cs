using System;
using LitMotion;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace UI
{
    public class SnapScrollManipulator : Manipulator
    {
        private const float VelocityThreshold = 300f;
        private const int FrameIntervalMs = 33;
        private const float SnapDuration = 0.5f;
        private const float AlignmentTolerance = 0.5f;

        private readonly float _itemHeight;
        private readonly float _offset;


        public EventHandler<CenteredIndexChangedEventArgs> OnCenteredIndexChanged;


        public EventHandler<SnapToItemEventArgs> OnSnapToItem;

        public Func<int, int> ResolveSnapTarget;

        private bool _animationByHand;
        private int _animationTargetIndex;
        private int _currentIndexAfterAnimation;
        private float _lastY;
        private IVisualElementScheduledItem _monitorTask;
        private MotionHandle _motionHandle;
        private VisualElement _panelRoot;
        private float _scrollDecelerationRate;
        private ScrollView _scrollView;
        private bool _touchHeld;
        private TouchTracker _tracker;
        private bool _uiPointerHeld;
        private int _uiPointerId = -1;

        public SnapScrollManipulator(float itemHeight, float offset)
        {
            _itemHeight = itemHeight;
            _offset = offset;
        }


        public bool IsLocked { get; set; }


        public bool IsInputBlocked { get; set; }

        public bool IsUserDriven { get; private set; }

        public bool IsPointerHeld => _touchHeld || _uiPointerHeld;


        public int CenteredIndex { get; private set; }


        public int ReferenceIndex => IsAnimating ? _animationTargetIndex : CenteredIndex;


        public float Velocity { get; private set; }

        public bool IsAnimating { get; private set; }


        public bool IsSettled => _scrollView != null && !IsPointerHeld && !IsAnimating &&
                                 math.abs(Velocity) < VelocityThreshold &&
                                 math.abs(_scrollView.scrollOffset.y - IndexToOffset(CenteredIndex)) <=
                                 AlignmentTolerance;

        public event Action OnUserInteractionStarted;
        public event Action OnPointerHeldChanged;

        protected override void RegisterCallbacksOnTarget()
        {
            _scrollView = target as ScrollView;
            if (_scrollView == null) return;

            _scrollDecelerationRate = _scrollView.scrollDecelerationRate;

            _tracker = new TouchTracker(target, OnTouchPressed, OnTouchReleased);

            _monitorTask = _scrollView.schedule.Execute(OnFrameUpdate).Every(FrameIntervalMs);

            _scrollView.verticalScroller.valueChanged += OnScrollValueChanged;

            target.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            target.RegisterCallback<PointerMoveEvent>(OnPointerMove, TrickleDown.TrickleDown);
            target.RegisterCallback<WheelEvent>(OnWheel, TrickleDown.TrickleDown);
            target.RegisterCallback<AttachToPanelEvent>(OnAttached);
            target.RegisterCallback<DetachFromPanelEvent>(OnDetached);

            HookPanelRoot(target.panel);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            _monitorTask?.Pause();
            _tracker?.Dispose();
            _motionHandle.TryCancel();
            IsAnimating = false;

            if (_scrollView != null)
                _scrollView.verticalScroller.valueChanged -= OnScrollValueChanged;

            target.UnregisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            target.UnregisterCallback<PointerMoveEvent>(OnPointerMove, TrickleDown.TrickleDown);
            target.UnregisterCallback<WheelEvent>(OnWheel, TrickleDown.TrickleDown);
            target.UnregisterCallback<AttachToPanelEvent>(OnAttached);
            target.UnregisterCallback<DetachFromPanelEvent>(OnDetached);

            UnhookPanelRoot();
        }

        private void OnAttached(AttachToPanelEvent evt)
        {
            HookPanelRoot(evt.destinationPanel);
        }

        private void OnDetached(DetachFromPanelEvent evt)
        {
            target.RemoveManipulator(this);
        }

        private void HookPanelRoot(IPanel panel)
        {
            UnhookPanelRoot();

            _panelRoot = panel?.visualTree;
            if (_panelRoot == null) return;

            // Released pointers may end up anywhere on the panel, so listen at the root.
            _panelRoot.RegisterCallback<PointerUpEvent>(OnAnyPointerUp, TrickleDown.TrickleDown);
            _panelRoot.RegisterCallback<PointerCancelEvent>(OnAnyPointerCancel, TrickleDown.TrickleDown);
        }

        private void UnhookPanelRoot()
        {
            if (_panelRoot == null) return;

            _panelRoot.UnregisterCallback<PointerUpEvent>(OnAnyPointerUp, TrickleDown.TrickleDown);
            _panelRoot.UnregisterCallback<PointerCancelEvent>(OnAnyPointerCancel, TrickleDown.TrickleDown);
            _panelRoot = null;
        }

        private void OnScrollValueChanged(float value)
        {
            var index = OffsetToIndex(value);
            if (index == CenteredIndex)
                return;

            var previous = CenteredIndex;
            CenteredIndex = index;

            OnCenteredIndexChanged?.Invoke(this, new CenteredIndexChangedEventArgs
            {
                PreviousIndex = previous,
                CurrentIndex = index,
                Direction = index > previous ? 1 : -1,
                IsUserDriven = IsUserDriven
            });
        }

        private void OnFrameUpdate()
        {
            if (IsLocked || _scrollView == null)
                return;

            var currentY = _scrollView.scrollOffset.y;

            if (currentY < 10)
                return;

            Velocity = (currentY - _lastY) / FrameIntervalMs * 1000;
            _lastY = currentY;

            if (IsAnimating)
                return;

            // Safety net: a missed PointerUp must never keep the list "held" (that would disable snapping).
            if (IsPointerHeld && !AnyPointerPressed())
            {
                SetUiPointerHeld(false);
                SetTouchHeld(false);
            }

            if (IsPointerHeld || math.abs(Velocity) >= VelocityThreshold)
            {
                _scrollView.scrollDecelerationRate = _scrollDecelerationRate;
                return;
            }

            // Inertia has (almost) stopped: snap.
            var physicalIndex = OffsetToIndex(currentY);
            var targetIndex = !IsUserDriven && ResolveSnapTarget != null
                ? ResolveSnapTarget(physicalIndex)
                : physicalIndex;

            var targetY = IndexToOffset(targetIndex);

            if (math.abs(currentY - targetY) <= AlignmentTolerance)
            {
                // Already (practically) centered: align exactly without replaying an animation.
                if (!Mathf.Approximately(currentY, targetY))
                    _scrollView.verticalScroller.value = targetY;

                CompleteSnap(targetIndex, IsUserDriven);
                return;
            }

            StartSnap(targetIndex, true, IsUserDriven);
        }

        private static bool AnyPointerPressed()
        {
            var touchscreen = Touchscreen.current;
            if (touchscreen != null)
                foreach (var touch in touchscreen.touches)
                    if (touch.press.isPressed)
                        return true;

            return Mouse.current?.leftButton.isPressed == true || Pen.current?.tip.isPressed == true;
        }

        private float IndexToOffset(int index)
        {
            return index * _itemHeight - _offset;
        }

        private int OffsetToIndex(float offset)
        {
            return Mathf.RoundToInt((offset + _offset) / _itemHeight);
        }

        private void StopSnapping()
        {
            IsAnimating = false;
            _motionHandle.TryCancel();
        }

        private void StartSnap(int targetIndex, bool animated, bool byHand)
        {
            StopSnapping();

            // Kills any running inertia of the ScrollView so it doesn't fight the animation.
            _scrollView.scrollDecelerationRate = 0;

            var targetY = IndexToOffset(targetIndex);

            if (!animated)
            {
                _scrollView.verticalScroller.value = targetY;
                CenteredIndex = targetIndex;

                // A jump is not movement: don't let it register as a huge velocity next frame.
                _lastY = targetY;
                Velocity = 0;
                CompleteSnap(targetIndex, byHand);
                return;
            }

            IsAnimating = true;
            _animationTargetIndex = targetIndex;
            _animationByHand = byHand;

            var startValue = _scrollView.verticalScroller.value;

            _motionHandle = LMotion.Create(startValue, targetY, SnapDuration)
                .WithEase(Ease.OutExpo)
                .WithOnComplete(() =>
                {
                    IsAnimating = false;
                    CompleteSnap(targetIndex, _animationByHand);
                })
                .Bind(x => _scrollView.verticalScroller.value = x);
        }

        private void CompleteSnap(int targetIndex, bool byHand)
        {
            if (targetIndex != _currentIndexAfterAnimation)
                OnSnapToItem?.Invoke(this, new SnapToItemEventArgs { TargetIndex = targetIndex, IsByHand = byHand });

            _currentIndexAfterAnimation = targetIndex;
        }


        public void SnapToItem(int targetIndex, bool animated = true)
        {
            IsUserDriven = false;
            StartSnap(targetIndex, animated, false);
        }

        public void UserSnapToItem(int targetIndex)
        {
            if (IsLocked || IsInputBlocked)
                return;

            IsUserDriven = true;
            OnUserInteractionStarted?.Invoke();
            StartSnap(targetIndex, true, true);
        }

        public void CancelPendingSnap()
        {
            if (!IsUserDriven)
                return;

            IsUserDriven = false;

            if (!IsAnimating)
                return;

            var resolved = ResolveSnapTarget?.Invoke(_animationTargetIndex) ?? _animationTargetIndex;

            if (resolved == _animationTargetIndex)
                _animationByHand = false;
            else
                StartSnap(resolved, true, false);
        }

        public int SnapToNearest(int direction, int targetRawIndex, int rawItemCount, bool animated = true,
            int? referenceIndex = null)
        {
            var reference = referenceIndex ?? ReferenceIndex;
            var targetIndex = FindNearestIndex(reference, targetRawIndex, rawItemCount, direction);

            if (animated && IsAnimating && targetIndex == _animationTargetIndex)
            {
                IsUserDriven = false;
                _animationByHand = false;
                return targetIndex;
            }

            SnapToItem(targetIndex, animated);
            return targetIndex;
        }

        public static int FindNearestIndex(int reference, int targetRawIndex, int rawItemCount, int direction)
        {
            if (rawItemCount <= 0)
                return reference;

            var referenceRaw = (reference % rawItemCount + rawItemCount) % rawItemCount;
            var candidate = reference - referenceRaw + targetRawIndex;

            if (direction > 0)
            {
                if (candidate < reference) candidate += rawItemCount;
            }
            else if (direction < 0)
            {
                if (candidate > reference) candidate -= rawItemCount;
            }
            else
            {
                if (candidate - reference > rawItemCount / 2f) candidate -= rawItemCount;
                else if (reference - candidate > rawItemCount / 2f) candidate += rawItemCount;
            }

            return candidate;
        }

        public class SnapToItemEventArgs : EventArgs
        {
            public bool IsByHand;
            public int TargetIndex { get; set; }
        }

        public class CenteredIndexChangedEventArgs : EventArgs
        {
            public int CurrentIndex;
            public int Direction;
            public bool IsUserDriven;
            public int PreviousIndex;
        }

        #region Input

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (IsInputBlocked)
            {
                evt.StopPropagation();
                return;
            }

            if (IsLocked)
                return;

            var wasHeld = IsPointerHeld;
            _uiPointerId = evt.pointerId;
            SetUiPointerHeld(true);
            BeginUserInteraction(wasHeld);
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            if (IsInputBlocked)
                evt.StopPropagation();
        }

        private void OnWheel(WheelEvent evt)
        {
            if (IsInputBlocked)
            {
                evt.StopPropagation();
                return;
            }

            if (IsLocked)
                return;

            BeginUserInteraction(IsPointerHeld);
        }

        private void OnAnyPointerUp(PointerUpEvent evt)
        {
            if (evt.pointerId == _uiPointerId)
                SetUiPointerHeld(false);
        }

        private void OnAnyPointerCancel(PointerCancelEvent evt)
        {
            if (evt.pointerId == _uiPointerId)
                SetUiPointerHeld(false);
        }

        private void OnTouchPressed()
        {
            if (IsLocked || IsInputBlocked)
                return;

            var wasHeld = IsPointerHeld;
            SetTouchHeld(true);
            BeginUserInteraction(wasHeld);
        }

        private void OnTouchReleased()
        {
            SetTouchHeld(false);
        }

        private void SetUiPointerHeld(bool held)
        {
            var before = IsPointerHeld;
            _uiPointerHeld = held;
            if (!held) _uiPointerId = -1;
            if (before != IsPointerHeld) OnPointerHeldChanged?.Invoke();
        }

        private void SetTouchHeld(bool held)
        {
            var before = IsPointerHeld;
            _touchHeld = held;
            if (before != IsPointerHeld) OnPointerHeldChanged?.Invoke();
        }

        private void BeginUserInteraction(bool alreadyHeld)
        {
            StopSnapping();
            _scrollView.scrollDecelerationRate = _scrollDecelerationRate;
            IsUserDriven = true;

            if (!alreadyHeld)
                OnUserInteractionStarted?.Invoke();
        }

        #endregion
    }
}