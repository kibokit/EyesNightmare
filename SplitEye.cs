using System;
using System.Collections.Generic;
using UnityEngine;
using Env = global::Environment;
using UObj = UnityEngine.Object;

namespace Kibokit.Nightmare
{
    // Uses the original eye activation/charge/timer. Never invokes a second eye use.
    internal static class SplitEye
    {
        private static Camera primary, secondary;
        private static GameObject cameraObject;
        private static EyeRoomVisibility primaryVisibility, secondaryVisibility;
        private static Rect originalRect;
        private static float originalAspect;
        private static bool savedViewport, attempted;
        private static Transform sourceAnchor, secondAnchor, exactAnchor;
        private static int screenWidth, screenHeight, originalScreenWidth, originalScreenHeight;

        internal static void Tick(bool ready, Env scene, AIPath first, AIPath second)
        {
            bool viewing = ready && scene != null && first != null && second != null &&
                !Env.isDead && !Env.isWin && scene.cameraGirl != null &&
                scene.cameraGirl.activeInHierarchy && scene.cameraPlayer != null &&
                !scene.cameraPlayer.activeInHierarchy;
            if (!viewing) { Stop(); return; }
            if (attempted && secondary == null) return;
            try
            {
                if (!attempted) { attempted = true; Start(scene, first, second); }
                if (primary == null || secondary == null || sourceAnchor == null || secondAnchor == null)
                    throw new InvalidOperationException("Eye camera or monster lost during split view.");
                if (screenWidth != Screen.width || screenHeight != Screen.height) Layout();
                SyncPose();
                secondary.fieldOfView = primary.fieldOfView;
                secondary.orthographicSize = primary.orthographicSize;
                secondary.enabled = primary.enabled;
            }
            catch (Exception ex)
            {
                Stop(); attempted = true;
                Debug.LogError("[Nightmare] Split eye fallback to original camera: " + ex);
            }
        }

        private static void Start(Env scene, AIPath first, AIPath second)
        {
            primary = scene.cameraGirl.GetComponent<Camera>();
            if (primary == null) primary = scene.cameraGirl.GetComponentInChildren<Camera>();
            if (primary == null || !primary.enabled || primary.targetTexture != null)
                throw new InvalidOperationException("Original eye camera is unavailable or uses a render target.");
            // Prefer a matching cloned camera transform. If the original is external,
            // transfer its live pose relative to the monster roots instead.
            sourceAnchor = first.transform;
            secondAnchor = second.transform;
            exactAnchor = Counterpart(first.transform, second.transform, primary.transform);
            if (exactAnchor == null && first.model != null && second.model != null &&
                IsInside(first.model.transform, primary.transform))
            {
                sourceAnchor = first.model.transform;
                secondAnchor = second.model.transform;
            }
            originalRect = primary.rect;
            originalAspect = primary.aspect;
            originalScreenWidth = Screen.width; originalScreenHeight = Screen.height;
            savedViewport = true;
            cameraObject = new GameObject("Nightmare.SecondEyeCamera");
            cameraObject.SetActive(false);
            cameraObject.tag = "Untagged";
            secondary = cameraObject.AddComponent<Camera>();
            secondary.CopyFrom(primary);
            secondary.enabled = false;
            secondary.targetTexture = null;
            secondary.depth = primary.depth + 0.01f;
            if (secondary.clearFlags == CameraClearFlags.Depth || secondary.clearFlags == CameraClearFlags.Nothing)
                secondary.clearFlags = CameraClearFlags.SolidColor;
            // Camera.CopyFrom does not guarantee copying the replacement shader.
            ReplacementShader replacement = primary.GetComponent<ReplacementShader>();
            if (replacement != null && replacement.enabled && replacement.replacementShader != null)
                secondary.SetReplacementShader(replacement.replacementShader, "RenderType");
            CullingArea[] areas = GetAreas();
            primaryVisibility = primary.GetComponent<EyeRoomVisibility>();
            if (primaryVisibility == null) primaryVisibility = primary.gameObject.AddComponent<EyeRoomVisibility>();
            secondaryVisibility = cameraObject.AddComponent<EyeRoomVisibility>();
            primaryVisibility.Begin(areas);
            secondaryVisibility.Begin(areas);
            Layout();
            SyncPose();
            cameraObject.SetActive(true);
            secondary.enabled = primary.enabled;
            Debug.Log("[Nightmare] Split eye started (two views, one charge, original duration).");
        }

        private static CullingArea[] GetAreas()
        {
            List<CullingArea> areas = new List<CullingArea>();
            foreach (UObj obj in UObj.FindObjectsOfType(typeof(CullingArea)))
            {
                CullingArea area = obj as CullingArea;
                if (area != null) areas.Add(area);
            }
            return areas.ToArray();
        }

        private static bool IsInside(Transform root, Transform t)
        {
            while (t != null) { if (t == root) return true; t = t.parent; }
            return false;
        }

        private static Transform Counterpart(Transform root, Transform copy, Transform target)
        {
            if (root == null || copy == null || target == null || !IsInside(root, target)) return null;
            List<int> indices = new List<int>();
            Transform current = target;
            while (current != root)
            {
                Transform parent = current.parent;
                int index = -1;
                for (int i = 0; i < parent.childCount; i++) if (parent.GetChild(i) == current) { index = i; break; }
                if (index < 0) return null;
                indices.Add(index); current = parent;
            }
            for (int i = indices.Count - 1; i >= 0; i--)
            {
                if (indices[i] >= copy.childCount) return null;
                copy = copy.GetChild(indices[i]);
            }
            return copy.name == target.name ? copy : null;
        }

        private static void SyncPose()
        {
            // Transfer the live source pose between the two matching parent frames.
            // This preserves the original eye-camera offset even when it is animated.
            Transform from = sourceAnchor, to = secondAnchor;
            if (exactAnchor != null && primary.transform.parent != null && exactAnchor.parent != null &&
                primary.transform != sourceAnchor && exactAnchor != secondAnchor)
            {
                from = primary.transform.parent;
                to = exactAnchor.parent;
            }
            secondary.transform.position = to.TransformPoint(from.InverseTransformPoint(primary.transform.position));
            secondary.transform.rotation = to.rotation * Quaternion.Inverse(from.rotation) * primary.transform.rotation;
        }

        private static void Layout()
        {
            screenWidth = Screen.width; screenHeight = Screen.height;
            primary.rect = new Rect(originalRect.x, originalRect.y, originalRect.width * 0.5f, originalRect.height);
            secondary.rect = new Rect(originalRect.x + originalRect.width * 0.5f, originalRect.y, originalRect.width * 0.5f, originalRect.height);
            float aspect = (float)Mathf.Max(1, screenWidth) * originalRect.width * 0.5f /
                ((float)Mathf.Max(1, screenHeight) * Mathf.Max(0.001f, originalRect.height));
            primary.aspect = aspect; secondary.aspect = aspect;
        }

        internal static void Stop()
        {
            if (primaryVisibility != null) primaryVisibility.End();
            if (secondaryVisibility != null) secondaryVisibility.End();
            if (secondary != null) secondary.enabled = false;
            if (cameraObject != null) { cameraObject.SetActive(false); UObj.Destroy(cameraObject); }
            if (savedViewport && primary != null)
            {
                primary.rect = originalRect;
                if (Screen.width == originalScreenWidth && Screen.height == originalScreenHeight) primary.aspect = originalAspect;
                else primary.ResetAspect();
            }
            primary = null; secondary = null; cameraObject = null;
            primaryVisibility = null; secondaryVisibility = null;
            sourceAnchor = null; secondAnchor = null; exactAnchor = null;
            savedViewport = false; attempted = false;
        }
    }

    // Original CullingArea switches entire rooms globally using MainCamera triggers.
    // Temporarily reveal its hidden renderers for each eye render, then restore their
    // exact disabled state; do not change area.isVisible or add a second MainCamera.
    public sealed class EyeRoomVisibility : MonoBehaviour
    {
        private CullingArea[] areas;
        private readonly List<Renderer> restored = new List<Renderer>();
        internal void Begin(CullingArea[] value) { areas = value; enabled = true; }
        internal void End() { Restore(); areas = null; enabled = false; }
        private void OnPreCull()
        {
            Restore();
            if (areas == null) return;
            foreach (CullingArea area in areas)
            {
                if (area == null || area.isVisible || area.renderersInBounds == null) continue;
                foreach (Renderer renderer in area.renderersInBounds)
                {
                    if (renderer == null || renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
                    renderer.enabled = true;
                    restored.Add(renderer);
                }
            }
        }
        private void Restore()
        {
            foreach (Renderer renderer in restored) if (renderer != null) renderer.enabled = false;
            restored.Clear();
        }
        private void OnPostRender() { Restore(); }
        private void OnDisable() { Restore(); }
        private void OnDestroy() { Restore(); }
    }
}
