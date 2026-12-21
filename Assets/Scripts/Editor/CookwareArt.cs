using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RollingKitchen.EditorTools
{
    /// <summary>
    /// Kompor dan alat masak (Assets/Art/Alat) sebagai gambar terpisah dari latar,
    /// sehingga bisa dipakai di Food Truck maupun layar Dapur (Eksperimen).
    /// Semua posisi dalam piksel latar 480 x 270 (kiri-atas, y ke bawah); UI = 4x.
    /// </summary>
    internal static class CookwareArt
    {
        internal const string Folder = "Assets/Art/Alat/";
        internal const string StovePath = Folder + "kompor.png";       // 80 x 50, tungku di (40, 21)
        internal const string PanPath = Folder + "penggorengan.png";   // 56 x 56, gagang ke arah pemain
        internal const string PotPath = Folder + "panci.png";          // 56 x 56
        internal const string BoardPath = Folder + "talenan.png";      // 56 x 48
        internal const string DrawerBoardPath = Folder + "talenan-laci.png";   // 52 x 56, pas papan laci Food Truck
        internal const string BoxesPath = Folder + "kemasan.png";              // 26 x 48, tumpukan kotak kemasan
        internal const string BottlesPath = Folder + "botol-bumbu.png";        // 58 x 46, botol + wadah sutil
        internal const string StoragePath = Folder + "wadah-penyimpanan.png";  // 80 x 50, tong beras + kotak bumbu
        internal const string OldBottlesPath = Folder + "botol-lemari-kanan.png"; // 78 x 45, pengganti botol lukisan latar
        internal const string KnifePath = Folder + "pisau.png";                // 40 x 29, diangkat dari talenan laci
        // Api (80 x 80, bingkai 0-7), dipasang di belakang alat: lidah api kecil berjajar di bawah dan
        // sisi bawah wajan/panci. Sejajar kompor di bawah, 30 px lebih tinggi di atas.
        internal const string PanFlameFormat = Folder + "api-wajan-{0}.png";
        internal const string PotFlameFormat = Folder + "api-panci-{0}.png";
        private const int FlameFrameCount = 8;
        private const float FlameFps = 8f;
        // Uap (40 x 56, bingkai 0-7) naik pelan dari masakan; anak gambar alat agar ikut bergoyang.
        internal const string SteamFormat = Folder + "uap-{0}.png";
        private const int SteamFrameCount = 8;
        private const float SteamFps = 6f;
        // Letak kiri-atas gambar uap di gambar alat (piksel gambar): dari tengah wajan, dari atas tutup panci.
        private static readonly Vector2 PanSteamAt = new Vector2(8, -36);
        private static readonly Vector2 PotSteamAt = new Vector2(8, -45);

        // Letak pisau di gambar talenan laci (piksel gambar).
        private static readonly Vector2 KnifeOnBoard = new Vector2(4, 11);

        private const float Scale = 4f;
        private const string GroupName = "Kompor dan Alat";

        // Food Truck: dua kompor di atas tungku lukisan latar, talenan di atas laci.
        private static readonly Vector2 FtStove1 = new Vector2(156, 199);
        private static readonly Vector2 FtStove2 = new Vector2(242, 199);
        private static readonly Vector2 FtPan = new Vector2(168, 198);
        private static readonly Vector2 FtPot = new Vector2(254, 175);
        private static readonly Vector2 FtBoard = new Vector2(315, 201);     // papan laci latar: x 316-366, y 202-256
        private static readonly Vector2 FtBoxes = new Vector2(453, 206);     // sekat paling kanan meja wadah
        private static readonly Vector2 FtBottles = new Vector2(16, 154);    // di depan pintu lemari kiri, alas y 200
        private static readonly Vector2 FtStorage = new Vector2(0, 206);     // meja kiri, menutup kotak abu-abu lama
        private static readonly Vector2 FtOldBottles = new Vector2(72, 155); // menutup botol lukisan latar x 74-145, y 160-199

        /// <summary>Kotak wadah hidangan (piksel latar); sekat kanan dipakai tumpukan kemasan.</summary>
        internal static readonly Rect WadahRect = Rect.MinMaxRect(370, 206, 451, 256);

        // Dapur: kompor di atas lemari oven latar (x 246-368, atas y 156); anchor layar = (307.2, 135).
        internal static readonly Vector2 KitchenStoveOffset = new Vector2(0, 16);
        internal static readonly Vector2 KitchenPanOffset = new Vector2(0, 8);
        internal static readonly Vector2 KitchenResultOffset = new Vector2(0, 52);

        internal static Sprite Load(string path) => ArtLayout.ImportSprite(path, 25);

        /// <summary>Pasang kompor + alat di kanvas Food Truck, di belakang tombol alat.</summary>
        internal static void PlaceInFoodTruck(Transform canvas)
        {
            var old = canvas.Find(GroupName);
            if (old) Object.DestroyImmediate(old.gameObject);

            var group = new GameObject(GroupName, typeof(RectTransform));
            group.transform.SetParent(canvas, false);
            var grt = (RectTransform)group.transform;
            grt.anchorMin = grt.anchorMax = grt.pivot = new Vector2(0, 1);
            grt.anchoredPosition = Vector2.zero;
            grt.sizeDelta = new Vector2(480 * Scale, 270 * Scale);

            // Tepat sebelum tombol alat pertama agar sorotan, progres, dan status tetap di atas gambar.
            var firstTool = canvas.Find(ToolType.Penggorengan.ToString());
            if (firstTool) group.transform.SetSiblingIndex(firstTool.GetSiblingIndex());

            var stove1 = Picture(group.transform, "Kompor 1", Load(StovePath), FtStove1);
            var stove2 = Picture(group.transform, "Kompor 2", Load(StovePath), FtStove2);
            // Api di antara kompor dan alat: alat menutup tengahnya, lidah api menyembul di tepinya.
            var flames1 = Flames(group.transform, stove1, "Api Kompor 1", PanFlameFormat);
            var pan = Picture(group.transform, "Penggorengan", Load(PanPath), FtPan);
            var flames2 = Flames(group.transform, stove2, "Api Kompor 2", PotFlameFormat);
            var pot = Picture(group.transform, "Panci", Load(PotPath), FtPot);
            Picture(group.transform, "Talenan", Load(DrawerBoardPath), FtBoard);
            var knife = Picture(group.transform, "Pisau", Load(KnifePath), FtBoard + KnifeOnBoard);
            AddMotion(pan, ToolType.Penggorengan, CookingMotion.Gerak.Wajan, flames1, PanFlameFormat,
                      Steam(pan, PanSteamAt));
            AddMotion(pot, ToolType.Panci, CookingMotion.Gerak.Panci, flames2, PotFlameFormat,
                      Steam(pot, PotSteamAt));
            AddMotion(knife, ToolType.Talenan, CookingMotion.Gerak.Pisau, null, null, null);
            Picture(group.transform, "Tumpukan Kemasan", Load(BoxesPath), FtBoxes);
            Picture(group.transform, "Botol dan Alat", Load(BottlesPath), FtBottles);
            Picture(group.transform, "Saus, Minyak, Jeriken", Load(OldBottlesPath), FtOldBottles);
            Picture(group.transform, "Wadah Penyimpanan", Load(StoragePath), FtStorage);

            // Wadah hidangan dipersempit agar tumpukan kemasan tidak tertutup.
            var wadah = canvas.Find("Wadah") as RectTransform;
            if (wadah)
            {
                wadah.anchoredPosition = new Vector2(WadahRect.x * Scale, -WadahRect.y * Scale);
                wadah.sizeDelta = new Vector2(WadahRect.width * Scale, WadahRect.height * Scale);
            }
        }

        /// <summary>Kompor di bawah wajan layar Dapur; wajan memakai gambar penggorengan baru.</summary>
        internal static void PlaceInKitchen(RectTransform pot, RectTransform resultIcon)
        {
            var screen = pot.parent;
            foreach (var name in new[] { "Kompor", "Api Kompor" })
            {
                var old = screen.Find(name);
                if (old) Object.DestroyImmediate(old.gameObject);
            }
            var oldMotion = pot.GetComponent<CookingMotion>();
            if (oldMotion) Object.DestroyImmediate(oldMotion);
            var oldSteam = pot.Find(SteamName);
            if (oldSteam) Object.DestroyImmediate(oldSteam.gameObject);

            var stove = Load(StovePath);
            var go = new GameObject("Kompor", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(screen, false);
            go.transform.SetSiblingIndex(pot.GetSiblingIndex());
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = pot.anchorMin;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = KitchenStoveOffset;
            rt.sizeDelta = stove.rect.size * Scale;
            var img = go.GetComponent<Image>();
            img.sprite = stove;
            img.raycastTarget = false;

            pot.anchoredPosition = KitchenPanOffset;
            if (resultIcon) resultIcon.anchoredPosition = KitchenResultOffset;

            // Api menyala dan wajan bergoyang selama mengaduk (ExperimentView).
            var flames = Flames(screen, rt, "Api Kompor", PanFlameFormat);
            flames.SetSiblingIndex(pot.GetSiblingIndex()); // di belakang wajan
            AddMotion(pot, ToolType.Penggorengan, CookingMotion.Gerak.Wajan, flames, PanFlameFormat,
                      Steam(pot, PanSteamAt));

            var art = AssetDatabase.LoadAssetAtPath<GameArt>("Assets/Resources/GameArt.asset");
            if (art)
            {
                art.experimentPot = Load(PanPath);
                EditorUtility.SetDirty(art);
            }
        }

        private static RectTransform Picture(Transform parent, string name, Sprite sprite, Vector2 topLeft)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(topLeft.x * Scale, -topLeft.y * Scale);
            rt.sizeDelta = sprite.rect.size * Scale;
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            return rt;
        }

        private static Sprite[] FlameFrames(string format)
        {
            var frames = new Sprite[FlameFrameCount];
            for (int i = 0; i < frames.Length; i++) frames[i] = Load(string.Format(format, i));
            return frames;
        }

        /// <summary>
        /// Gambar api selebar kompor, sejajar tepi bawah dan kiri kompor (lebih tinggi ke atas).
        /// Mati (tidak aktif) sampai CookingMotion menyalakannya.
        /// </summary>
        private static RectTransform Flames(Transform parent, RectTransform stove, string name, string format)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            var img = go.GetComponent<Image>();
            img.sprite = FlameFrames(format)[0];
            img.raycastTarget = false;
            rt.anchorMin = stove.anchorMin;
            rt.anchorMax = stove.anchorMax;
            rt.pivot = stove.pivot;
            rt.sizeDelta = img.sprite.rect.size * Scale;
            // Tepi bawah sama dengan kompor, berapa pun pivotnya.
            rt.anchoredPosition = stove.anchoredPosition
                                  + new Vector2(0, stove.pivot.y * (rt.sizeDelta.y - stove.sizeDelta.y));
            go.SetActive(false);
            return rt;
        }

        private const string SteamName = "Uap";

        /// <summary>Gambar uap sebagai anak gambar alat (ikut bergoyang); mati sampai CookingMotion menyalakannya.</summary>
        private static Image Steam(RectTransform tool, Vector2 topLeft)
        {
            var frame = Load(string.Format(SteamFormat, 0));
            var go = new GameObject(SteamName, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(tool, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(topLeft.x * Scale, -topLeft.y * Scale);
            rt.sizeDelta = frame.rect.size * Scale;
            var img = go.GetComponent<Image>();
            img.sprite = frame;
            img.raycastTarget = false;
            go.SetActive(false);
            return img;
        }

        private static void AddMotion(RectTransform target, ToolType tool, CookingMotion.Gerak gerak,
                                      RectTransform flames, string flameFormat, Image steam)
        {
            var m = target.gameObject.AddComponent<CookingMotion>();
            var so = new SerializedObject(m);
            so.FindProperty("alatMasak").enumValueIndex = (int)tool;
            so.FindProperty("gerak").enumValueIndex = (int)gerak;
            so.FindProperty("alat").objectReferenceValue = target;
            so.FindProperty("api").objectReferenceValue = flames;
            var frames = flames ? FlameFrames(flameFormat) : new Sprite[0];
            var fp = so.FindProperty("apiFrames");
            fp.arraySize = frames.Length;
            for (int i = 0; i < frames.Length; i++) fp.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];

            so.FindProperty("apiFps").floatValue = FlameFps;
            so.FindProperty("uapFps").floatValue = SteamFps;
            so.FindProperty("uap").objectReferenceValue = steam;
            var sp = so.FindProperty("uapFrames");
            sp.arraySize = steam ? SteamFrameCount : 0;
            for (int i = 0; i < sp.arraySize; i++)
                sp.GetArrayElementAtIndex(i).objectReferenceValue = Load(string.Format(SteamFormat, i));
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        [MenuItem("Rolling Kitchen/Pasang Kompor dan Alat Masak")]
        private static void ApplyToScenes()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var ft = EditorSceneManager.OpenScene("Assets/Scenes/FoodTruck.unity", OpenSceneMode.Additive);
            var controller = FindIn<FoodTruckController>(ft);
            var firstButton = controller
                ? new SerializedObject(controller).FindProperty("tools.Array.data[0].button").objectReferenceValue as Button
                : null;
            if (firstButton) PlaceInFoodTruck(firstButton.transform.parent);
            else Debug.LogError("Tombol alat Food Truck tidak ditemukan.");
            EditorSceneManager.SaveScene(ft);
            EditorSceneManager.CloseScene(ft, true);

            var rumah = EditorSceneManager.OpenScene("Assets/Scenes/Rumah.unity", OpenSceneMode.Additive);
            var view = FindIn<ExperimentView>(rumah);
            if (view)
            {
                var so = new SerializedObject(view);
                var pot = so.FindProperty("pot").objectReferenceValue as Image;
                var icon = so.FindProperty("resultIcon").objectReferenceValue as Image;
                if (pot) PlaceInKitchen(pot.rectTransform, icon ? icon.rectTransform : null);
            }
            else Debug.LogError("ExperimentView tidak ditemukan di Rumah.");
            EditorSceneManager.SaveScene(rumah);
            EditorSceneManager.CloseScene(rumah, true);
            AssetDatabase.SaveAssets();
            Debug.Log("Kompor dan alat masak terpasang di Food Truck dan Dapur.");
        }

        private static T FindIn<T>(Scene scene) where T : Component
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var c = root.GetComponentInChildren<T>(true);
                if (c) return c;
            }
            return null;
        }
    }
}
