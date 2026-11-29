using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WaterChaos.Mission;
using WaterChaos.Settings;
using WaterChaos.Sounds;

namespace WaterChaos.UI
{
    /// <summary>
    /// P pauses the game and opens the settings (mouse sensitivity, volume); P again or the button resumes.
    /// While playing, a keyboard key "P" with "Налаштування" under it sits in the bottom right corner.
    /// Pausing itself is done by <see cref="GamePause"/> (time, audio, player controls).
    /// Added at runtime to the object with a <see cref="GamePause"/> in every loaded scene, so scenes need no setup.
    /// </summary>
    [RequireComponent(typeof(GamePause))]
    public sealed class PauseMenuView : MonoBehaviour
    {
        private const int SortingOrder = 300;
        private const int HintSortingOrder = 20;
        private const float KeySize = 54f;
        private const float CardWidth = 640f;
        private const float CardHeight = 460f;
        private const float SliderWidth = 520f;

        private static readonly Color ButtonColor = new Color(0.78f, 0.12f, 0.08f);

        private GamePause _pause;
        private GameObject _root;
        private GameObject _hint;
        private Slider _sensitivity;
        private Slider _volume;
        private Text _sensitivityValue;
        private Text _volumeValue;

        public bool IsOpen => _root != null && _root.activeSelf;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Subscribe()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            AttachToScene();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            AttachToScene();
        }

        private static void AttachToScene()
        {
            GamePause pause = FindAnyObjectByType<GamePause>();
            if (pause != null && pause.GetComponent<PauseMenuView>() == null)
                pause.gameObject.AddComponent<PauseMenuView>();
        }

        private void Awake()
        {
            _pause = GetComponent<GamePause>();
            Build();
            BuildHint();
            _root.SetActive(false);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.pKey.wasPressedThisFrame)
                return;

            if (IsOpen)
                Close();
            else if (!_pause.IsPaused)
                Open();
        }

        private void Open()
        {
            _pause.Pause();
            _sensitivity.SetValueWithoutNotify(GameSettings.MouseSensitivity);
            _volume.SetValueWithoutNotify(GameSettings.Volume);
            ShowValues();
            _root.SetActive(true);
            _hint.SetActive(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Sound.PlayUI(SoundId.UiClick);
        }

        private void Close()
        {
            GameSettings.Save();
            _root.SetActive(false);
            _hint.SetActive(true);
            Sound.PlayUI(SoundId.UiClick);
            // Locks the cursor again.
            _pause.Resume();
        }

        private void OnSensitivityChanged(float value)
        {
            GameSettings.MouseSensitivity = value;
            ShowValues();
        }

        private void OnVolumeChanged(float value)
        {
            GameSettings.Volume = value;
            ShowValues();
        }

        // Sensitivity is shown relative to the default (1.0 = default), volume in percent.
        private void ShowValues()
        {
            _sensitivityValue.text = (GameSettings.MouseSensitivity / GameSettings.DefaultSensitivity).ToString("0.00");
            _volumeValue.text = Mathf.RoundToInt(GameSettings.Volume * 100f) + "%";
        }

        private void Build()
        {
            Canvas canvas = HudWidgets.CreateCanvas(transform, "Pause Menu Canvas", SortingOrder);
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            _root = canvas.gameObject;
            Transform root = canvas.transform;

            Image dim = HudWidgets.CreateImage("Dim", root, Vector2.zero, Vector2.zero, null, new Color(0f, 0f, 0f, 0.6f));
            dim.rectTransform.anchorMin = Vector2.zero;
            dim.rectTransform.anchorMax = Vector2.one;
            dim.raycastTarget = true;

            Sprite rounded = HudWidgets.CreateRoundedSprite(64, 22);
            RectTransform card = HudWidgets.CreateRect("Card", root, Vector2.zero, new Vector2(CardWidth, CardHeight));
            Fill(HudWidgets.CreateImage("Outline", card, Vector2.zero, Vector2.zero, rounded, HudWidgets.AccentColor), 0f);
            Fill(HudWidgets.CreateImage("Inner", card, Vector2.zero, Vector2.zero, rounded, HudWidgets.CardInnerColor), 6f);

            Text title = HudWidgets.CreateText("Title", card, new Vector2(0f, 175f), new Vector2(CardWidth, 60f), 44, TextAnchor.MiddleCenter);
            title.text = "ПАУЗА";
            title.fontStyle = FontStyle.Bold;
            title.color = HudWidgets.AccentColor;
            HudWidgets.AddOutline(title);

            Sprite knob = HudWidgets.CreateCircleSprite(64, 0f);
            _sensitivity = CreateSlider(card, "Чутливість миші", new Vector2(0f, 70f), GameSettings.MinSensitivity,
                GameSettings.MaxSensitivity, rounded, knob, OnSensitivityChanged, out _sensitivityValue);
            _volume = CreateSlider(card, "Гучність", new Vector2(0f, -40f), 0f, 1f, rounded, knob, OnVolumeChanged, out _volumeValue);

            CreateButton(card, "ПРОДОВЖИТИ", new Vector2(0f, -145f), rounded, Close);

            Text hint = HudWidgets.CreateText("Hint", card, new Vector2(0f, -205f), new Vector2(CardWidth, 30f), 18, TextAnchor.MiddleCenter);
            hint.text = "P - продовжити гру";
            hint.color = new Color(1f, 1f, 1f, 0.6f);
        }

        // Keyboard key "P" (rounded square) with "Налаштування" under it, bottom right corner,
        // above the browser's fullscreen button.
        private void BuildHint()
        {
            Canvas canvas = HudWidgets.CreateCanvas(transform, "Pause Hint Canvas", HintSortingOrder);
            _hint = canvas.gameObject;

            RectTransform hint = HudWidgets.CreateRect("Pause Hint", canvas.transform, Vector2.zero, new Vector2(160f, 100f));
            hint.anchorMin = hint.anchorMax = hint.pivot = new Vector2(1f, 0f);
            hint.anchoredPosition = new Vector2(-20f, 60f);

            Sprite rounded = HudWidgets.CreateRoundedSprite(64, 14);
            Vector2 keyPosition = new Vector2(0f, 18f);
            Vector2 keySize = new Vector2(KeySize, KeySize);
            HudWidgets.CreateImage("Key Shadow", hint, keyPosition + new Vector2(0f, -5f), keySize, rounded, HudWidgets.CardShadowColor).type = Image.Type.Sliced;
            HudWidgets.CreateImage("Key Outline", hint, keyPosition, keySize, rounded, HudWidgets.AccentColor).type = Image.Type.Sliced;
            HudWidgets.CreateImage("Key Face", hint, keyPosition, keySize - new Vector2(6f, 6f), rounded, HudWidgets.CardInnerColor).type = Image.Type.Sliced;

            Text key = HudWidgets.CreateText("Key", hint, keyPosition, keySize, 28, TextAnchor.MiddleCenter);
            key.text = "P";
            key.fontStyle = FontStyle.Bold;

            Text label = HudWidgets.CreateText("Label", hint, new Vector2(0f, -30f), new Vector2(200f, 26f), 18, TextAnchor.MiddleCenter);
            label.text = "Налаштування";
            label.fontStyle = FontStyle.Bold;
            HudWidgets.AddOutline(label);
        }

        private static Slider CreateSlider(Transform parent, string label, Vector2 position, float min, float max,
            Sprite rounded, Sprite knob, UnityAction<float> onChanged, out Text valueText)
        {
            Vector2 captionPosition = position + new Vector2(0f, 34f);
            Text caption = HudWidgets.CreateText(label, parent, captionPosition, new Vector2(SliderWidth, 30f), 24, TextAnchor.MiddleLeft);
            caption.text = label;
            caption.fontStyle = FontStyle.Bold;
            valueText = HudWidgets.CreateText(label + " Value", parent, captionPosition, new Vector2(SliderWidth, 30f), 24, TextAnchor.MiddleRight);
            valueText.color = HudWidgets.AccentColor;

            RectTransform root = HudWidgets.CreateRect(label + " Slider", parent, position, new Vector2(SliderWidth, 28f));
            Image track = HudWidgets.CreateImage("Track", root, Vector2.zero, new Vector2(SliderWidth, 12f), rounded, HudWidgets.TrackColor);
            track.type = Image.Type.Sliced;
            track.raycastTarget = true;

            // The slider stretches the fill from the left edge to the value, and puts the knob there.
            RectTransform fillArea = HudWidgets.CreateRect("Fill Area", root, Vector2.zero, new Vector2(SliderWidth, 12f));
            Image fill = HudWidgets.CreateImage("Fill", fillArea, Vector2.zero, Vector2.zero, rounded, HudWidgets.AccentColor);
            fill.type = Image.Type.Sliced;
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.sizeDelta = Vector2.zero;

            RectTransform handleArea = HudWidgets.CreateRect("Handle Area", root, Vector2.zero, new Vector2(SliderWidth - 28f, 28f));
            Image handle = HudWidgets.CreateImage("Handle", handleArea, Vector2.zero, new Vector2(28f, 0f), knob, Color.white);
            handle.raycastTarget = true;

            Slider slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            slider.onValueChanged.AddListener(onChanged);
            return slider;
        }

        private static void CreateButton(Transform parent, string label, Vector2 position, Sprite rounded, UnityAction onClick)
        {
            Image background = HudWidgets.CreateImage(label + " Button", parent, position, new Vector2(340f, 72f), rounded, Color.white);
            background.type = Image.Type.Sliced;
            background.raycastTarget = true;

            Button button = background.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = ButtonColor;
            colors.highlightedColor = new Color(0.95f, 0.3f, 0.12f);
            colors.pressedColor = new Color(0.55f, 0.08f, 0.05f);
            colors.selectedColor = ButtonColor;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.onClick.AddListener(onClick);

            Text text = HudWidgets.CreateText("Label", background.transform, Vector2.zero, new Vector2(340f, 72f), 32, TextAnchor.MiddleCenter);
            text.text = label;
            text.fontStyle = FontStyle.Bold;
        }

        private static void Fill(Image image, float inset)
        {
            image.type = Image.Type.Sliced;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }
    }
}
