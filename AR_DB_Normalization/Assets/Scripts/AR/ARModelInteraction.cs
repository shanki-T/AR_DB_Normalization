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
        private bool _editorLeftDragging;
        private Vector2 _editorDragStartPos;
        private float _editorDragDist;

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
            if (Mouse.current != null)
            {
                var left = Mouse.current.leftButton;

                if (left.wasPressedThisFrame && !IsPointerOverUI(-1))
                {
                    _editorLeftDragging = true;
                    _editorDragStartPos = Mouse.current.position.ReadValue();
                    _editorDragDist = 0f;
                }

                if (_editorLeftDragging && left.isPressed)
                {
                    Vector2 delta = Mouse.current.delta.ReadValue();
                    _editorDragDist += delta.magnitude;
                    if (_editorDragDist > 4f)
                    {
                        if (Keyboard.current != null && Keyboard.current.shiftKey.isPressed)
                        {
                            // Shift + Left-Drag moves the 3D table horizontally
                            Camera cam = Camera.main;
                            if (cam != null)
                            {
                                Vector3 right = Vector3.ProjectOnPlane(cam.transform.right, Vector3.up).normalized;
                                Vector3 fwd = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
                                transform.position += (right * delta.x + fwd * delta.y) * 0.002f;
                            }
                        }
                        else
                        {
                            // Left-Drag rotates the 3D table
                            transform.Rotate(Vector3.up, -delta.x * rotationSpeed, Space.World);
                        }
                    }
                }

                if (_editorLeftDragging && left.wasReleasedThisFrame)
                {
                    if (_editorDragDist <= 6f && !IsPointerOverUI(-1))
                    {
                        TryInspectAtScreenPos(Mouse.current.position.ReadValue());
                    }
                    _editorLeftDragging = false;
                }

                float scrollY = Mouse.current.scroll.ReadValue().y;
                if (Mathf.Abs(scrollY) > 0.01f && !IsPointerOverUI(-1))
                {
                    float nextScale = Mathf.Clamp(transform.localScale.x * (1f + scrollY * 0.001f), minScale, maxScale);
                    transform.localScale = Vector3.one * nextScale;
                }
            }

            if (Keyboard.current != null)
            {
                float yaw = 0f;
                if (Keyboard.current.leftArrowKey.isPressed) yaw += 90f * Time.deltaTime;
                if (Keyboard.current.rightArrowKey.isPressed) yaw -= 90f * Time.deltaTime;
                if (Mathf.Abs(yaw) > 0.001f)
                {
                    transform.Rotate(Vector3.up, yaw, Space.World);
                }

                float scaleDelta = 0f;
                if (Keyboard.current.upArrowKey.isPressed) scaleDelta += 0.8f * Time.deltaTime;
                if (Keyboard.current.downArrowKey.isPressed) scaleDelta -= 0.8f * Time.deltaTime;
                if (Mathf.Abs(scaleDelta) > 0.001f)
                {
                    float nextScale = Mathf.Clamp(transform.localScale.x + scaleDelta, minScale, maxScale);
                    transform.localScale = Vector3.one * nextScale;
                }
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
