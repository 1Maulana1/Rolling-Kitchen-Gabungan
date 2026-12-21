using System.Collections.Generic;
using System.IO;
using System.Linq;
using RollingKitchenParhan.Data;
using UnityEditor;
using UnityEngine;

namespace RollingKitchenParhan.Market.Editor
{
    /// <summary>
    /// Tools/Rolling Kitchen/Market Stalls: import settings, the five data assets and the prefabs.
    /// Existing data assets are never overwritten. Prefabs are refreshed from their data.
    /// </summary>
    public static class StallGeneratorHelper
    {
        public const string SpriteDir = "Assets/Parhan/Sprite/Enviorement/Props/Market-Stalls";
        public const string DataDir = "Assets/Parhan/Data/Stalls";
        public const string PrefabDir = "Assets/Parhan/Prefabs/MarketStalls";

        /// <summary>PPU 10 at scale 1 = 0.1 unit per pixel, the same pixel size as the
        /// player, truck and buildings (PPU 100 at scale 10).</summary>
        public const float PixelsPerUnit = 10f;

        private const string Menu = "Tools/Rolling Kitchen/Market Stalls/";

        [MenuItem(Menu + "1. Fix Sprite Import Settings")]
        public static void FixImports()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { SpriteDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                bool plate = Path.GetFileName(path).Contains("Prompt");
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = PixelsPerUnit;
                ti.filterMode = FilterMode.Point;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.npotScale = TextureImporterNPOTScale.None;
                var s = new TextureImporterSettings();
                ti.ReadTextureSettings(s);
                s.spriteMeshType = SpriteMeshType.FullRect;
                s.spriteAlignment = (int)(plate ? SpriteAlignment.Center : SpriteAlignment.BottomCenter);
                s.spriteGenerateFallbackPhysicsShape = false;
                ti.SetTextureSettings(s);
                if (plate) ti.spriteBorder = Vector4.one * 3f;
                ti.SaveAndReimport();
            }
        }

        [MenuItem(Menu + "2. Create Missing Data Assets")]
        public static void CreateData()
        {
            Folder(DataDir);
            Make(GameIds.Stall.Produce, "Produce, Egg & Rice Stand", "Stall-1-Produce", StallCategory.ProduceEggRice,
                "[E] Beli Telur & Beras", "Fresh eggs, rice and seasonal produce.", GameIds.Ingredient.Egg, GameIds.Ingredient.Rice);
            Make(GameIds.Stall.Butcher, "Poultry & Meat Butcher", "Stall-2-Butcher", StallCategory.PoultryMeat,
                "[E] Beli Ayam & Daging", "Chicken and beef, cut fresh every morning.", GameIds.Ingredient.Chicken, GameIds.Ingredient.Beef);
            Make(GameIds.Stall.Seafood, "Coastal Catch Seafood", "Stall-3-Seafood", StallCategory.Seafood,
                "[E] Beli Seafood", "The day's catch on ice.", GameIds.Ingredient.Seafood);
            Make(GameIds.Stall.Spices, "Spice, Sambal & Santan Stand", "Stall-4-Spices", StallCategory.SpicesSambalSantan,
                "[E] Beli Bumbu & Santan", "Bumbu blends, chili sambal and coconut milk.", GameIds.Ingredient.Bumbu, GameIds.Ingredient.Sambal, GameIds.Ingredient.Santan);
            Make(GameIds.Stall.Specialty, "Specialty & Dry Goods", "Stall-5-Specialty", StallCategory.Specialty,
                "[E] Lihat Barang Langka", "Dry goods, recipe scrolls and curiosities for kitchen experiments.");
            AssetDatabase.SaveAssets();
        }

        [MenuItem(Menu + "3. Build Or Update Prefabs")]
        public static void BuildPrefabs()
        {
            Folder(PrefabDir);
            foreach (string guid in AssetDatabase.FindAssets("t:MarketStallData"))
            {
                var data = AssetDatabase.LoadAssetAtPath<MarketStallData>(AssetDatabase.GUIDToAssetPath(guid));
                if (data == null || data.Sprite == null) continue;
                string path = $"{PrefabDir}/{data.Id}.prefab";
                bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
                GameObject root = exists ? PrefabUtility.LoadPrefabContents(path) : new GameObject(data.Id);
                try
                {
                    Configure(root, data);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    if (exists) PrefabUtility.UnloadPrefabContents(root);
                    else Object.DestroyImmediate(root);
                }
            }
            AssetDatabase.SaveAssets();
        }

        // ---------- Prefab ----------

        private static void Configure(GameObject root, MarketStallData data)
        {
            root.layer = Layer("Obstacle");
            var sr = GetOrAdd<SpriteRenderer>(root);
            sr.sprite = data.Sprite;
            sr.sortingOrder = 2;

            var body = GetOrAdd<BoxCollider2D>(root); // no Rigidbody2D = static
            body.isTrigger = false;
            SetRect(body, data.Footprint);

            var stall = GetOrAdd<MarketStall>(root);
            Edit(stall, so =>
            {
                so.FindProperty("data").objectReferenceValue = data;
                so.FindProperty("visual").objectReferenceValue = sr;
            });

            GameObject prompt = BuildPrompt(Child(root.transform, "Prompt"), data);

            GameObject zone = Child(root.transform, "InteractZone");
            zone.layer = Layer("Interaction");
            var trigger = GetOrAdd<BoxCollider2D>(zone);
            trigger.isTrigger = true;
            SetRect(trigger, data.InteractArea);
            Edit(GetOrAdd<MarketStallZone>(zone), so =>
            {
                so.FindProperty("stall").objectReferenceValue = stall;
                so.FindProperty("interactPrompt").objectReferenceValue = prompt;
                so.FindProperty("promptFollowsPlayer").boolValue = false;
            });
        }

        private static GameObject BuildPrompt(GameObject prompt, MarketStallData data)
        {
            prompt.SetActive(true);
            prompt.transform.localPosition = data.PromptOffset;

            GameObject textGo = Child(prompt.transform, "Text");
            var mr = GetOrAdd<MeshRenderer>(textGo);
            var text = GetOrAdd<TextMesh>(textGo);
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            mr.sharedMaterial = text.font.material;
            text.text = data.InteractPrompt;
            text.fontStyle = FontStyle.Bold;
            text.fontSize = 64;
            text.characterSize = 0.1f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = RKPalette.Cream;
            mr.sortingOrder = 101;

            var plate = GetOrAdd<SpriteRenderer>(Child(prompt.transform, "Plate"));
            plate.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + "/Stall-Prompt-Plate.png");
            plate.drawMode = SpriteDrawMode.Sliced;
            plate.size = new Vector2(Mathf.Max(3f, data.InteractPrompt.Length * 0.36f + 0.9f), 1.3f);
            plate.sortingOrder = 100;

            prompt.SetActive(false);
            return prompt;
        }

        // ---------- Helpers ----------

        private static void Make(string id, string display, string sprite, StallCategory category, string prompt, string description, params string[] goods)
        {
            string path = $"{DataDir}/{id}.asset";
            if (AssetDatabase.LoadAssetAtPath<MarketStallData>(path) != null) return;

            var ingredients = AssetDatabase.FindAssets("t:IngredientData")
                .Select(g => AssetDatabase.LoadAssetAtPath<IngredientData>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(i => i != null).ToList();
            var data = ScriptableObject.CreateInstance<MarketStallData>();
            Edit(data, so =>
            {
                so.FindProperty("id").stringValue = id;
                so.FindProperty("displayName").stringValue = display;
                so.FindProperty("sprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteDir}/{sprite}.png");
                so.FindProperty("category").enumValueIndex = (int)category;
                so.FindProperty("interactPrompt").stringValue = prompt;
                so.FindProperty("description").stringValue = description;
                var list = so.FindProperty("goods");
                var found = goods.Select(g => ingredients.FirstOrDefault(i => i.Id == g)).Where(i => i != null).ToList();
                list.arraySize = found.Count;
                for (int i = 0; i < found.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = found[i];
            });
            AssetDatabase.CreateAsset(data, path);
        }

        private static void Edit(Object target, System.Action<SerializedObject> change)
        {
            var so = new SerializedObject(target);
            change(so);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetRect(BoxCollider2D box, Rect area)
        {
            box.offset = area.center;
            box.size = area.size;
        }

        private static GameObject Child(Transform parent, string name)
        {
            Transform t = parent.Find(name);
            if (t != null) return t.gameObject;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            return go.TryGetComponent(out T c) ? c : go.AddComponent<T>();
        }

        private static int Layer(string name)
        {
            int layer = LayerMask.NameToLayer(name);
            if (layer >= 0) return layer;
            Debug.LogWarning($"[Market Stalls] Layer '{name}' is missing; using Default.");
            return 0;
        }

        private static void Folder(string path)
        {
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(parent)) Folder(parent);
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
