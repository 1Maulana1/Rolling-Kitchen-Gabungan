using System.Collections;
using System.Collections.Generic;
using RollingKitchenParhan.Cooking;
using UnityEngine;
using UnityEngine.UI;

namespace RollingKitchenParhan.Pause
{
    /// <summary>
    /// Pause notepad: Escape opens it (unless another menu uses that Escape), the notepad slides
    /// up over a dimmed scene and back down on resume. All motion uses unscaled time.
    /// Mouse: hover and click. Keyboard: Up/Down, W/S or Tab to move, Enter/Space to choose, Esc to go back.
    /// </summary>
    [DisallowMultipleComponent]
    public class PauseMenuController : MonoBehaviour
    {
        private enum State { Closed, Opening, Open, Closing }
        private enum View { Main, Settings, Calendar, Recipes }

        [Header("UI")]
        [Tooltip("Everything below the Canvas. Inactive while the game is not paused.")]
        [SerializeField] private GameObject content;
        [SerializeField] private RectTransform canvasRect;
        [SerializeField] private CanvasGroup dim;
        [SerializeField] private RectTransform notepad;
        [SerializeField] private List<PauseMenuOption> options = new List<PauseMenuOption>();
        [SerializeField] private Text messageText;

        [Header("Sub-views")]
        [SerializeField] private RectTransform settingsPage;
        [SerializeField] private RectTransform calendarPage;
        [SerializeField] private RecipeBookUI recipeBook;
        [SerializeField] private ConfirmationModal confirmation;
        [SerializeField] private Button settingsBackButton;
        [SerializeField] private Button calendarBackButton;

        [Header("Keys")]
        [SerializeField] private KeyCode pauseKey = KeyCode.Escape;

        [Header("Animation (seconds, unscaled)")]
        [SerializeField, Min(0.01f)] private float openDuration = 0.38f;
        [SerializeField, Min(0.01f)] private float closeDuration = 0.28f;
        [SerializeField, Min(0.01f)] private float pageDuration = 0.26f;

        [Header("Main menu")]
        [SerializeField] private string mainMenuScene = "MainMenu";
        [SerializeField] private string mainMenuMessage = "Kembali ke Menu Utama?\nProgres yang belum disimpan akan hilang.";
        [SerializeField] private string quitMessage = "Keluar dari game?\nProgres yang belum disimpan akan hilang.";

        [Header("Sound (optional)")]
        [SerializeField] private AudioSource sfx;
        [SerializeField] private AudioClip moveClip;
        [SerializeField, Range(0f, 1f)] private float moveVolume = 1f;
        [SerializeField] private AudioClip chooseClip;
        [SerializeField, Range(0f, 1f)] private float chooseVolume = 1f;

        public bool IsOpen => state != State.Closed;

        private State state = State.Closed;
        private View view = View.Main;
        private int focus;
        private bool busy; // a page transition is running
        private Coroutine messageRoutine;

        private void Awake()
        {
            foreach (var option in options)
            {
                if (option == null) continue;
                option.PointerFocused += OnPointerFocused;
                option.Clicked += OnOptionClicked;
            }
            UiHoverSound.AddTo(settingsBackButton, calendarBackButton);
            if (settingsBackButton != null) settingsBackButton.onClick.AddListener(ShowMain);
            if (calendarBackButton != null) calendarBackButton.onClick.AddListener(ShowMain);
            if (recipeBook != null) recipeBook.VisibilityChanged += OnRecipeBookVisibility;
            if (content != null) content.SetActive(false);
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            busy = false;
            if (state != State.Closed)
            {
                state = State.Closed;
                GamePause.Resume();
                if (content != null) content.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            foreach (var option in options)
            {
                if (option == null) continue;
                option.PointerFocused -= OnPointerFocused;
                option.Clicked -= OnOptionClicked;
            }
            if (recipeBook != null) recipeBook.VisibilityChanged -= OnRecipeBookVisibility;
        }

        private bool ModalOwnsInput => ConfirmationModal.AnyOpen || ConfirmationModal.LastClosedFrame == Time.frameCount;

        private void Update()
        {
            if (state == State.Closed)
            {
                if (ParhanInput.GetKeyDown(pauseKey) && CanPause()) Open();
                return;
            }
            if (state != State.Open || busy || ModalOwnsInput) return;

            if (ParhanInput.GetKeyDown(pauseKey))
            {
                if (view == View.Main) Resume();
                else ShowMain();
                return;
            }
            if (view != View.Main) return;

            bool shift = ParhanInput.GetKey(KeyCode.LeftShift) || ParhanInput.GetKey(KeyCode.RightShift);
            if (ParhanInput.GetKeyDown(KeyCode.DownArrow) || ParhanInput.GetKeyDown(KeyCode.S) || (ParhanInput.GetKeyDown(KeyCode.Tab) && !shift)) MoveFocus(1);
            else if (ParhanInput.GetKeyDown(KeyCode.UpArrow) || ParhanInput.GetKeyDown(KeyCode.W) || (ParhanInput.GetKeyDown(KeyCode.Tab) && shift)) MoveFocus(-1);
            else if (ParhanInput.GetKeyDown(KeyCode.Return) || ParhanInput.GetKeyDown(KeyCode.KeypadEnter) || ParhanInput.GetKeyDown(KeyCode.Space)) Choose(options[focus]);
        }

        public bool CanPause()
        {
            return !GamePause.IsPaused && !SceneTransition.IsLoading && !ModalOwnsInput && !UIOverlayState.ConsumesEscape;
        }

        // ---------- Open / close ----------

        public void Open()
        {
            if (state != State.Closed || content == null) return;
            state = State.Opening;
            view = View.Main;
            GamePause.Pause();
            UIGuard.EnsureEventSystem();
            UIGuard.ClearSelection();

            content.SetActive(true);
            Hide(settingsPage);
            Hide(calendarPage);
            if (messageText != null) messageText.text = "";
            SetFocus(0, true);
            StartCoroutine(OpenRoutine());
        }

        /// <summary>"Lanjutkan": slides the notepad away, then un-pauses.</summary>
        public void Resume()
        {
            if (state != State.Open || busy) return;
            state = State.Closing;
            StartCoroutine(CloseRoutine());
        }

        private IEnumerator OpenRoutine()
        {
            notepad.gameObject.SetActive(true);
            notepad.anchoredPosition = OffScreen();
            dim.alpha = 0f;
            yield return Animate(openDuration, k =>
            {
                notepad.anchoredPosition = Vector2.LerpUnclamped(OffScreen(), Vector2.zero, EaseOutBack(k));
                dim.alpha = k;
            });
            state = State.Open;
        }

        private IEnumerator CloseRoutine()
        {
            yield return Animate(closeDuration, k =>
            {
                notepad.anchoredPosition = Vector2.LerpUnclamped(Vector2.zero, OffScreen(), k * k);
                dim.alpha = 1f - k;
            });
            content.SetActive(false);
            state = State.Closed;
            GamePause.Resume(); // last, so the key or click that chose "Lanjutkan" never reaches gameplay
        }

        // ---------- Actions ----------

        private void OnOptionClicked(PauseMenuOption option)
        {
            if (state != State.Open || busy || view != View.Main || ModalOwnsInput) return;
            SetFocus(options.IndexOf(option), false);
            Choose(option);
        }

        private void Choose(PauseMenuOption option)
        {
            if (option == null) return;
            Play(chooseClip, chooseVolume);
            switch (option.Action)
            {
                case PauseAction.Resume: Resume(); break;
                case PauseAction.Recipes: OpenRecipes(); break;
                case PauseAction.Settings: OpenPage(View.Settings, settingsPage); break;
                case PauseAction.Calendar: OpenPage(View.Calendar, calendarPage); break;
                case PauseAction.MainMenu: AskMainMenu(); break;
                case PauseAction.Quit: AskQuit(); break;
            }
        }

        private void OpenRecipes()
        {
            if (recipeBook == null)
            {
                ShowMessage("Buku resep belum tersedia di scene ini.");
                return;
            }
            recipeBook.BindState(FindAnyObjectByType<PrototypeKitchenState>());
            view = View.Recipes;
            StartCoroutine(SwapPages(notepad, null, () => recipeBook.Open()));
        }

        private void OnRecipeBookVisibility(bool visible)
        {
            if (!visible && view == View.Recipes && state == State.Open) ShowMain();
        }

        private void OpenPage(View target, RectTransform page)
        {
            if (page == null)
            {
                ShowMessage("Halaman ini belum tersedia.");
                return;
            }
            view = target;
            StartCoroutine(SwapPages(notepad, page, null));
        }

        /// <summary>Back to the notepad from any sub-view.</summary>
        public void ShowMain()
        {
            if (state != State.Open || busy || view == View.Main) return;
            RectTransform page = view == View.Settings ? settingsPage : view == View.Calendar ? calendarPage : null;
            bool fromRecipes = view == View.Recipes;
            view = View.Main;
            UIGuard.ClearSelection();
            if (fromRecipes && recipeBook != null && recipeBook.IsOpen) recipeBook.Close();
            StartCoroutine(SwapPages(page, notepad, null));
        }

        private void AskMainMenu()
        {
            if (!SceneTransition.CanLoad(mainMenuScene))
            {
                ShowMessage($"Scene '{mainMenuScene}' belum ada di Build Settings.");
                return;
            }
            if (confirmation == null) LoadMainMenu();
            else confirmation.Show(mainMenuMessage, LoadMainMenu);
        }

        private void LoadMainMenu()
        {
            GamePause.ForceReset();
            if (SceneTransition.TryLoad(mainMenuScene, null, this)) return;
            GamePause.Pause(); // load refused: the menu is still open
        }

        private void AskQuit()
        {
            if (confirmation == null) Quit();
            else confirmation.Show(quitMessage, Quit);
        }

        private void Quit()
        {
            GamePause.ForceReset();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------- Focus ----------

        private void OnPointerFocused(PauseMenuOption option)
        {
            if (state != State.Open || view != View.Main || busy || ConfirmationModal.AnyOpen) return;
            int index = options.IndexOf(option);
            if (index >= 0 && index != focus)
            {
                SetFocus(index, false);
                PlayHover();
            }
        }

        private void MoveFocus(int step)
        {
            if (options.Count == 0) return;
            SetFocus((focus + step + options.Count) % options.Count, false);
            PlayHover();
        }

        // Uses this menu's own Move Clip if one is set, otherwise the shared hover (Resources/GameSounds).
        private void PlayHover()
        {
            if (sfx != null && moveClip != null) sfx.PlayOneShot(moveClip, moveVolume);
            else GameSounds.PlayHover();
        }

        private void SetFocus(int index, bool instant)
        {
            focus = Mathf.Clamp(index, 0, Mathf.Max(0, options.Count - 1));
            for (int i = 0; i < options.Count; i++)
                if (options[i] != null) options[i].SetFocused(i == focus, instant);
        }

        // ---------- Animation ----------

        private IEnumerator SwapPages(RectTransform outgoing, RectTransform incoming, System.Action afterOut)
        {
            busy = true;
            if (outgoing != null)
            {
                yield return Animate(pageDuration * 0.75f, k => outgoing.anchoredPosition = Vector2.LerpUnclamped(Vector2.zero, OffScreen(), k * k));
                outgoing.gameObject.SetActive(false);
            }
            afterOut?.Invoke();
            if (incoming != null)
            {
                incoming.anchoredPosition = OffScreen();
                incoming.gameObject.SetActive(true);
                yield return Animate(pageDuration, k => incoming.anchoredPosition = Vector2.LerpUnclamped(OffScreen(), Vector2.zero, EaseOutCubic(k)));
                if (incoming != notepad)
                {
                    var first = incoming.GetComponentInChildren<Slider>();
                    if (first != null) first.Select();
                }
            }
            busy = false;
        }

        private static IEnumerator Animate(float duration, System.Action<float> step)
        {
            float t = 0f;
            step(0f);
            while (t < duration)
            {
                yield return null;
                t += Mathf.Min(Time.unscaledDeltaTime, 0.05f); // a hitch must not skip the animation
                step(Mathf.Clamp01(t / duration));
            }
            step(1f);
        }

        /// <summary>Just below the screen for any aspect ratio.</summary>
        private Vector2 OffScreen()
        {
            float canvasHeight = canvasRect != null ? canvasRect.rect.height : 1080f;
            return new Vector2(0f, -(canvasHeight * 0.5f + notepad.rect.height * 0.5f + 40f));
        }

        private static float EaseOutCubic(float k) => 1f - Mathf.Pow(1f - k, 3f);

        private static float EaseOutBack(float k)
        {
            const float s = 0.9f; // small overshoot
            float p = k - 1f;
            return 1f + (s + 1f) * p * p * p + s * p * p;
        }

        // ---------- Helpers ----------

        private static void Hide(RectTransform page)
        {
            if (page != null) page.gameObject.SetActive(false);
        }

        private void ShowMessage(string text)
        {
            if (messageText == null)
            {
                Debug.LogWarning("[Pause] " + text, this);
                return;
            }
            if (messageRoutine != null) StopCoroutine(messageRoutine);
            messageRoutine = StartCoroutine(MessageRoutine(text));
        }

        private IEnumerator MessageRoutine(string text)
        {
            messageText.text = text;
            yield return new WaitForSecondsRealtime(3f);
            messageText.text = "";
        }

        private void Play(AudioClip clip, float volume)
        {
            if (sfx != null && clip != null) sfx.PlayOneShot(clip, volume);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (content != null && content == gameObject)
                Debug.LogWarning($"{name}: Content must be a child, not the controller itself.", this);
        }
#endif
    }
}
