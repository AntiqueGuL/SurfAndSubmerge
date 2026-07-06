using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SurfAndSubmerge.Editor
{
    /// <summary>
    /// Makes every canvas in the open scene scale properly across phone and tablet screens:
    /// CanvasScaler → Scale With Screen Size, 1080×1920 reference, match 0.5 (balances wide
    /// and tall aspect ratios). Idempotent. Notch/safe-area handling is a layout decision, so
    /// it stays manual: add the SafeAreaFitter component to a full-screen panel under each
    /// canvas and parent screen content to it.
    /// </summary>
    public static class UiSetup
    {
        private static readonly Vector2 ReferenceResolution = new(1080f, 1920f);

        [MenuItem("Surf & Submerge/Setup/UI scaling (canvas scalers)")]
        private static void Setup() => Run();

        internal static void Run()
        {
            int changed = 0;

            foreach (var canvas in Object.FindObjectsByType<Canvas>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!canvas.isRootCanvas || canvas.renderMode == RenderMode.WorldSpace)
                    continue;

                var scaler = canvas.GetComponent<CanvasScaler>();
                if (scaler == null)
                    scaler = Undo.AddComponent<CanvasScaler>(canvas.gameObject);

                bool dirty = scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize ||
                             scaler.referenceResolution != ReferenceResolution ||
                             scaler.screenMatchMode != CanvasScaler.ScreenMatchMode.MatchWidthOrHeight ||
                             !Mathf.Approximately(scaler.matchWidthOrHeight, 0.5f);
                if (!dirty)
                    continue;

                Undo.RecordObject(scaler, "Configure CanvasScaler");
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = ReferenceResolution;
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
                EditorUtility.SetDirty(scaler);
                EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
                changed++;
            }

            Debug.Log($"[UiSetup] CanvasScaler configured on {changed} canvas(es) " +
                      "(ScaleWithScreenSize 1080×1920, match 0.5). " +
                      "Manual step: add SafeAreaFitter to a full-screen panel under each canvas for notch safety.");
        }
    }
}
