using UnityEngine;

namespace Platformer.Player
{
    /// <summary>
    /// Minimal on-screen debug readout: active state, speeds and the control
    /// scheme. Uses IMGUI so it needs no canvas setup. Toggle with F1.
    /// </summary>
    public class MovementHUD : MonoBehaviour
    {
        public PlayerController player;
        private bool _show = false;
        private GUIStyle _style;

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1)) _show = !_show;
        }

        private void OnGUI()
        {
            if (!_show || player == null || player.StateMachine == null) return;

            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 16, richText = true };

            GUILayout.BeginArea(new Rect(12, 12, 360, 320), GUI.skin.box);
            GUILayout.Label($"<b>State:</b> {player.StateMachine.Current?.Name}", _style);
            GUILayout.Label($"<b>Planar speed:</b> {player.PlanarSpeed:0.0}", _style);
            GUILayout.Label($"<b>Vertical:</b> {player.VerticalVelocity:0.0}", _style);
            GUILayout.Label($"<b>Grounded:</b> {player.Motor.IsGrounded}  " +
                            $"<b>Chain:</b> {player.JumpChainStep}", _style);
            GUILayout.Space(6);
            GUILayout.Label("<b>Controls</b>", _style);
            GUILayout.Label("Move: WASD / arrows   Look: RMB drag", _style);
            GUILayout.Label("Jump: Space (hold = higher)", _style);
            GUILayout.Label("Crouch / Ground Pound: Ctrl", _style);
            GUILayout.Label("Slide (ground) / Dive (air): Shift", _style);
            GUILayout.Label("Grab / Throw: E", _style);
            GUILayout.Label("Toggle HUD: F1", _style);
            GUILayout.EndArea();
        }
    }
}
