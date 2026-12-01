using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShatterlightStudios.Marketing
{
    /// <summary>
    ///  One feature of marketing mode. <see cref="MarketingMode"/> enters, ticks (in LateUpdate, after gameplay) and
    /// exits its modules in order; Exit must undo everything Enter and Tick changed.
    /// </summary>
    public abstract class MarketingModule : MonoBehaviour
    {
        protected MarketingMode Mode { get; private set; }
        protected MarketingSettings Settings => Mode.Settings;

        public void Bind(MarketingMode mode) => Mode = mode;

        public virtual void Enter() { }
        public virtual void Exit() { }
        public abstract void Tick(Keyboard keyboard, Mouse mouse);

        /// <summary>Key help for the F1 overlay, one line.</summary>
        public virtual void Help(StringBuilder text) { }

        /// <summary>Current values for the overlay's status line.</summary>
        public virtual void Status(StringBuilder text) { }
    }
}
