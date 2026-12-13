using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace NormAR.AR
{
    /// <summary>
    /// Handles ARCore surface (plane) detection, tap-to-place anchor,
    /// tracking-loss feedback, and placement reset.
    /// </summary>
    public class ARPlanePlacement : MonoBehaviour
    {
        [Header("AR References")]
        [SerializeField] private ARRaycastManager raycastManager;
        [SerializeField] private ARPlaneManager planeManager;

        [Header("Stage Anchor")]
        [SerializeField] private Transform arStageRoot;
        [SerializeField] private bool autoPlaceInEditor = true;

        public bool IsPlaced { get; private set; }
        public System.Action<string> OnStatusChanged;

        private readonly List<ARRaycastHit> _hits = new List<ARRaycastHit>();
        private bool _editorAutoPlaced;

        private void OnEnable()
        {
            ARSession.stateChanged += HandleARSessionStateChanged;
        }

        private void OnDisable()
        {
            ARSession.stateChanged -= HandleARSessionStateChanged;
        }

        private void Update()
        {
            if (IsPlaced || arStageRoot == null)
            {
                return;
            }

            if (Application.isEditor && autoPlaceInEditor && !_editorAutoPlaced && Time.timeSinceLevelLoad > 0.3f)
            {
                _editorAutoPlaced = true;
                TryPlaceOnCenterOrFirstPlane(fallbackInFrontOfCamera: true);
                return;
            }

            if (raycastManager == null) return;

            if (!TryGetTapPosition(out Vector2 screenPos))
            {
                if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
                {
                    TryPlaceOnCenterOrFirstPlane(fallbackInFrontOfCamera: Application.isEditor);
                }
                return;
            }

            if (raycastManager.Raycast(screenPos, _hits, TrackableType.PlaneWithinPolygon))
            {
                Pose hitPose = _hits[0].pose;
                PlaceAtPose(new Pose(hitPose.position, GetFacingCameraRotation(hitPose.position, hitPose.rotation)));
            }
        }

        private Quaternion GetFacingCameraRotation(Vector3 targetPos, Quaternion fallback)
        {
            Camera cam = Camera.main;
            if (cam == null) return fallback;
            Vector3 toCamera = Vector3.ProjectOnPlane(cam.transform.position - targetPos, Vector3.up);
            if (toCamera.sqrMagnitude < 0.001f)
            {
                toCamera = -Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up);
            }
            return toCamera.sqrMagnitude > 0.001f ? Quaternion.LookRotation(toCamera.normalized, Vector3.up) : fallback;
        }

        private void TryPlaceOnCenterOrFirstPlane(bool fallbackInFrontOfCamera)
        {
            Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            if (raycastManager != null && raycastManager.Raycast(center, _hits, TrackableType.PlaneWithinPolygon))
            {
                Pose hitPose = _hits[0].pose;
                Camera c = Camera.main;
                Vector3 f = c != null ? Vector3.ProjectOnPlane(c.transform.forward, Vector3.up) : Vector3.forward;
                if (f.sqrMagnitude < 0.001f) f = Vector3.forward;
                PlaceAtPose(new Pose(hitPose.position, Quaternion.LookRotation(-f.normalized, Vector3.up)));
                return;
            }

            Camera cam = Camera.main;
            Vector3 fwd = cam != null ? Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up) : Vector3.forward;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            fwd.Normalize();
            Quaternion faceCam = Quaternion.LookRotation(-fwd, Vector3.up);

            if (planeManager != null)
            {
                foreach (var plane in planeManager.trackables)
                {
                    if (cam != null)
                    {
                        Vector3 pos = cam.transform.position + fwd * 0.85f;
                        pos.y = Mathf.Clamp(plane.center.y, cam.transform.position.y - 0.45f, cam.transform.position.y - 0.15f);
                        PlaceAtPose(new Pose(pos, faceCam));
                    }
                    else
                    {
                        PlaceAtPose(new Pose(plane.center, Quaternion.identity));
                    }
                    return;
                }
            }

            if (fallbackInFrontOfCamera && cam != null)
            {
                Vector3 pos = cam.transform.position + fwd * 0.85f + Vector3.down * 0.25f;
                PlaceAtPose(new Pose(pos, faceCam));
                return;
            }

            OnStatusChanged?.Invoke("Still scanning—hold Right-Click + move mouse slightly, then press Space.");
        }

        private void PlaceAtPose(Pose hitPose)
        {
            arStageRoot.position = hitPose.position;
            arStageRoot.rotation = hitPose.rotation;
            arStageRoot.gameObject.SetActive(true);
            IsPlaced = true;

            SetPlanesVisible(false);
            OnStatusChanged?.Invoke("Table placed! Walk around or use Next Step.");
        }

        /// <summary>
        /// Allows the learner to reposition the 3D database stage on a new surface.
        /// </summary>
        public void ResetPlacement()
        {
            IsPlaced = false;
            if (arStageRoot != null)
            {
                arStageRoot.gameObject.SetActive(false);
            }
            SetPlanesVisible(true);
            OnStatusChanged?.Invoke("Point camera at a well-lit desk and tap to place.");
        }

        private void SetPlanesVisible(bool visible)
        {
            if (planeManager == null) return;
            foreach (var plane in planeManager.trackables)
            {
                plane.gameObject.SetActive(visible);
            }
            planeManager.enabled = visible;
        }

        private void HandleARSessionStateChanged(ARSessionStateChangedEventArgs args)
        {
            if (args.state == ARSessionState.SessionTracking)
            {
                if (!IsPlaced)
                {
                    OnStatusChanged?.Invoke("Move phone slowly over a textured desk, then tap.");
                }
            }
            else if (args.state == ARSessionState.Ready || args.state == ARSessionState.Installing)
            {
                OnStatusChanged?.Invoke("Initializing ARCore...");
            }
            else if (args.state == ARSessionState.Unsupported)
            {
                OnStatusChanged?.Invoke("ARCore is not supported on this device.");
            }
        }

        private static bool TryGetTapPosition(out Vector2 pos)
        {
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                var touch = Touchscreen.current.primaryTouch;
                if (IsPointerOverUI(touch.touchId.ReadValue()))
                {
                    pos = default;
                    return false;
                }
                pos = touch.position.ReadValue();
                return true;
            }

            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                if (IsPointerOverUI(-1))
                {
                    pos = default;
                    return false;
                }
                pos = Mouse.current.position.ReadValue();
                return true;
            }

            pos = default;
            return false;
        }

        private static bool IsPointerOverUI(int pointerId)
        {
            if (EventSystem.current == null) return false;
            return pointerId >= 0
                ? EventSystem.current.IsPointerOverGameObject(pointerId)
                : EventSystem.current.IsPointerOverGameObject();
        }
    }
}
