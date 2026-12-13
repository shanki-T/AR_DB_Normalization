using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace NormAR.AR
{
    /// <summary>
    /// Supports touch-drag Y-axis rotation, pinch-to-scale (0.4x - 2.0x),
    /// and tap-to-inspect object labels on the placed AR stage.
    /// </summary>
    public class ARModelInteraction : MonoBehaviour
    {
        [SerializeField] private float rotationSpeed = 0.25f;
        [SerializeField] private float minScale = 0.4f;
        [SerializeField] private float maxScale = 2.0f;

        public System.Action<string> OnObjectInspected;

        private float _prevPinchDist;
        private bool _isPinching;

        private void Update()
        {
            if (!gameObject.activeInHierarchy) return;

            HandleTouchInput();
            HandleEditorMouseRotate();
        }

        private void HandleTouchInput()
        {
            var ts = Touchscreen.current;
            if (ts == null) return;

            var t0 = ts.touches[0];
            var t1 = ts.touches[1];

            if (t0.press.isPressed && t1.press.isPressed)
            {
                if (IsPointerOverUI(t0.touchId.ReadValue()) || IsPointerOverUI(t1.touchId.ReadValue()))
                {
                    _isPinching = false;
                    return;
                }
                float dist = Vector2.Distance(t0.position.ReadValue(), t1.position.ReadValue());
                if (!_isPinching)
                {
                    _prevPinchDist = dist;
                    _isPinching = true;
                }
                else if (Mathf.Abs(dist - _prevPinchDist) > 1f)
                {
                    float factor = dist / Mathf.Max(1f, _prevPinchDist);
                    float nextScale = Mathf.Clamp(transform.localScale.x * factor, minScale, maxScale);
                    transform.localScale = Vector3.one * nextScale;
                    _prevPinchDist = dist;
                }
                return;
            }

            _isPinching = false;

            if (IsPointerOverUI(t0.touchId.ReadValue())) return;

            if (t0.press.isPressed && t0.delta.ReadValue().sqrMagnitude > 1f)
            {
                float deltaX = t0.delta.ReadValue().x;
                transform.Rotate(Vector3.up, -deltaX * rotationSpeed, Space.World);
            }
            else if (t0.press.wasPressedThisFrame)
            {
                TryInspectAtScreenPos(t0.position.ReadValue());
            }
        }

        private void HandleEditorMouseRotate()
        {
            if (Mouse.current == null || IsPointerOverUI(-1)) return;

            if (Mouse.current.rightButton.isPressed)
            {
                float deltaX = Mouse.current.delta.ReadValue().x;
                transform.Rotate(Vector3.up, -deltaX * rotationSpeed, Space.World);
            }
            else if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                TryInspectAtScreenPos(Mouse.current.position.ReadValue());
            }
        }

        private static bool IsPointerOverUI(int pointerId)
        {
            if (EventSystem.current == null) return false;
            return pointerId >= 0
                ? EventSystem.current.IsPointerOverGameObject(pointerId)
                : EventSystem.current.IsPointerOverGameObject();
        }

        private void TryInspectAtScreenPos(Vector2 screenPos)
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            Ray ray = cam.ScreenPointToRay(screenPos);
            if (Physics.Raycast(ray, out RaycastHit hit, 10f))
            {
                OnObjectInspected?.Invoke($"Inspected: {hit.collider.gameObject.name.Replace("_", " ")}");
            }
        }
    }
}
