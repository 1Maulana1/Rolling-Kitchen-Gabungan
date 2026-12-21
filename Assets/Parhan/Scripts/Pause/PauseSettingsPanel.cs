using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RollingKitchenParhan.Pause
{
    /// <summary>Volume sliders, fullscreen toggle and resolution stepper. Changes apply at once and are saved on close.</summary>
    public class PauseSettingsPanel : MonoBehaviour
    {
        [SerializeField] private Slider master;
        [SerializeField] private Slider bgm;
        [SerializeField] private Slider sfx;
        [SerializeField] private Text masterValue;
        [SerializeField] private Text bgmValue;
        [SerializeField] private Text sfxValue;
        [SerializeField] private Toggle fullscreen;
        [SerializeField] private Button previousResolution;
        [SerializeField] private Button nextResolution;
        [SerializeField] private Text resolutionText;

        private readonly List<Vector2Int> sizes = new List<Vector2Int>();
        private int index;

        private void Awake()
        {
            if (master != null) master.onValueChanged.AddListener(v => { GameAudioSettings.Master = v; ShowValues(); });
            if (bgm != null) bgm.onValueChanged.AddListener(v => { GameAudioSettings.Bgm = v; ShowValues(); });
            if (sfx != null) sfx.onValueChanged.AddListener(v => { GameAudioSettings.Sfx = v; ShowValues(); });
            if (fullscreen != null) fullscreen.onValueChanged.AddListener(_ => ApplyDisplay());
            if (previousResolution != null) previousResolution.onClick.AddListener(() => Step(-1));
            if (nextResolution != null) nextResolution.onClick.AddListener(() => Step(1));
        }

        private void OnEnable()
        {
            if (master != null) master.SetValueWithoutNotify(GameAudioSettings.Master);
            if (bgm != null) bgm.SetValueWithoutNotify(GameAudioSettings.Bgm);
            if (sfx != null) sfx.SetValueWithoutNotify(GameAudioSettings.Sfx);
            if (fullscreen != null) fullscreen.SetIsOnWithoutNotify(Screen.fullScreen);
            CollectSizes();
            ShowValues();
        }

        private void OnDisable() => PlayerPrefs.Save();

        private void CollectSizes()
        {
            sizes.Clear();
            foreach (var r in Screen.resolutions)
            {
                var size = new Vector2Int(r.width, r.height);
                if (!sizes.Contains(size)) sizes.Add(size);
            }
            var current = new Vector2Int(Screen.width, Screen.height);
            index = sizes.IndexOf(current);
            if (index >= 0) return;
            sizes.Add(current);
            sizes.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            index = sizes.IndexOf(current);
        }

        private void Step(int delta)
        {
            if (sizes.Count == 0) return;
            index = Mathf.Clamp(index + delta, 0, sizes.Count - 1);
            ApplyDisplay();
            ShowValues();
        }

        private void ApplyDisplay()
        {
            if (sizes.Count == 0) return;
            bool full = fullscreen != null ? fullscreen.isOn : Screen.fullScreen;
            Screen.SetResolution(sizes[index].x, sizes[index].y, full ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }

        private void ShowValues()
        {
            Set(masterValue, Percent(GameAudioSettings.Master));
            Set(bgmValue, Percent(GameAudioSettings.Bgm));
            Set(sfxValue, Percent(GameAudioSettings.Sfx));
            if (sizes.Count > 0) Set(resolutionText, $"{sizes[index].x} x {sizes[index].y}");
        }

        private static string Percent(float v) => Mathf.RoundToInt(v * 100f) + "%";

        private static void Set(Text label, string value)
        {
            if (label != null) label.text = value;
        }
    }
}
