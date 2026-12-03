using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Spin.Rhythm
{
    // Both editor views display the gameplay scene's camera and UI in one render target.
    internal sealed class MapGameplayPreview : IDisposable
    {
        private readonly List<Camera> cameras = new List<Camera>();
        private readonly RawImage inlineImage, fullImage;
        private readonly AspectRatioFitter inlineFit;
        private readonly RhythmKeyboardInput input;
        private RenderTexture target;

        public RhythmSession Session { get; }

        public MapGameplayPreview(Scene scene, RawImage inlineImage, RawImage fullImage, AspectRatioFitter inlineFit)
        {
            this.inlineImage = inlineImage;
            this.fullImage = fullImage;
            this.inlineFit = inlineFit;
            GameObject[] roots = scene.GetRootGameObjects();
            foreach (GameObject root in roots)
            {
                if (Session == null) Session = root.GetComponentInChildren<RhythmSession>();
                if (input == null) input = root.GetComponentInChildren<RhythmKeyboardInput>();
                foreach (Camera camera in root.GetComponentsInChildren<Camera>())
                    if (camera.isActiveAndEnabled && camera.targetTexture == null) cameras.Add(camera);
            }
            if (Session == null || input == null)
                throw new InvalidOperationException("Gameplay preview needs the stage session and keyboard input.");
            if (cameras.Count == 0)
            {
                // A stage authored with only a screen-space canvas still needs a camera to capture it.
                var capture = new GameObject("Gameplay canvas capture", typeof(Camera));
                SceneManager.MoveGameObjectToScene(capture, scene);
                Camera camera = capture.GetComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.black;
                cameras.Add(camera);
            }

            Camera primary = cameras.Find(camera => camera.CompareTag("MainCamera")) ?? cameras[0];
            Session.SaveCompletion = false;
            input.enabled = false;
            input.EscapeHandledByEditor = true;
            bool hasListener = Array.Exists(UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None),
                listener => listener.enabled && listener.gameObject.scene != scene);
            foreach (GameObject root in roots)
            {
                foreach (GameplayStageFlow flow in root.GetComponentsInChildren<GameplayStageFlow>(true)) flow.enabled = false;
                foreach (EventSystem events in root.GetComponentsInChildren<EventSystem>(true)) events.enabled = false;
                foreach (BaseInputModule module in root.GetComponentsInChildren<BaseInputModule>(true)) module.enabled = false;
                foreach (BaseRaycaster raycaster in root.GetComponentsInChildren<BaseRaycaster>(true)) raycaster.enabled = false;
                foreach (AudioListener listener in root.GetComponentsInChildren<AudioListener>())
                {
                    if (hasListener) listener.enabled = false;
                    else if (listener.enabled) hasListener = true;
                }
                foreach (Canvas canvas in root.GetComponentsInChildren<Canvas>(true))
                {
                    if (!canvas.isRootCanvas || canvas.renderMode == RenderMode.WorldSpace) continue;
                    if (canvas.renderMode == RenderMode.ScreenSpaceOverlay || canvas.worldCamera == null)
                    {
                        canvas.renderMode = RenderMode.ScreenSpaceCamera;
                        canvas.worldCamera = primary;
                        canvas.planeDistance = Mathf.Lerp(primary.nearClipPlane, primary.farClipPlane, .001f);
                    }
                }
            }
            RefreshTarget();
        }

        public void SetInteractive(bool interactive) => input.enabled = interactive;

        public void RefreshTarget()
        {
            int width = Mathf.Max(1, Screen.width), height = Mathf.Max(1, Screen.height);
            if (target != null && target.width == width && target.height == height) return;
            RenderTexture old = target;
            target = new RenderTexture(width, height, 24) { name = "SPIN gameplay preview" };
            foreach (Camera camera in cameras) camera.targetTexture = target;
            inlineFit.aspectRatio = width / (float)height;
            inlineImage.texture = fullImage.texture = target;
            if (old != null) UnityEngine.Object.Destroy(old);
        }

        public void Dispose()
        {
            if (Session != null) Session.Pause();
            foreach (Camera camera in cameras)
                if (camera != null) camera.enabled = false;
            if (target != null) UnityEngine.Object.Destroy(target);
        }
    }
}
