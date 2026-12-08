using UnityEngine;
using UnityEngine.EventSystems;

namespace NightCast.Runtime.Fishing
{
    /// <summary>
    /// Instantanea de controles por frame (100% Legacy UnityEngine.Input segun AGENTS.md).
    /// </summary>
    public readonly struct FishingInputFrame
    {
        public readonly float BrakeDelta;
        public readonly bool CutLinePressed;
        public readonly float HorizontalAxis;
        public readonly bool PrimaryHeld;
        public readonly bool PrimaryReleased;
        public readonly bool JerkPressed;
        public readonly bool HookPressed;
        public readonly bool MouseWhipHook;

        public FishingInputFrame(
            float brakeDelta,
            bool cutLinePressed,
            float horizontalAxis,
            bool primaryHeld,
            bool primaryReleased,
            bool jerkPressed,
            bool hookPressed,
            bool mouseWhipHook)
        {
            BrakeDelta = brakeDelta;
            CutLinePressed = cutLinePressed;
            HorizontalAxis = horizontalAxis;
            PrimaryHeld = primaryHeld;
            PrimaryReleased = primaryReleased;
            JerkPressed = jerkPressed;
            HookPressed = hookPressed;
            MouseWhipHook = mouseWhipHook;
        }
    }

    public sealed class FishingInputReader
    {
        private float _lastMouseY;

        public void ResetMouseTrack()
        {
            _lastMouseY = Input.mousePosition.y;
        }

        public FishingInputFrame ReadFrame()
        {
            float scroll = Input.mouseScrollDelta.y;
            if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) scroll = 1f;
            if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) scroll = -1f;

            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            bool primaryHeld = Input.GetMouseButton(0) && !overUI;
            bool primaryReleased = Input.GetMouseButtonUp(0);

            float mouseDeltaY = Input.mousePosition.y - _lastMouseY;
            _lastMouseY = Input.mousePosition.y;
            bool mouseWhip = Input.GetMouseButton(0) && mouseDeltaY > 42f;

            return new FishingInputFrame(
                brakeDelta: scroll,
                cutLinePressed: Input.GetMouseButtonDown(1),
                horizontalAxis: Input.GetAxisRaw("Horizontal"),
                primaryHeld: primaryHeld,
                primaryReleased: primaryReleased,
                jerkPressed: Input.GetKeyDown(KeyCode.E),
                hookPressed: Input.GetKeyDown(KeyCode.Space),
                mouseWhipHook: mouseWhip);
        }
    }
}
