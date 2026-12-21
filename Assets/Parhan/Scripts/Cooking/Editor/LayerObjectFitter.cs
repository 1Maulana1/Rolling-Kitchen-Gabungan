using System.IO;
using UnityEditor;
using UnityEngine;

namespace RollingKitchenParhan.Cooking.Editor
{
    /// <summary>
    /// The kitchen props are full-frame 426x240 layers, so their pivot is the frame
    /// centre, not the object. This tool moves a root object onto the visible pixels
    /// of its child sprite (the sprite stays exactly where it was) and sizes its
    /// BoxCollider2D to them. Run it again whenever Art changes a layer PNG.
    /// Menu: Tools/Rolling Kitchen/Fit Selected To Visible Pixels.
    /// </summary>
    public static class LayerObjectFitter
    {
        [MenuItem("Tools/Rolling Kitchen (Parhan)/Fit Selected To Visible Pixels")]
        private static void FitSelected()
        {
            foreach (var go in Selection.gameObjects)
                if (!Fit(go.transform, 2)) Debug.LogWarning($"[LayerObjectFitter] Could not fit '{go.name}' (needs a child SpriteRenderer and a readable PNG).", go);
        }

        [MenuItem("Tools/Rolling Kitchen (Parhan)/Fit Selected To Visible Pixels", true)]
        private static bool FitSelectedValidate() => Selection.gameObjects.Length > 0;

        /// <summary>Returns false if the sprite or its PNG could not be read.</summary>
        public static bool Fit(Transform root, int paddingPixels)
        {
            var sr = root.GetComponentInChildren<SpriteRenderer>();
            if (sr == null || sr.transform == root || sr.sprite == null) return false;
            if (!TryGetOpaqueRect(sr.sprite, out RectInt px)) return false;

            Sprite sprite = sr.sprite;
            float ppu = sprite.pixelsPerUnit;
            // sprite.rect is the untrimmed sprite area (textureRect can be the trimmed one).
            Vector2 centerPx = new Vector2(px.x + px.width * 0.5f, px.y + px.height * 0.5f) - sprite.rect.position;
            Vector2 localOffset = (centerPx - sprite.pivot) / ppu;

            Transform visual = sr.transform;
            Vector3 visualWorld = visual.position;
            Vector3 targetWorld = visual.TransformPoint(localOffset);

            Undo.RecordObject(root, "Fit To Visible Pixels");
            Undo.RecordObject(visual, "Fit To Visible Pixels");
            root.position = new Vector3(targetWorld.x, targetWorld.y, root.position.z);
            visual.position = visualWorld;

            var box = root.GetComponent<BoxCollider2D>();
            if (box == null) box = Undo.AddComponent<BoxCollider2D>(root.gameObject);
            Undo.RecordObject(box, "Fit To Visible Pixels");
            Vector3 lossy = visual.lossyScale;
            Vector3 rootScale = root.lossyScale;
            box.isTrigger = true;
            box.offset = Vector2.zero;
            box.size = new Vector2(
                (px.width + paddingPixels * 2) / ppu * Mathf.Abs(lossy.x / rootScale.x),
                (px.height + paddingPixels * 2) / ppu * Mathf.Abs(lossy.y / rootScale.y));
            EditorUtility.SetDirty(root);
            return true;
        }

        /// <summary>Opaque bounds in texture pixels (origin bottom-left), read from the PNG file.</summary>
        public static bool TryGetOpaqueRect(Sprite sprite, out RectInt rect)
        {
            rect = default;
            string path = AssetDatabase.GetAssetPath(sprite.texture);
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return false;

            var tex = new Texture2D(2, 2);
            try
            {
                if (!tex.LoadImage(File.ReadAllBytes(path))) return false;
                Rect area = sprite.rect;
                int x0 = (int)area.x, y0 = (int)area.y, x1 = (int)area.xMax, y1 = (int)area.yMax;
                int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
                Color32[] pixels = tex.GetPixels32();
                for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    if (pixels[y * tex.width + x].a <= 10) continue;
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
                if (maxX < 0) return false;
                rect = new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
                return true;
            }
            finally
            {
                Object.DestroyImmediate(tex);
            }
        }
    }
}
