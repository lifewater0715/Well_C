using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using WellC.Core;
namespace WellC.Unity
{
    public sealed class GridInput : MonoBehaviour
    {
        private readonly List<RaycastResult> uiHits = new List<RaycastResult>();
        private bool tracking, beganWorld;
        private Vector2 pressPosition;
        private Vector2Int queued;
        private float expires, nextRepeat;
        private void Update()
        {
            var session = GetComponent<GameSession>();
            if (session == null || session.Game == null) return;
            var touch = Touchscreen.current;
            if (touch != null && (touch.primaryTouch.press.isPressed || touch.primaryTouch.press.wasReleasedThisFrame))
            {
                HandlePointer(touch.primaryTouch.position.ReadValue(), touch.primaryTouch.press.wasPressedThisFrame, touch.primaryTouch.press.wasReleasedThisFrame); return;
            }
            var mouse = Mouse.current;
            if (mouse != null) HandlePointer(mouse.position.ReadValue(), mouse.leftButton.wasPressedThisFrame, mouse.leftButton.wasReleasedThisFrame);
        }
        private void HandlePointer(Vector2 position, bool pressed, bool released)
        {
            var session = GetComponent<GameSession>();
            float scale, width, height; HudLayout.Layout(out scale, out width, out height);
            Vector2 p = new Vector2(position.x / scale, (Screen.height - position.y) / scale);
            bool terminal = session.Game.Status != GameStatus.Playing;
            if (pressed)
            {
                tracking = true; pressPosition = position;
                beganWorld = !HudLayout.BlocksWorld(p, width, height, terminal) && !HitsUi(position);
            }
            if (!released || !tracking) return;
            tracking = false;
            if (!beganWorld || HudLayout.BlocksWorld(p, width, height, terminal) || HitsUi(position)) return;
            Vector2 delta = position - pressPosition;
            Vector2Int direction = Vector2Int.up;
            if (delta.magnitude >= 28 * scale)
            {
                if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                { direction = Vector2Int.left; if (delta.x > 0) direction = Vector2Int.right; }
                else { direction = Vector2Int.down; if (delta.y > 0) direction = Vector2Int.up; }
            }
            QueueMove(direction);
        }
        private bool HitsUi(Vector2 position)
        {
            if (EventSystem.current == null) return false;
            uiHits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, uiHits);
            return uiHits.Count > 0;
        }
        public void QueueMove(Vector2Int direction) { queued = direction; expires = Time.unscaledTime + .2f; }
        public Vector2Int ReadDirection()
        {
            Keyboard k = Keyboard.current;
            if (k != null)
            {
                Vector2Int d = Vector2Int.zero; bool pressed = false;
                if (k.wKey.isPressed || k.upArrowKey.isPressed) { d = Vector2Int.up; pressed = k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame; }
                else if (k.sKey.isPressed || k.downArrowKey.isPressed) { d = Vector2Int.down; pressed = k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame; }
                else if (k.aKey.isPressed || k.leftArrowKey.isPressed) { d = Vector2Int.left; pressed = k.aKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame; }
                else if (k.dKey.isPressed || k.rightArrowKey.isPressed) { d = Vector2Int.right; pressed = k.dKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame; }
                if (d != Vector2Int.zero && (pressed || Time.unscaledTime >= nextRepeat)) { QueueMove(d); nextRepeat = Time.unscaledTime + .16f; }
            }
            if (Time.unscaledTime > expires) queued = Vector2Int.zero;
            return queued;
        }
        public void ConsumeMove() { queued = Vector2Int.zero; }
        public void ResetInput() { queued = Vector2Int.zero; nextRepeat = 0; tracking = false; beganWorld = false; }
    }
}
