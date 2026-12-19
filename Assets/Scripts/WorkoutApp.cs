using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SpineApp
{
    [DefaultExecutionOrder(-1000)]
    public sealed partial class WorkoutApp : MonoBehaviour
    {
        private const float TickVolume = 0.32f;
        private const float FinalVolume = 0.9f;
        private const float PrepSeconds = 5f;
        private const float TransitionSeconds = 5f;
        private const float WorkSeconds = 60f;

        private const float ReferenceWidth = 1080f;
        private const float ReferenceHeight = 1920f;
        private const float SideMargin = 56f;
        private const float HeaderTop = 48f;
        private const float HeaderHeight = 76f;
        private const float CardTop = HeaderTop + HeaderHeight + 24f;
        private const float CardHeight = 500f;
        private const float DescriptionTop = CardTop + CardHeight + 34f;
        private const float DescriptionMargin = 64f;
        private const float StatusBottom = 28f;
        private const float StatusHeight = 330f;
        private const float StatusGap = 24f;
        private const float DescriptionBottom = StatusBottom + StatusHeight + StatusGap;

        private const string FinishMessageText = "Упражнения закончены, ты - молодец!";
        private const string AuthorFooterText = "© Столяров Роман · khorsa.ru";

        private static readonly Color ColorStartBackground = Color.black;
        private static readonly Color ColorBackground = new Color32(10, 16, 22, 255);
        private static readonly Color ColorText = new Color32(239, 243, 246, 255);
        private static readonly Color ColorMuted = new Color32(158, 173, 186, 255);
        private static readonly Color ColorAccent = new Color32(88, 220, 164, 255);
        private static readonly Color ColorButtonText = new Color32(7, 22, 15, 255);
        private static readonly Color ColorCard = new Color32(248, 248, 244, 255);
        private static readonly Color ColorWarning = new Color32(255, 190, 120, 255);

        private Font _font;
        private Sprite _buttonSprite;
        private Sprite _cardSprite;
        private Canvas _canvas;

        private List<Exercise> _exercises;
        private GameObject _startScreen;
        private GameObject _exerciseScreen;
        private GameObject _finishScreen;
        private Button _startButton;
        private Button _closeButton;
        private Text _startErrorText;
        private Text _headerText;
        private Text _descriptionText;
        private Image _exerciseImage;
        private Text _statusHint;
        private Text _statusValue;
        private Text _finishMessage;
        private RectTransform _statusPanel;

        private AudioSource _voiceSource;
        private AudioSource _signalSource;
        private AudioClip _tickClip;
        private AudioClip _finalClip;

        private Coroutine _flowRoutine;
        private bool _running;

        private float _workSeconds = WorkSeconds;
        private float _prepInterval = 1f;
        private int _prepSteps = Mathf.RoundToInt(PrepSeconds);
        private float _transitionSeconds = TransitionSeconds;
        private bool _selfTestMode;
        private float _selfTestAudioSeconds = 0.35f;

        private void Awake()
        {
            ConfigureDevice();

            _font = Resources.Load<Font>("Fonts/LiberationSans");
            if (_font == null)
            {
                Debug.LogError("[Spine] Не удалось загрузить шрифт");
                _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            _exercises = ExerciseLibrary.LoadAll();
            _tickClip = SoundSignalFactory.CreateTick();
            _finalClip = SoundSignalFactory.CreateFinalSignal();
            EnsureAudioListener();
            CreateAudioSources();
            EnsureEventSystem();
            BuildUi();
            ShowStartScreen();

            Debug.Log("[Spine] Приложение запущено. Упражнений: " + _exercises.Count);
            TryEnableSelfTest();
        }

        private void ConfigureDevice()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.orientation = ScreenOrientation.Portrait;
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = false;
            Screen.autorotateToLandscapeRight = false;
        }

        private void EnsureAudioListener()
        {
            if (FindFirstObjectByType<AudioListener>() == null)
            {
                gameObject.AddComponent<AudioListener>();
            }
        }

        private void CreateAudioSources()
        {
            _voiceSource = gameObject.AddComponent<AudioSource>();
            _voiceSource.playOnAwake = false;
            _voiceSource.loop = false;
            _voiceSource.spatialBlend = 0f;
            _voiceSource.volume = 1f;
            _voiceSource.priority = 32;
            _voiceSource.reverbZoneMix = 0f;

            _signalSource = gameObject.AddComponent<AudioSource>();
            _signalSource.playOnAwake = false;
            _signalSource.loop = false;
            _signalSource.spatialBlend = 0f;
            _signalSource.volume = 1f;
            _signalSource.priority = 0;
            _signalSource.reverbZoneMix = 0f;
        }

        private void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null)
            {
                return;
            }

            var eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.transform.SetParent(transform, false);
            eventSystemObject.AddComponent<EventSystem>();
            var inputModule = eventSystemObject.AddComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();
        }

        private void BuildUi()
        {
            var canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.layer = 5;
            canvasObject.transform.SetParent(transform, false);

            _canvas = canvasObject.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;
            _canvas.pixelPerfect = false;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;
            scaler.referencePixelsPerUnit = 100f;

            _buttonSprite = RoundedSpriteFactory.CreateRoundedRectangle(52f, "SpineButton");
            _cardSprite = RoundedSpriteFactory.CreateRoundedRectangle(36f, "SpineCard");

            BuildFinishScreen();
            BuildExerciseScreen();
            BuildStartScreen();
        }

        private GameObject CreateScreen(string name, Color background)
        {
            RectTransform root = UiFactory.CreateRect(name, _canvas.transform);
            UiFactory.Stretch(root);

            var backgroundImage = root.gameObject.AddComponent<Image>();
            backgroundImage.color = background;
            backgroundImage.raycastTarget = false;

            RectTransform safeArea = UiFactory.CreateRect("SafeArea", root);
            UiFactory.Stretch(safeArea);
            safeArea.gameObject.AddComponent<SafeAreaFitter>();

            return root.gameObject;
        }

        private void BuildStartScreen()
        {
            _startScreen = CreateScreen("StartScreen", ColorStartBackground);
            Transform safeArea = _startScreen.transform.Find("SafeArea");

            _startButton = UiFactory.CreateButton(
                "StartButton",
                safeArea,
                "Пуск",
                _font,
                _buttonSprite,
                ColorAccent,
                ColorButtonText,
                new Vector2(560f, 210f),
                92,
                OnStartClicked);

            _startErrorText = UiFactory.CreateText(
                "StartErrorText",
                safeArea,
                _font,
                "Не удалось загрузить упражнения",
                40,
                ColorWarning,
                TextAnchor.MiddleCenter);
            _startErrorText.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            _startErrorText.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _startErrorText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _startErrorText.rectTransform.sizeDelta = new Vector2(920f, 180f);
            _startErrorText.rectTransform.anchoredPosition = new Vector2(0f, 225f);
            _startErrorText.gameObject.SetActive(false);

            AddAuthorFooter(safeArea);
        }

        private void BuildExerciseScreen()
        {
            _exerciseScreen = CreateScreen("ExerciseScreen", ColorBackground);
            Transform safeArea = _exerciseScreen.transform.Find("SafeArea");

            _headerText = UiFactory.CreateText(
                "Header",
                safeArea,
                _font,
                string.Empty,
                40,
                ColorMuted,
                TextAnchor.MiddleCenter);
            RectTransform headerRect = _headerText.rectTransform;
            headerRect.anchorMin = new Vector2(0f, 1f);
            headerRect.anchorMax = new Vector2(1f, 1f);
            headerRect.offsetMin = new Vector2(SideMargin, -(HeaderTop + HeaderHeight));
            headerRect.offsetMax = new Vector2(-SideMargin, -HeaderTop);
            _headerText.horizontalOverflow = HorizontalWrapMode.Overflow;

            RectTransform cardRect = UiFactory.CreateRect("ImageCard", safeArea);
            cardRect.anchorMin = new Vector2(0f, 1f);
            cardRect.anchorMax = new Vector2(1f, 1f);
            cardRect.offsetMin = new Vector2(SideMargin, -(CardTop + CardHeight));
            cardRect.offsetMax = new Vector2(-SideMargin, -CardTop);
            var cardImage = cardRect.gameObject.AddComponent<Image>();
            cardImage.sprite = _cardSprite;
            cardImage.type = Image.Type.Sliced;
            cardImage.color = ColorCard;
            cardImage.raycastTarget = false;

            RectTransform imageRect = UiFactory.CreateRect("ExerciseImage", cardRect);
            UiFactory.Stretch(imageRect, 22f, 22f, 18f, 18f);
            _exerciseImage = imageRect.gameObject.AddComponent<Image>();
            _exerciseImage.color = Color.white;
            _exerciseImage.preserveAspect = true;
            _exerciseImage.type = Image.Type.Simple;
            _exerciseImage.raycastTarget = false;

            _descriptionText = UiFactory.CreateText(
                "Description",
                safeArea,
                _font,
                string.Empty,
                38,
                ColorText,
                TextAnchor.UpperLeft);
            RectTransform descriptionRect = _descriptionText.rectTransform;
            descriptionRect.anchorMin = Vector2.zero;
            descriptionRect.anchorMax = Vector2.one;
            descriptionRect.offsetMin = new Vector2(DescriptionMargin, DescriptionBottom);
            descriptionRect.offsetMax = new Vector2(-DescriptionMargin, -DescriptionTop);
            _descriptionText.lineSpacing = 1.05f;
            _descriptionText.resizeTextForBestFit = true;
            _descriptionText.resizeTextMinSize = 22;
            _descriptionText.resizeTextMaxSize = 38;

            _statusPanel = UiFactory.CreateRect("StatusPanel", safeArea);
            _statusPanel.anchorMin = new Vector2(0f, 0f);
            _statusPanel.anchorMax = new Vector2(1f, 0f);
            _statusPanel.offsetMin = new Vector2(SideMargin, StatusBottom);
            _statusPanel.offsetMax = new Vector2(-SideMargin, StatusBottom + StatusHeight);

            _statusHint = UiFactory.CreateText(
                "StatusHint",
                _statusPanel,
                _font,
                string.Empty,
                46,
                ColorMuted,
                TextAnchor.MiddleCenter);
            _statusValue = UiFactory.CreateText(
                "StatusValue",
                _statusPanel,
                _font,
                string.Empty,
                150,
                ColorText,
                TextAnchor.MiddleCenter);

            _statusHint.gameObject.SetActive(false);
            _statusValue.gameObject.SetActive(false);
        }

        private void BuildFinishScreen()
        {
            _finishScreen = CreateScreen("FinishScreen", ColorBackground);
            Transform safeArea = _finishScreen.transform.Find("SafeArea");

            _finishMessage = UiFactory.CreateText(
                "FinishMessage",
                safeArea,
                _font,
                FinishMessageText,
                64,
                ColorText,
                TextAnchor.MiddleCenter);
            _finishMessage.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            _finishMessage.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _finishMessage.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _finishMessage.rectTransform.sizeDelta = new Vector2(930f, 430f);
            _finishMessage.rectTransform.anchoredPosition = new Vector2(0f, 95f);
            _finishMessage.lineSpacing = 1.08f;
            _finishMessage.resizeTextForBestFit = true;
            _finishMessage.resizeTextMinSize = 38;
            _finishMessage.resizeTextMaxSize = 64;

            _closeButton = UiFactory.CreateButton(
                "CloseButton",
                safeArea,
                "Закрыть",
                _font,
                _buttonSprite,
                ColorAccent,
                ColorButtonText,
                new Vector2(460f, 190f),
                62,
                OnCloseClicked);
            _closeButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -230f);

            AddAuthorFooter(safeArea);
        }

        private void AddAuthorFooter(Transform safeArea)
        {
            Text footer = UiFactory.CreateText(
                "AuthorFooter",
                safeArea,
                _font,
                AuthorFooterText,
                26,
                ColorMuted,
                TextAnchor.MiddleCenter);
            footer.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            footer.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            footer.rectTransform.pivot = new Vector2(0.5f, 0f);
            footer.rectTransform.sizeDelta = new Vector2(920f, 48f);
            footer.rectTransform.anchoredPosition = new Vector2(0f, 24f);
            footer.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        private void ShowOnly(GameObject screen)
        {
            _startScreen.SetActive(screen == _startScreen);
            _exerciseScreen.SetActive(screen == _exerciseScreen);
            _finishScreen.SetActive(screen == _finishScreen);
        }

        private void ShowStartScreen()
        {
            ShowOnly(_startScreen);
            _running = false;
            bool hasExercises = _exercises != null && _exercises.Count > 0;
            _startButton.interactable = hasExercises;
            _startErrorText.gameObject.SetActive(!hasExercises);
        }

        private void OnStartClicked()
        {
            if (_running || _exercises == null || _exercises.Count == 0)
            {
                return;
            }

            _running = true;
            _startButton.interactable = false;
            ShowOnly(_exerciseScreen);
            _flowRoutine = StartCoroutine(RunWorkout());
        }

        private IEnumerator RunWorkout()
        {
            for (int index = 0; index < _exercises.Count; index++)
            {
                Exercise exercise = _exercises[index];
                ShowExercise(exercise);

                Debug.Log("[Spine] Упражнение " + exercise.Number + " (" + (index + 1) + " из " + _exercises.Count + ")");

                _voiceSource.Stop();
                _voiceSource.clip = exercise.Voice;
                SetAudioStatus();
                ReportPhase("audio", exercise.Number);

                if (_selfTestMode)
                {
                    yield return WaitUnscaled(_selfTestAudioSeconds);
                }
                else if (exercise.Voice != null)
                {
                    _voiceSource.Play();
                    yield return null;

                    while (_voiceSource.isPlaying)
                    {
                        yield return null;
                    }

                    _voiceSource.Stop();
                }

                for (int secondsLeft = _prepSteps; secondsLeft >= 1; secondsLeft--)
                {
                    SetPrepStatus(secondsLeft);
                    if (secondsLeft == _prepSteps)
                    {
                        ReportPhase("prep", exercise.Number);
                    }

                    PlayTick();
                    yield return WaitUnscaled(_prepInterval);
                }

                SetTimerStatus(_workSeconds);
                ReportPhase("timer", exercise.Number);
                yield return RunTimer();
                PlayFinalSignal();

                if (index == _exercises.Count - 1)
                {
                    _running = false;
                    _flowRoutine = null;
                    ShowOnly(_finishScreen);
                    ReportPhase("finish", exercise.Number);
                    Debug.Log("[Spine] Упражнения закончены.");
                    yield break;
                }

                Exercise nextExercise = _exercises[index + 1];
                SetTransitionStatus(nextExercise.Number);
                ReportPhase("transition", nextExercise.Number);
                yield return WaitUnscaled(_transitionSeconds);
            }

            _running = false;
            _flowRoutine = null;
        }

        private IEnumerator RunTimer()
        {
            double remaining = _workSeconds;
            int lastShown = -1;

            while (remaining > 0.0)
            {
                int secondsLeft = Mathf.CeilToInt((float)remaining);
                if (secondsLeft != lastShown)
                {
                    lastShown = secondsLeft;
                    SetTimerDisplay(secondsLeft);
                }

                yield return null;
                remaining -= Time.unscaledDeltaTime;
            }

            SetTimerDisplay(0);
        }

        private static IEnumerator WaitUnscaled(float seconds)
        {
            double remaining = seconds;
            while (remaining > 0.0)
            {
                yield return null;
                remaining -= Time.unscaledDeltaTime;
            }
        }

        private void ShowExercise(Exercise exercise)
        {
            _headerText.text = "Упражнение " + exercise.Number + " из " + _exercises.Count;
            _descriptionText.text = exercise.Description;
            _exerciseImage.sprite = exercise.Image;
            _exerciseImage.enabled = exercise.Image != null;
        }

        private void SetAudioStatus()
        {
            ShowSingleStatus("Прослушайте описание", 46, ColorMuted);
        }

        private void SetPrepStatus(int secondsLeft)
        {
            ShowPairStatus(
                "Приготовьтесь",
                secondsLeft.ToString(CultureInfo.InvariantCulture),
                40,
                150,
                ColorMuted,
                ColorText);
        }

        private void SetTimerStatus(float secondsLeft)
        {
            _statusHint.gameObject.SetActive(false);
            _statusValue.gameObject.SetActive(true);
            UiFactory.Stretch(_statusValue.rectTransform);
            _statusValue.fontSize = 156;
            _statusValue.resizeTextForBestFit = false;
            _statusValue.color = ColorAccent;
            _statusValue.text = FormatTime(secondsLeft);
            _statusValue.alignment = TextAnchor.MiddleCenter;
        }

        private void SetTimerDisplay(int secondsLeft)
        {
            _statusValue.text = FormatTime(secondsLeft);
        }

        private void SetTransitionStatus(int nextExerciseNumber)
        {
            ShowSingleStatus("Переход к упражнению № " + nextExerciseNumber, 52, ColorText);
        }

        private void ShowSingleStatus(string text, int fontSize, Color color)
        {
            _statusHint.gameObject.SetActive(true);
            _statusValue.gameObject.SetActive(false);
            UiFactory.Stretch(_statusHint.rectTransform);

            _statusHint.text = text;
            _statusHint.fontSize = fontSize;
            _statusHint.resizeTextForBestFit = true;
            _statusHint.resizeTextMinSize = Mathf.Min(28, fontSize);
            _statusHint.resizeTextMaxSize = fontSize;
            _statusHint.color = color;
            _statusHint.alignment = TextAnchor.MiddleCenter;
        }

        private void ShowPairStatus(
            string hint,
            string value,
            int hintFontSize,
            int valueFontSize,
            Color hintColor,
            Color valueColor)
        {
            _statusHint.gameObject.SetActive(true);
            _statusValue.gameObject.SetActive(true);

            RectTransform hintRect = _statusHint.rectTransform;
            hintRect.anchorMin = new Vector2(0f, 1f);
            hintRect.anchorMax = new Vector2(1f, 1f);
            hintRect.offsetMin = new Vector2(0f, -78f);
            hintRect.offsetMax = Vector2.zero;

            _statusHint.text = hint;
            _statusHint.fontSize = hintFontSize;
            _statusHint.resizeTextForBestFit = false;
            _statusHint.color = hintColor;
            _statusHint.alignment = TextAnchor.MiddleCenter;

            RectTransform valueRect = _statusValue.rectTransform;
            valueRect.anchorMin = new Vector2(0f, 0f);
            valueRect.anchorMax = new Vector2(1f, 1f);
            valueRect.offsetMin = Vector2.zero;
            valueRect.offsetMax = new Vector2(0f, -78f);

            _statusValue.text = value;
            _statusValue.fontSize = valueFontSize;
            _statusValue.resizeTextForBestFit = false;
            _statusValue.color = valueColor;
            _statusValue.alignment = TextAnchor.MiddleCenter;
        }

        private static string FormatTime(float seconds)
        {
            int totalSeconds = Mathf.Max(0, Mathf.CeilToInt(seconds));
            int minutes = totalSeconds / 60;
            int remainingSeconds = totalSeconds % 60;
            return minutes.ToString("00", CultureInfo.InvariantCulture)
                   + ":"
                   + remainingSeconds.ToString("00", CultureInfo.InvariantCulture);
        }

        private void PlayTick()
        {
            if (_tickClip != null)
            {
                _signalSource.PlayOneShot(_tickClip, TickVolume);
            }
        }

        private void PlayFinalSignal()
        {
            if (_finalClip != null)
            {
                _signalSource.PlayOneShot(_finalClip, FinalVolume);
            }
        }

        private void OnCloseClicked()
        {
            _voiceSource.Stop();
            _signalSource.Stop();

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
