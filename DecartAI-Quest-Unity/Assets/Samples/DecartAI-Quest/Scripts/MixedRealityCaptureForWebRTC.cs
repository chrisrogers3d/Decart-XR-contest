// Copyright (c) Your Company

using UnityEngine;

namespace CRogers
{

    /// <summary>
    /// Captures the mixed reality view (passthrough + rendered content) to a RenderTexture
    /// that can be sent to WebRTC instead of the raw camera feed.
    /// </summary>
    public class MixedRealityCaptureForWebRTC : MonoBehaviour
    {
        [Header("Capture Settings")] [SerializeField, Tooltip("Resolution of the captured mixed reality view")]
        public Vector2Int CaptureResolution = new Vector2Int(1920, 1080);

        [SerializeField, Tooltip("Target frame rate for capture (0 = no limit)")]
        public int TargetFrameRate = 30;

        [SerializeField, Tooltip("The camera that renders the mixed reality view. If null, will use Camera.main")]
        public Camera SourceCamera;

        [Header("Output")] [SerializeField, Tooltip("Enable to automatically create and use a RenderTexture")]
        public bool AutoCreateRenderTexture = true;

        /// <summary>
        /// The RenderTexture containing the mixed reality view (passthrough + virtual content)
        /// Send this to your WebRTC server instead of WebCamTexture
        /// </summary>
        public RenderTexture MixedRealityTexture { get; private set; }

        /// <summary>
        /// Texture2D that can be used if WebRTC requires Texture2D instead of RenderTexture
        /// </summary>
        public Texture2D MixedRealityTexture2D { get; private set; }

        private Camera m_captureCamera;
        private float m_lastCaptureTime;
        private float m_captureInterval;

        private void Awake()
        {
            if (TargetFrameRate > 0)
            {
                m_captureInterval = 1f / TargetFrameRate;
            }
        }

        private void OnEnable()
        {
            InitializeCapture();
        }

        private void OnDisable()
        {
            CleanupCapture();
        }

        private void LateUpdate()
        {
            // If frame rate limiting is enabled, only capture at specified intervals
            if (TargetFrameRate > 0)
            {
                if (Time.time - m_lastCaptureTime < m_captureInterval)
                {
                    return;
                }

                m_lastCaptureTime = Time.time;
            }

            CaptureFrame();
        }

        private void InitializeCapture()
        {
            // Find or assign the source camera
            if (SourceCamera == null)
            {
                SourceCamera = Camera.main;
                if (SourceCamera == null)
                {
                    Debug.LogError("MixedRealityCaptureForWebRTC: No camera found! Please assign a SourceCamera.");
                    enabled = false;
                    return;
                }
            }

            // Create RenderTexture if auto-create is enabled
            if (AutoCreateRenderTexture && MixedRealityTexture == null)
            {
                MixedRealityTexture = new RenderTexture(
                    CaptureResolution.x,
                    CaptureResolution.y,
                    24, // depth buffer bits
                    RenderTextureFormat.ARGB32
                );
                MixedRealityTexture.name = "MixedRealityCapture";
                MixedRealityTexture.Create();

                Debug.Log(
                    $"MixedRealityCaptureForWebRTC: Created RenderTexture at {CaptureResolution.x}x{CaptureResolution.y}");
            }

            // Create Texture2D for ReadPixels if needed
            if (MixedRealityTexture2D == null)
            {
                MixedRealityTexture2D = new Texture2D(
                    CaptureResolution.x,
                    CaptureResolution.y,
                    TextureFormat.RGB24,
                    false
                );
            }
        }

        private void CaptureFrame()
        {
            if (MixedRealityTexture == null || SourceCamera == null)
            {
                return;
            }

            // Store the original target texture
            RenderTexture originalTarget = SourceCamera.targetTexture;

            // Render to our capture texture
            SourceCamera.targetTexture = MixedRealityTexture;
            SourceCamera.Render();

            // Restore original target
            SourceCamera.targetTexture = originalTarget;
        }

        /// <summary>
        /// Reads the current mixed reality frame into Texture2D format.
        /// Call this if your WebRTC implementation needs Texture2D instead of RenderTexture.
        /// </summary>
        public Texture2D GetCurrentFrameAsTexture2D()
        {
            if (MixedRealityTexture == null || MixedRealityTexture2D == null)
            {
                return null;
            }

            RenderTexture.active = MixedRealityTexture;
            MixedRealityTexture2D.ReadPixels(new Rect(0, 0, CaptureResolution.x, CaptureResolution.y), 0, 0);
            MixedRealityTexture2D.Apply();
            RenderTexture.active = null;

            return MixedRealityTexture2D;
        }

        /// <summary>
        /// Gets the raw pixel data from the current frame.
        /// Useful for WebRTC implementations that need byte arrays.
        /// </summary>
        public byte[] GetCurrentFrameBytes(bool encodeAsJPG = false)
        {
            Texture2D tex = GetCurrentFrameAsTexture2D();
            if (tex == null)
            {
                return null;
            }

            return encodeAsJPG ? tex.EncodeToJPG() : tex.GetRawTextureData();
        }

        private void CleanupCapture()
        {
            if (MixedRealityTexture != null && AutoCreateRenderTexture)
            {
                MixedRealityTexture.Release();
                Destroy(MixedRealityTexture);
                MixedRealityTexture = null;
            }

            if (MixedRealityTexture2D != null)
            {
                Destroy(MixedRealityTexture2D);
                MixedRealityTexture2D = null;
            }
        }

        private void OnDestroy()
        {
            CleanupCapture();
        }
    }
}