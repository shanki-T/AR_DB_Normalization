using System.Collections.Generic;
using UnityEngine;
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

        public bool IsPlaced { get; private set; }
        public System.Action<string> OnStatusChanged;

        private readonly List<ARRaycastHit> _hits = new List<ARRaycastHit>();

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
            if (IsPlaced || raycastManager == null || arStageRoot == null)
            {
                return;
            }

            if (!TryGetTapPosition(out Vector2 screenPos))
            {
                return;
            }

            if (raycastManager.Raycast(screenPos, _hits, TrackableType.PlaneWithinPolygon))
            {
                Pose hitPose = _hits[0].pose;
                arStageRoot.position = hitPose.position;
                arStageRoot.rotation = hitPose.rotation;
                arStageRoot.gameObject.SetActive(true);
                IsPlaced = true;

                SetPlanesVisible(false);
                OnStatusChanged?.Invoke("Table placed! Walk around or use Next Step.");
            }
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
                pos = Touchscreen.current.primaryTouch.position.ReadValue();
                return true;
            }

            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                pos = Mouse.current.position.ReadValue();
                return true;
            }

            pos = default;
            return false;
        }
    }
}
