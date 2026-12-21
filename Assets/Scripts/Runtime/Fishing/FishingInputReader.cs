using UnityEngine;
using UnityEngine.EventSystems;

namespace NightCast.Runtime.Fishing
{
    /// <summary>
    /// Instantanea de controles por frame (100% Legacy UnityEngine.Input segun AGENTS.md).
    /// Soporta controles de teclado/raton y entradas virtuales desde botones del HUD (trackpad/tactil).
    /// </summary>
    public readonly struct FishingInputFrame
    {
        public readonly float BrakeDelta;
        public readonly bool CutLinePressed;
        public readonly bool CutLineConfirmPressed;
        public readonly float HorizontalAxis;
        public readonly bool PrimaryHeld;
        public readonly bool PrimaryClicked;
        public readonly bool PrimaryReleased;
        public readonly bool JerkPressed;
        public readonly bool HookPressed;
        public readonly bool MouseWhipHook;
        public readonly bool PausePressed;

        public FishingInputFrame(
            float brakeDelta,
            bool cutLinePressed,
            bool cutLineConfirmPressed,
            float horizontalAxis,
            bool primaryHeld,
            bool primaryClicked,
            bool primaryReleased,
            bool jerkPressed,
            bool hookPressed,
            bool mouseWhipHook,
            bool pausePressed)
        {
            BrakeDelta = brakeDelta;
            CutLinePressed = cutLinePressed;
            CutLineConfirmPressed = cutLineConfirmPressed;
            HorizontalAxis = horizontalAxis;
            PrimaryHeld = primaryHeld;
            PrimaryClicked = primaryClicked;
            PrimaryReleased = primaryReleased;
            JerkPressed = jerkPressed;
            HookPressed = hookPressed;
            MouseWhipHook = mouseWhipHook;
            PausePressed = pausePressed;
        }
    }

    public sealed class FishingInputReader
    {
        private float _lastMouseY;
        private float _queuedBrakeDelta;
        private float _virtualHorizontal;
        private bool _suppressNextFrame;

        public void ResetMouseTrack()
        {
            _lastMouseY = Input.mousePosition.y;
        }

        public void SuppressNextFrame()
        {
            _suppressNextFrame = true;
            _queuedBrakeDelta = 0f;
            _virtualHorizontal = 0f;
            ResetMouseTrack();
        }

        public void QueueBrakeStep(float direction)
        {
            _queuedBrakeDelta += direction;
        }

        public void SetVirtualHorizontal(float axis)
        {
            _virtualHorizontal = Mathf.Clamp(axis, -1f, 1f);
        }

        public FishingInputFrame ReadFrame()
        {
            if (_suppressNextFrame)
            {
                _suppressNextFrame = false;
                _lastMouseY = Input.mousePosition.y;
                return new FishingInputFrame(0f, false, false, 0f, false, false, false, false, false, false, false);
            }

            float scroll = Input.mouseScrollDelta.y;
            if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) scroll = 1f;
            if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) scroll = -1f;
            if (_queuedBrakeDelta != 0f)
            {
                scroll = _queuedBrakeDelta;
                _queuedBrakeDelta = 0f;
            }

            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            bool primaryHeld = Input.GetMouseButton(0) && !overUI;
            bool primaryClicked = Input.GetMouseButtonDown(0) && !overUI;
            bool primaryReleased = Input.GetMouseButtonUp(0);

            float mouseDeltaY = Input.mousePosition.y - _lastMouseY;
            _lastMouseY = Input.mousePosition.y;
            bool mouseWhip = Input.GetMouseButton(0) && !overUI && mouseDeltaY > 42f;

            float horiz = Input.GetAxisRaw("Horizontal");
            if (Mathf.Abs(_virtualHorizontal) > 0.01f)
            {
                horiz = _virtualHorizontal;
            }

            return new FishingInputFrame(
                brakeDelta: scroll,
                cutLinePressed: Input.GetMouseButtonDown(1),
                cutLineConfirmPressed: Input.GetKeyDown(KeyCode.C),
                horizontalAxis: horiz,
                primaryHeld: primaryHeld,
                primaryClicked: primaryClicked,
                primaryReleased: primaryReleased,
                jerkPressed: Input.GetKeyDown(KeyCode.E),
                hookPressed: Input.GetKeyDown(KeyCode.Space),
                mouseWhipHook: mouseWhip,
                pausePressed: Input.GetKeyDown(KeyCode.Escape));
        }
    }
}
