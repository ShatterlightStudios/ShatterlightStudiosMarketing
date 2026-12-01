using System;

namespace ShatterlightStudios.Marketing
{
    /// <summary>
    ///  How a game plugs into marketing mode without the package knowing about it. Register once at startup, e.g.
    /// <c>[RuntimeInitializeOnLoadMethod] static void Hook() => MarketingHooks.Player = new MyPlayerSubject();</c>
    /// </summary>
    public static class MarketingHooks
    {
        /// <summary>The local player, so marketing mode can show it from outside (head, shadow) and B can hide it. Optional.</summary>
        public static IMarketingSubject Player { get; set; }

        /// <summary>Raised after marketing mode takes over: pause the game's own systems, hide custom UI.</summary>
        public static event Action Entered;

        /// <summary>Raised after marketing mode has handed everything back.</summary>
        public static event Action Exited;

        internal static void RaiseEntered() => Entered?.Invoke();
        internal static void RaiseExited() => Exited?.Invoke();
    }

    /// <summary>
    ///  The game's player as marketing mode sees it. In first person the body is usually headless or shadow-only;
    /// a free camera needs it whole.
    /// </summary>
    public interface IMarketingSubject
    {
        /// <summary>The free camera took over: show the player the way other people see it.</summary>
        void OnMarketingEnter();

        /// <summary>Back to the game's own view; undo everything, including <see cref="Hidden"/>.</summary>
        void OnMarketingExit();

        /// <summary>Whole body hidden (B), to keep yourself out of a shot.</summary>
        bool Hidden { get; set; }
    }
}
