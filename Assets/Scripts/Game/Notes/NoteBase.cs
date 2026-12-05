using UnityEngine;

namespace Game.Notes
{
    public abstract class NoteBase : MonoBehaviour
    {
        public int emergingTime;
        [HideInInspector] public bool manualUpdateEnabled = true;

        protected void DisableManualUpdate()
        {
            manualUpdateEnabled = false;
            enabled = false;
        }

        public abstract void ManualUpdate();

        public abstract void AddAutoPlayKeyFrame();
    }
}