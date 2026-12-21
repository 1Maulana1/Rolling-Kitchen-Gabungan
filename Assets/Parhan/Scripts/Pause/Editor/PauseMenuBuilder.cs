using System.Collections.Generic;
using System.IO;
using System.Linq;
using RollingKitchenParhan.Cooking;
using RollingKitchenParhan.Data;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RollingKitchenParhan.Pause.Editor
{
    /// <summary>
    /// Tools/Rolling Kitchen/Pause Menu: imports the notepad sprites, builds the PauseMenu prefab and
    /// adds it to scenes. Every menu PNG is a full 1920x1080 frame, so stacking them at the same
    /// position reproduces the artist's layout.
    /// </summary>
    public static class PauseMenuBuilder
    {
        public const string SpriteDir = "Assets/Parhan/Sprite/UI";
        public const string PrefabPath = "Assets/Parhan/Prefabs/UI/PauseMenu.prefab";
        public const string ProgressPath = "Assets/Parhan/Data/PrototypeProgress.asset";

        private const string Menu = "Tools/Rolling Kitchen/Pause Menu/";
        private static readonly Color Ink = new Color(0.10f, 0.09f, 0.09f);
        private static readonly Color Marker = new Color(1f, 0.82f, 0.05f);
        private static Font font;

        // Line on the notepad (y from the top of the 1080 px frame) and file names, newest name first.
        private static readonly (PauseAction action, float top, float bottom, string[] names)[] Lines =
        {
            (PauseAction.Resume, 238, 366, new[] { "Lanjutkan" }),
            (PauseAction.Recipes, 366, 490, new[] { "Resep" }),
            (PauseAction.Settings, 490, 615, new[] { "Pengaturan" }),
            (PauseAction.Calendar, 615, 737, new[] { "Kalender" }),
            (PauseAction.MainMenu, 737, 857, new[] { "Menu Utama", "Menu Item" }),
            (PauseAction.Quit, 857, 985, new[] { "Keluar Game" }),
        };

        [MenuItem(Menu + "1. Import Sprites As Full Frames")]
        public static void ImportSprites()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { SpriteDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = Path.GetFileNameWithoutExtension(path);
                bool ours = name == "Pause Menu" || Lines.Any(l => l.names.Any(n => name == n || name == n + "-Highlight"));
                if (!ours) continue;
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                var s = new TextureImporterSettings();
                ti.ReadTextureSettings(s);
                if (ti.spriteImportMode == SpriteImportMode.Single && s.spriteMeshType == SpriteMeshType.FullRect) continue;
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.ReadTextureSettings(s);
                s.spriteMeshType = SpriteMeshType.FullRect;
                ti.SetTextureSettings(s);
                ti.SaveAndReimport();
            }
        }

        [MenuItem(Menu + "2. Build Prefab")]
        public static void BuildPrefab() => BuildPrefab(null);

        /// <param name="recipeBookTemplate">A RecipeBook object to copy into the menu (e.g. the kitchen HUD's).</param>
        public static void BuildPrefab(GameObject recipeBookTemplate)
        {
            if (recipeBookTemplate == null)
                recipeBookTemplate = Object.FindObjectsByType<RecipeBookUI>(FindObjectsInactive.Include).Select(b => b.gameObject).FirstOrDefault();
            var old = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (recipeBookTemplate == null && old != null)
            {
                var oldBook = old.GetComponentInChildren<RecipeBookUI>(true);
                if (oldBook != null) recipeBookTemplate = oldBook.gameObject;
            }
            if (recipeBookTemplate == null)
                Debug.LogWarning("[Pause] No recipe book to copy. Open Inside-FoodTruck first; 'Resep' will only show a message.");

            ImportSprites();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Folder(Path.GetDirectoryName(PrefabPath).Replace('\\', '/'));

            GameObject root = Build(recipeBookTemplate);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
        }

        [MenuItem(Menu + "3. Add To Open Scene")]
        public static void AddToOpenScene()
        {
            if (Object.FindAnyObjectByType<PauseMenuController>(FindObjectsInactive.Include) != null)
            {
                Debug.Log("[Pause] This scene already has a pause menu.");
                return;
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                Debug.LogWarning("[Pause] Build the prefab first.");
                return;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, SceneManager.GetActiveScene());
            Undo.RegisterCreatedObjectUndo(go, "Add Pause Menu");
            EditorSceneManager.MarkSceneDirty(go.scene);
        }

        // ---------- Build ----------

        private static GameObject Build(GameObject bookTemplate)
        {
            var root = new GameObject("PauseMenu", typeof(RectTransform));
            root.layer = 5;
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f; // the notepad must always fit the height
            root.AddComponent<GraphicRaycaster>();

            var audio = root.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            Edit(root.AddComponent<AudioChannelVolume>(), so => so.FindProperty("channel").enumValueIndex = (int)AudioChannel.Sfx);

            var content = Stretch("Content", root.transform);
            var dim = Stretch("Dim", content);
            AddImage(dim, new Color(0.02f, 0.04f, 0.08f, 0.72f), true);
            var dimGroup = dim.gameObject.AddComponent<CanvasGroup>();

            // Notepad with the six lines
            var notepad = Frame("Notepad", content);
            Picture(notepad, "Page", Load("Pause Menu"));
            var options = new List<PauseMenuOption>();
            foreach (var line in Lines)
            {
                Sprite normal = line.names.Select(Load).FirstOrDefault(s => s != null);
                Sprite highlight = line.names.Select(n => Load(n + "-Highlight")).FirstOrDefault(s => s != null);
                if (normal == null) Debug.LogWarning($"[Pause] Missing sprite for {line.action} in {SpriteDir}.");

                var visual = Picture(notepad, line.action + " Visual", normal);
                var hit = Box(line.action + " Option", notepad, 610, line.top, 1300, line.bottom);
                AddImage(hit, Color.clear, true);
                // Scale around the middle of the word instead of the middle of the frame.
                Vector2 pivot = new Vector2(900f / 1920f, 1f - (line.top + line.bottom) * 0.5f / 1080f);
                visual.rectTransform.pivot = pivot;
                visual.rectTransform.offsetMin = visual.rectTransform.offsetMax = Vector2.zero;

                var option = hit.gameObject.AddComponent<PauseMenuOption>();
                Edit(option, so =>
                {
                    so.FindProperty("action").enumValueIndex = (int)line.action;
                    so.FindProperty("visual").objectReferenceValue = visual;
                    so.FindProperty("normalSprite").objectReferenceValue = normal;
                    so.FindProperty("highlightSprite").objectReferenceValue = highlight;
                });
                options.Add(option);
            }
            var message = Label(Box("Message", notepad, 612, 985, 1300, 1030), "", 24, RKPalette.Crimson, TextAnchor.MiddleCenter);

            RectTransform settings = BuildSettings(content, out Button settingsBack);
            RectTransform calendar = BuildCalendar(content, out Button calendarBack);

            RecipeBookUI book = null;
            if (bookTemplate != null)
            {
                var copy = Object.Instantiate(bookTemplate, content, false);
                copy.name = "RecipeBook";
                copy.SetActive(true);
                book = copy.GetComponent<RecipeBookUI>();
                var panel = copy.transform.Find("Panel");
                if (panel != null) panel.gameObject.SetActive(false);
                Edit(book, so =>
                {
                    so.FindProperty("listenForHotkeys").boolValue = false;
                    foreach (string p in new[] { "state", "customers", "qte", "openButton" }) so.FindProperty(p).objectReferenceValue = null;
                    so.FindProperty("database").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/Parhan/Data/GameDatabase.asset");
                });
                var list = copy.transform.Find("Panel/Window/List");
                if (list != null)
                    for (int i = list.childCount - 1; i >= 0; i--) Object.DestroyImmediate(list.GetChild(i).gameObject);
                var hint = copy.transform.Find("Panel/Window/Hint");
                if (hint != null) hint.GetComponent<Text>().text = "[ESC] kembali   |   resep rahasia terbuka setelah berhasil di mode Eksperimen";
            }

            ConfirmationModal modal = BuildConfirm(content);

            var controller = root.AddComponent<PauseMenuController>();
            var click = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Parhan/Audio/Klik1.wav");
            Edit(controller, so =>
            {
                Ref(so, "content", content.gameObject);
                Ref(so, "canvasRect", (RectTransform)root.transform);
                Ref(so, "dim", dimGroup);
                Ref(so, "notepad", notepad);
                var list = so.FindProperty("options");
                list.arraySize = options.Count;
                for (int i = 0; i < options.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = options[i];
                Ref(so, "messageText", message);
                Ref(so, "settingsPage", settings);
                Ref(so, "calendarPage", calendar);
                Ref(so, "recipeBook", book);
                Ref(so, "confirmation", modal);
                Ref(so, "settingsBackButton", settingsBack);
                Ref(so, "calendarBackButton", calendarBack);
                Ref(so, "sfx", audio);
                Ref(so, "chooseClip", click);
            });

            settings.gameObject.SetActive(false);
            calendar.gameObject.SetActive(false);
            content.gameObject.SetActive(false);
            return root;
        }

        private static RectTransform BuildSettings(Transform parent, out Button back)
        {
            var page = Page("SettingsPage", parent, "PENGATURAN");
            Slider master = SliderRow(page, "Master", 260, out Text masterValue);
            Slider bgm = SliderRow(page, "Musik (BGM)", 365, out Text bgmValue);
            Slider sfx = SliderRow(page, "Efek (SFX)", 470, out Text sfxValue);

            Label(Box("FullscreenLabel", page, 650, 600, 1000, 660), "Layar penuh", 34, Ink, TextAnchor.MiddleLeft);
            var toggleBox = Box("Fullscreen", page, 1180, 605, 1230, 655);
            AddImage(toggleBox, Ink, true);
            var inner = Stretch("Inner", toggleBox);
            inner.offsetMin = Vector2.one * 4f;
            inner.offsetMax = Vector2.one * -4f;
            AddImage(inner, RKPalette.Cream, false);
            var check = Stretch("Check", inner);
            check.offsetMin = Vector2.one * 6f;
            check.offsetMax = Vector2.one * -6f;
            var checkImage = AddImage(check, Marker, false);
            var toggle = toggleBox.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = inner.GetComponent<Image>();
            toggle.graphic = checkImage;
            Tint(toggle);

            Label(Box("ResolutionLabel", page, 650, 700, 900, 760), "Resolusi", 34, Ink, TextAnchor.MiddleLeft);
            Button previous = TextButton(page, "Previous", "<", 890, 703, 940, 757);
            Text resolution = Label(Box("Resolution", page, 945, 700, 1175, 760), "1920 x 1080", 30, Ink, TextAnchor.MiddleCenter);
            Button next = TextButton(page, "Next", ">", 1180, 703, 1230, 757);

            back = TextButton(page, "Back", "KEMBALI  [ESC]", 800, 900, 1110, 965);

            Edit(page.gameObject.AddComponent<PauseSettingsPanel>(), so =>
            {
                Ref(so, "master", master); Ref(so, "bgm", bgm); Ref(so, "sfx", sfx);
                Ref(so, "masterValue", masterValue); Ref(so, "bgmValue", bgmValue); Ref(so, "sfxValue", sfxValue);
                Ref(so, "fullscreen", toggle);
                Ref(so, "previousResolution", previous); Ref(so, "nextResolution", next); Ref(so, "resolutionText", resolution);
            });
            return page;
        }

        private static RectTransform BuildCalendar(Transform parent, out Button back)
        {
            var page = Page("CalendarPage", parent, "KALENDER");
            Text day = Label(Box("Day", page, 640, 215, 900, 270), "HARI 1 / 7", 36, Ink, TextAnchor.MiddleLeft);
            Text remaining = Label(Box("Remaining", page, 890, 215, 1085, 270), "Sisa 6 hari", 27, Ink, TextAnchor.MiddleCenter);
            Text failed = Label(Box("Failed", page, 1080, 215, 1275, 270), "Gagal 0 / 5", 27, RKPalette.Crimson, TextAnchor.MiddleRight);
            var grid = Box("Grid", page, 640, 285, 1275, 775);
            Text target = Label(Box("Target", page, 640, 790, 1275, 830), "Target hari ini:  0 / 100", 28, Ink, TextAnchor.MiddleLeft);
            var bar = Box("TargetBar", page, 640, 838, 1275, 866);
            AddImage(bar, Ink, false);
            var inner = Stretch("Inner", bar);
            inner.offsetMin = Vector2.one * 3f;
            inner.offsetMax = Vector2.one * -3f;
            AddImage(inner, RKPalette.Cream, false);
            var fill = Stretch("Fill", inner);
            AddImage(fill, Marker, false);
            back = TextButton(page, "Back", "KEMBALI  [ESC]", 800, 900, 1110, 965);

            Edit(page.gameObject.AddComponent<PauseCalendarPanel>(), so =>
            {
                Ref(so, "fallback", Progress());
                Ref(so, "grid", grid);
                Ref(so, "dayText", day); Ref(so, "remainingText", remaining); Ref(so, "failedText", failed);
                Ref(so, "targetText", target); Ref(so, "targetFill", fill);
            });
            return page;
        }

        private static ConfirmationModal BuildConfirm(Transform parent)
        {
            var panel = Stretch("ConfirmPanel", parent);
            AddImage(panel, RKPalette.Backdrop(0.6f), true);
            var window = Centered("Window", panel, 760, 380);
            window.gameObject.AddComponent<CanvasGroup>();
            window.gameObject.AddComponent<UIPopAnimator>();
            Slant("Frame", window, RKPalette.Gold, 30, 12, 16);
            Slant("Body", window, RKPalette.Prussian, 30, -4, 0);
            var message = Label(Anchored("Message", window, new Vector2(0, 45), new Vector2(660, 170)), "", 34, RKPalette.Cream, TextAnchor.MiddleCenter);
            message.horizontalOverflow = HorizontalWrapMode.Wrap;
            Button yes = SlantButton(window, "YesButton", "YA  [ENTER]", true, new Vector2(-165, -115), out Text yesLabel);
            Button no = SlantButton(window, "NoButton", "TIDAK  [ESC]", false, new Vector2(165, -115), out Text noLabel);

            var modal = panel.gameObject.AddComponent<ConfirmationModal>();
            Edit(modal, so =>
            {
                Ref(so, "yesButton", yes); Ref(so, "noButton", no);
                Ref(so, "messageText", message);
                Ref(so, "yesLabelText", yesLabel); Ref(so, "noLabelText", noLabel);
                so.FindProperty("defaultYesLabel").stringValue = "YA  [ENTER]";
                so.FindProperty("defaultNoLabel").stringValue = "TIDAK  [ESC]";
            });
            panel.gameObject.SetActive(false);
            return modal;
        }

        // ---------- UI helpers ----------

        private static RectTransform Page(string name, Transform parent, string title)
        {
            var page = Frame(name, parent);
            Picture(page, "Paper", Load("Pause Menu"));
            Label(Box("Title", page, 640, 155, 1280, 215), title, 48, Ink, TextAnchor.MiddleCenter);
            return page;
        }

        private static Slider SliderRow(Transform page, string title, float top, out Text value)
        {
            Label(Box(title + " Label", page, 650, top, 1000, top + 50), title, 34, Ink, TextAnchor.MiddleLeft);
            value = Label(Box(title + " Value", page, 1120, top, 1250, top + 50), "100%", 32, Ink, TextAnchor.MiddleRight);

            var rt = Box(title + " Slider", page, 650, top + 50, 1250, top + 90);
            AddImage(rt, Color.clear, true);
            var track = Anchored("Track", rt, Vector2.zero, Vector2.zero);
            track.anchorMin = new Vector2(0, 0.5f);
            track.anchorMax = new Vector2(1, 0.5f);
            track.sizeDelta = new Vector2(0, 8);
            AddImage(track, Ink, false);
            var fillArea = Anchored("Fill Area", rt, Vector2.zero, Vector2.zero);
            fillArea.anchorMin = new Vector2(0, 0.5f);
            fillArea.anchorMax = new Vector2(1, 0.5f);
            fillArea.sizeDelta = new Vector2(0, 16);
            var fill = Stretch("Fill", fillArea);
            AddImage(fill, Marker, false);
            var handleArea = Stretch("Handle Area", rt);
            handleArea.offsetMin = new Vector2(12, 0);
            handleArea.offsetMax = new Vector2(-12, 0);
            var handle = Anchored("Handle", handleArea, Vector2.zero, new Vector2(24, 0));
            var handleImage = AddImage(handle, Color.white, false);

            var slider = rt.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            slider.minValue = 0;
            slider.maxValue = 1;
            slider.SetValueWithoutNotify(1f);
            var c = slider.colors;
            c.normalColor = Ink;
            c.highlightedColor = c.selectedColor = RKPalette.Tangerine;
            c.pressedColor = RKPalette.Crimson;
            slider.colors = c;
            return slider;
        }

        private static Button TextButton(Transform page, string name, string label, float l, float t, float r, float b)
        {
            var rt = Box(name, page, l, t, r, b);
            AddImage(rt, Ink, true);
            var inner = Stretch("Inner", rt);
            inner.offsetMin = Vector2.one * 4f;
            inner.offsetMax = Vector2.one * -4f;
            var fill = AddImage(inner, Color.white, false);
            Label(Stretch("Label", rt), label, 30, Ink, TextAnchor.MiddleCenter);
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = fill;
            Tint(button);
            return button;
        }

        private static void Tint(Selectable s)
        {
            var c = s.colors;
            c.normalColor = RKPalette.Cream;
            c.highlightedColor = c.selectedColor = Marker;
            c.pressedColor = RKPalette.Tangerine;
            c.fadeDuration = 0.06f;
            s.colors = c;
        }

        private static Button SlantButton(Transform parent, string name, string label, bool primary, Vector2 pos, out Text text)
        {
            var rt = Anchored(name, parent, pos, new Vector2(290, 68));
            Slant("Border", rt, primary ? RKPalette.Prussian : RKPalette.Cream, 18, 8, 8);
            var fill = Slant("Fill", rt, Color.white, 18, 0, 0);
            fill.raycastTarget = true;
            text = Label(Stretch("Label", rt), label, 28, primary ? RKPalette.Prussian : RKPalette.Cream, TextAnchor.MiddleCenter);
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = fill;
            var c = button.colors;
            c.normalColor = c.selectedColor = primary ? RKPalette.Gold : RKPalette.Prussian;
            c.highlightedColor = RKPalette.Tangerine;
            c.pressedColor = new Color(0.82f, 0.42f, 0f);
            button.colors = c;
            var nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;
            return button;
        }

        private static SlantedGraphic Slant(string name, Transform parent, Color color, float slant, float grow, float shadow)
        {
            var rt = Stretch(name, parent);
            rt.sizeDelta = Vector2.one * grow;
            var g = rt.gameObject.AddComponent<SlantedGraphic>();
            g.color = color;
            g.Slant = slant;
            g.raycastTarget = false;
            if (shadow > 0f)
            {
                var s = rt.gameObject.AddComponent<Shadow>();
                s.effectColor = RKPalette.Prussian;
                s.effectDistance = new Vector2(shadow, -shadow);
            }
            return g;
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        private static RectTransform Stretch(string name, Transform parent)
        {
            var rt = Rect(name, parent);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static RectTransform Centered(string name, Transform parent, float w, float h) => Anchored(name, parent, Vector2.zero, new Vector2(w, h));

        private static RectTransform Anchored(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            var rt = Rect(name, parent);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>A 1920x1080 frame in the middle of the canvas.</summary>
        private static RectTransform Frame(string name, Transform parent) => Centered(name, parent, 1920, 1080);

        /// <summary>A box in the artist's 1920x1080 pixel coordinates (from the top-left).</summary>
        private static RectTransform Box(string name, Transform frame, float left, float top, float right, float bottom)
        {
            var rt = Rect(name, frame);
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(right - left, bottom - top);
            rt.anchoredPosition = new Vector2((left + right) * 0.5f, -(top + bottom) * 0.5f);
            return rt;
        }

        private static Image Picture(Transform frame, string name, Sprite sprite)
        {
            var image = AddImage(Stretch(name, frame), Color.white, false);
            image.sprite = sprite;
            image.enabled = sprite != null;
            return image;
        }

        private static Image AddImage(RectTransform rt, Color color, bool raycast)
        {
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        private static Text Label(RectTransform rt, string text, int size, Color color, TextAnchor anchor)
        {
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.color = color;
            t.alignment = anchor;
            t.text = text;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        // ---------- Asset helpers ----------

        private static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteDir}/{name}.png");

        private static GameProgressData Progress()
        {
            var data = AssetDatabase.LoadAssetAtPath<GameProgressData>(ProgressPath);
            if (data != null) return data;
            data = ScriptableObject.CreateInstance<GameProgressData>();
            AssetDatabase.CreateAsset(data, ProgressPath);
            return data;
        }

        private static void Ref(SerializedObject so, string property, Object value) => so.FindProperty(property).objectReferenceValue = value;

        private static void Edit(Object target, System.Action<SerializedObject> change)
        {
            var so = new SerializedObject(target);
            change(so);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            Folder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
