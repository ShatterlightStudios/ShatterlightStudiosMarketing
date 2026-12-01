using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShatterlightStudios.Marketing
{
    /// <summary>
    ///  What's on screen and when: blocks gameplay input, hides the HUD, pauses or slows time, and tells the game's
    /// <see cref="MarketingHooks.Player"/> to show itself from outside (B hides it). In multiplayer, time changes only
    /// affect your own machine.
    /// </summary>
    public class PresentationModule : MarketingModule
    {
        private static readonly float[] Speeds = { 1f, 0.5f, 0.25f, 0.1f };
        private const float HudRefreshSeconds = 0.5f;

        private float _savedTimeScale = 1f;
        private bool _paused;
        private int _speedIndex;
        private float _hudRefresh;

        public override void Enter()
        {
            _savedTimeScale = Time.timeScale;
            _paused = false;
            _speedIndex = 0;
            GameplayInputBlocker.Block();
            HudVisibility.Hide();
            SetThirdPerson(true);
        }

        public override void Exit()
        {
            Time.timeScale = _savedTimeScale;
            GameplayInputBlocker.Restore();
            HudVisibility.Show();
            SetThirdPerson(false);
        }

        public override void Tick(Keyboard keyboard, Mouse mouse)
        {
            if (keyboard.hKey.wasPressedThisFrame)
            {
                if (HudVisibility.Hidden)
                    HudVisibility.Show();
                else
                    HudVisibility.Hide();
            }

            // UI that opened since (toasts, popups) gets hidden too
            if (HudVisibility.Hidden && (_hudRefresh -= Time.unscaledDeltaTime) <= 0f)
            {
                _hudRefresh = HudRefreshSeconds;
                HudVisibility.Hide();
            }

            if (keyboard.pKey.wasPressedThisFrame)
            {
                _paused = !_paused;
                ApplyTime();
            }

            if (keyboard.tKey.wasPressedThisFrame)
            {
                _speedIndex = (_speedIndex + 1) % Speeds.Length;
                ApplyTime();
                Mode.Toast($"Time {Speeds[_speedIndex]:0.##}x");
            }

            if (keyboard.bKey.wasPressedThisFrame)
                ToggleBody();
        }

        private void ApplyTime() => Time.timeScale = _paused ? 0f : _savedTimeScale * Speeds[_speedIndex];

        private static void SetThirdPerson(bool thirdPerson)
        {
            var player = MarketingHooks.Player;
            if (player == null)
                return;

            if (thirdPerson)
                player.OnMarketingEnter();
            else
                player.OnMarketingExit();
        }

        private void ToggleBody()
        {
            var player = MarketingHooks.Player;
            if (player == null)
            {
                Mode.Toast("No player registered in MarketingHooks.Player");
                return;
            }

            player.Hidden = !player.Hidden;
            Mode.Toast(player.Hidden ? "Your body hidden" : "Your body shown");
        }

        public override void Status(StringBuilder text)
        {
            if (_paused)
                text.Append(" · PAUSED");
            else if (_speedIndex > 0)
                text.Append($" · time {Speeds[_speedIndex]:0.##}x");
            if (!HudVisibility.Hidden)
                text.Append(" · HUD on");
            if (MarketingHooks.Player != null && MarketingHooks.Player.Hidden)
                text.Append(" · my body hidden");
        }

        public override void Help(StringBuilder text)
        {
            text.Append("<b>Scene</b>  H HUD · P pause · T time scale (1, ½, ¼, 0.1) · B hide/show my body");
        }
    }
}
