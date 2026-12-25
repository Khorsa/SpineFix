using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SpineApp
{
    public sealed partial class WorkoutApp
    {
        private const string BrandTitle = "SPINE FIX";
        private const string AuthorFooterText = "© Столяров Роман · khorsa.ru";
        private const float SideMargin = 52f;
        private const float TopBarTop = 28f;
        private const float TopBarHeight = 96f;
        private const float ContentTop = 148f;
        private const float HeaderTop = 34f;
        private const float HeaderHeight = 84f;
        private const float CardTop = 134f;
        private const float CardHeight = 430f;
        private const float DescriptionTop = CardTop + CardHeight + 26f;
        private const float StatusHeight = 250f;
        private const float ControlsHeight = 118f;
        private const float ControlsBottom = 26f;
        private const float StatusGap = 18f;
        private const float StatusBottom = ControlsBottom + ControlsHeight + StatusGap;
        private const float DescriptionBottom = StatusBottom + StatusHeight + StatusGap;
        private const float FooterHeight = 46f;

        private static readonly Color ColorBackground = new Color32(10, 16, 22, 255);
        private static readonly Color ColorPanel = new Color32(20, 30, 40, 255);
        private static readonly Color ColorPanelLight = new Color32(31, 44, 57, 255);
        private static readonly Color ColorPanelSelected = new Color32(24, 56, 77, 255);
        private static readonly Color ColorText = new Color32(239, 243, 246, 255);
        private static readonly Color ColorMuted = new Color32(157, 172, 186, 255);
        private static readonly Color ColorAccent = new Color32(62, 181, 241, 255);
        private static readonly Color ColorOnAccent = new Color32(5, 18, 28, 255);
        private static readonly Color ColorCard = new Color32(248, 248, 244, 255);
        private static readonly Color ColorWarning = new Color32(255, 190, 120, 255);
        private static readonly Color ColorDanger = new Color32(184, 64, 64, 255);
        private static readonly Color ColorPlaceholder = new Color32(124, 140, 155, 255);

        private void LoadUiAssets()
        {
            _liberationFont = Resources.Load<Font>("Fonts/LiberationSans");
            if (_liberationFont == null)
            {
                _liberationFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            _notoScFont = Resources.Load<Font>("Fonts/NotoSansCJKsc-Regular");
            _notoJpFont = Resources.Load<Font>("Fonts/NotoSansCJKjp-Regular");

            _buttonLargeSprite = RoundedSpriteFactory.CreateRoundedRectangle(48f, "SpineButtonLarge");
            _buttonMediumSprite = RoundedSpriteFactory.CreateRoundedRectangle(28f, "SpineButtonMedium");
            _buttonSmallSprite = RoundedSpriteFactory.CreateRoundedRectangle(18f, "SpineButtonSmall");
            _cardSprite = RoundedSpriteFactory.CreateRoundedRectangle(32f, "SpineCard");
            _fieldSprite = RoundedSpriteFactory.CreateRoundedRectangle(20f, "SpineField");
            _checkSprite = IconSpriteFactory.CreateCheckmark("SpineCheck");

            _appIconTexture = Resources.Load<Texture2D>("Images/AppIcon");
            if (_appIconTexture != null)
            {
                _appIconSprite = Sprite.Create(
                    _appIconTexture,
                    new Rect(0f, 0f, _appIconTexture.width, _appIconTexture.height),
                    new Vector2(0.5f, 0.5f),
                    100f);
                _appIconSprite.name = "AppIconSprite";
            }
        }

        private Font GetFontForLanguage(string language)
        {
            switch (AppLanguage.Normalize(language))
            {
                case "zh":
                    return _notoScFont != null ? _notoScFont : _liberationFont;
                case "ja":
                    return _notoJpFont != null ? _notoJpFont : _liberationFont;
                default:
                    return _liberationFont;
            }
        }

        private void BuildUi()
        {
            if (_canvasObject != null)
            {
                _canvasObject.SetActive(false);
                Destroy(_canvasObject);
            }

            var canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.layer = 5;
            canvasObject.transform.SetParent(transform, false);
            _canvasObject = canvasObject;

            _canvas = canvasObject.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;
            _canvas.pixelPerfect = false;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;
            scaler.referencePixelsPerUnit = 100f;

            BuildStartScreen();
            BuildExerciseScreen();
            BuildFinishScreen();
            BuildSettingsScreen();
            BuildLanguageScreen();
            BuildComplexesScreen();
            BuildComplexEditorScreen();
            BuildComplexPickerScreen();
            BuildConfirmModal();
            BuildNameModal();
        }

        private GameObject CreateScreenRoot(string name, Color background)
        {
            RectTransform root = UiFactory.CreateRect(name, _canvas.transform);
            UiFactory.Stretch(root);
            var image = root.gameObject.AddComponent<Image>();
            image.color = background;
            image.raycastTarget = false;

            RectTransform safeArea = UiFactory.CreateRect("SafeArea", root);
            UiFactory.Stretch(safeArea);
            safeArea.gameObject.AddComponent<SafeAreaFitter>();
            return root.gameObject;
        }

        private static RectTransform GetSafeArea(GameObject screen)
        {
            return (RectTransform)screen.transform.Find("SafeArea");
        }

        private void BuildStartScreen()
        {
            _startScreen = CreateScreenRoot("StartScreen", Color.black);
            RectTransform safe = GetSafeArea(_startScreen);

            if (_appIconSprite != null)
            {
                RectTransform iconRect = UiFactory.CreateRect("AppIcon", safe);
                Place(iconRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 418f), new Vector2(208f, 208f));
                _startIcon = iconRect.gameObject.AddComponent<Image>();
                _startIcon.sprite = _appIconSprite;
                _startIcon.preserveAspect = true;
                _startIcon.raycastTarget = false;
            }

            Text title = UiFactory.CreateText("Title", safe, _font, BrandTitle, 66, ColorText, TextAnchor.MiddleCenter);
            title.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            title.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            title.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            title.rectTransform.anchoredPosition = new Vector2(0f, 268f);
            title.rectTransform.sizeDelta = new Vector2(900f, 90f);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;

            _startButton = UiFactory.CreateButton(
                "StartButton",
                safe,
                _loc.Get("start"),
                _font,
                _buttonLargeSprite,
                ColorAccent,
                ColorOnAccent,
                new Vector2(560f, 210f),
                92,
                OnStartButtonClicked);
            Place((RectTransform)_startButton.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 58f), new Vector2(560f, 210f));

            Text complexLabel = UiFactory.CreateText("ComplexLabel", safe, _font, _loc.Get("complex_label"), 30, ColorMuted, TextAnchor.MiddleCenter);
            complexLabel.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            complexLabel.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            complexLabel.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            complexLabel.rectTransform.anchoredPosition = new Vector2(0f, -84f);
            complexLabel.rectTransform.sizeDelta = new Vector2(860f, 46f);

            Button complexButton = UiFactory.CreateButton(
                "ComplexButton",
                safe,
                " ",
                _font,
                _buttonMediumSprite,
                ColorPanel,
                ColorText,
                new Vector2(860f, 104f),
                36,
                OnComplexSelectorClicked);
            Place((RectTransform)complexButton.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -158f), new Vector2(860f, 104f));
            _startComplexLabel = complexButton.GetComponentInChildren<Text>();
            UiFactory.FitLabel(complexButton, 22, 38);

            _startWarningText = UiFactory.CreateText("WarningText", safe, _font, string.Empty, 31, ColorWarning, TextAnchor.MiddleCenter);
            Place(_startWarningText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -258f), new Vector2(920f, 120f));
            _startWarningText.resizeTextForBestFit = true;
            _startWarningText.resizeTextMinSize = 22;
            _startWarningText.resizeTextMaxSize = 31;
            _startWarningText.lineSpacing = 1.05f;
            _startWarningText.gameObject.SetActive(false);

            Button settingsButton = UiFactory.CreateButton(
                "SettingsButton",
                safe,
                _loc.Get("settings"),
                _font,
                _buttonMediumSprite,
                ColorPanel,
                ColorText,
                new Vector2(430f, 118f),
                42,
                OnSettingsButtonClicked);
            Place((RectTransform)settingsButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-224f, 104f), new Vector2(430f, 118f));
            UiFactory.FitLabel(settingsButton, 26, 44);

            Button exitButton = UiFactory.CreateButton(
                "ExitButton",
                safe,
                _loc.Get("exit"),
                _font,
                _buttonMediumSprite,
                ColorDanger,
                ColorText,
                new Vector2(430f, 118f),
                42,
                OnExitButtonClicked);
            Place((RectTransform)exitButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(224f, 104f), new Vector2(430f, 118f));
            UiFactory.FitLabel(exitButton, 26, 44);

            AddFooter(safe);
        }

        private void BuildExerciseScreen()
        {
            _exerciseScreen = CreateScreenRoot("ExerciseScreen", ColorBackground);
            RectTransform safe = GetSafeArea(_exerciseScreen);

            _headerText = UiFactory.CreateText("Header", safe, _font, string.Empty, 40, ColorMuted, TextAnchor.MiddleCenter);
            FillTopStretch(_headerText.rectTransform, SideMargin, SideMargin, HeaderTop, HeaderHeight);
            _headerText.horizontalOverflow = HorizontalWrapMode.Overflow;

            RectTransform cardRect = UiFactory.CreateRect("ImageCard", safe);
            FillTopStretch(cardRect, SideMargin, SideMargin, CardTop, CardHeight);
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

            _descriptionText = UiFactory.CreateText("Description", safe, _font, string.Empty, 36, ColorText, TextAnchor.UpperLeft);
            RectTransform descriptionRect = _descriptionText.rectTransform;
            descriptionRect.anchorMin = Vector2.zero;
            descriptionRect.anchorMax = Vector2.one;
            descriptionRect.offsetMin = new Vector2(60f, DescriptionBottom);
            descriptionRect.offsetMax = new Vector2(-60f, -DescriptionTop);
            _descriptionText.lineSpacing = 1.05f;
            _descriptionText.resizeTextForBestFit = !IsCjkLanguage();
            _descriptionText.resizeTextMinSize = 20;
            _descriptionText.resizeTextMaxSize = 36;

            _statusPanel = UiFactory.CreateRect("StatusPanel", safe);
            FillBottomStretch(_statusPanel, SideMargin, SideMargin, StatusBottom, StatusHeight);

            _statusHint = UiFactory.CreateText("StatusHint", _statusPanel, _font, string.Empty, 38, ColorMuted, TextAnchor.MiddleCenter);
            _statusValue = UiFactory.CreateText("StatusValue", _statusPanel, _font, string.Empty, 132, ColorText, TextAnchor.MiddleCenter);
            _statusHint.gameObject.SetActive(false);
            _statusValue.gameObject.SetActive(false);

            _pauseButton = UiFactory.CreateButton(
                "PauseButton",
                safe,
                _loc.Get("pause"),
                _font,
                _buttonMediumSprite,
                ColorAccent,
                ColorOnAccent,
                new Vector2(560f, ControlsHeight),
                42,
                OnPauseButtonClicked);
            Place((RectTransform)_pauseButton.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(SideMargin, ControlsBottom), new Vector2(560f, ControlsHeight));
            _pauseButtonLabel = _pauseButton.GetComponentInChildren<Text>();
            UiFactory.FitLabel(_pauseButton, 24, 44);

            _exitButton = UiFactory.CreateButton(
                "ExitButton",
                safe,
                _loc.Get("exit"),
                _font,
                _buttonMediumSprite,
                ColorDanger,
                ColorText,
                new Vector2(398f, ControlsHeight),
                42,
                OnExitButtonClicked);
            Place((RectTransform)_exitButton.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-SideMargin, ControlsBottom), new Vector2(398f, ControlsHeight));
            UiFactory.FitLabel(_exitButton, 24, 44);
        }

        private void BuildFinishScreen()
        {
            _finishScreen = CreateScreenRoot("FinishScreen", ColorBackground);
            RectTransform safe = GetSafeArea(_finishScreen);

            _finishMessageText = UiFactory.CreateText("FinishMessage", safe, _font, _loc.Get("workout_done"), 58, ColorText, TextAnchor.MiddleCenter);
            Place(_finishMessageText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 98f), new Vector2(920f, 410f));
            _finishMessageText.lineSpacing = 1.06f;
            _finishMessageText.resizeTextForBestFit = !IsCjkLanguage();
            _finishMessageText.resizeTextMinSize = 32;
            _finishMessageText.resizeTextMaxSize = 58;

            _closeButton = UiFactory.CreateButton(
                "FinishExitButton",
                safe,
                _loc.Get("exit"),
                _font,
                _buttonLargeSprite,
                ColorAccent,
                ColorOnAccent,
                new Vector2(460f, 180f),
                60,
                OnExitButtonClicked);
            Place((RectTransform)_closeButton.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -232f), new Vector2(460f, 180f));

            AddFooter(safe);
        }

        private void BuildSettingsScreen()
        {
            _settingsScreen = CreateScreenRoot("SettingsScreen", ColorBackground);
            RectTransform safe = GetSafeArea(_settingsScreen);
            CreateTopBar(safe, _loc.Get("settings_title"), () => SetScreen(AppScreen.Start));

            float top = ContentTop;
            Button languageRow = CreateMenuRow(safe, top, 108f, _loc.Get("language"), out _languageValueText, onClick: () => SetScreen(AppScreen.Language));
            _languageButton = languageRow;
            _languageValueText.font = _font;
            top += 108f + 18f;

            BuildStepperPanel(safe, top, _loc.Get("exercise_duration"), out _durationValueText, out _durationMinusButton, out _durationPlusButton, OnExerciseSecondsMinus, OnExerciseSecondsPlus);
            top += 190f + 18f;

            BuildStepperPanel(safe, top, _loc.Get("next_exercise_delay"), out _delayValueText, out _delayMinusButton, out _delayPlusButton, OnDelaySecondsMinus, OnDelaySecondsPlus);
            top += 190f + 18f;

            Button complexesRow = CreateMenuRow(safe, top, 108f, _loc.Get("complexes_title"), out Text arrow, onClick: () => SetScreen(AppScreen.Complexes));
            arrow.text = ">";
            arrow.font = _font;
            _complexesButton = complexesRow;

            AddFooter(safe);
        }

        private Button CreateMenuRow(Transform parent, float top, float height, string label, out Text valueText, Action onClick)
        {
            Button button = UiFactory.CreateSurfaceButton("MenuRow", parent, _buttonMediumSprite, ColorPanel, () => onClick());
            RectTransform rect = (RectTransform)button.transform;
            FillTopStretch(rect, SideMargin, SideMargin, top, height);

            Text left = UiFactory.CreateText("Label", rect, _font, label, 36, ColorText, TextAnchor.MiddleLeft);
            left.rectTransform.anchorMin = Vector2.zero;
            left.rectTransform.anchorMax = Vector2.one;
            left.rectTransform.offsetMin = new Vector2(34f, 0f);
            left.rectTransform.offsetMax = new Vector2(-320f, 0f);

            valueText = UiFactory.CreateText("Value", rect, _font, string.Empty, 34, ColorAccent, TextAnchor.MiddleRight);
            valueText.rectTransform.anchorMin = Vector2.zero;
            valueText.rectTransform.anchorMax = Vector2.one;
            valueText.rectTransform.offsetMin = new Vector2(360f, 0f);
            valueText.rectTransform.offsetMax = new Vector2(-34f, 0f);
            valueText.horizontalOverflow = HorizontalWrapMode.Overflow;
            return button;
        }

        private void BuildStepperPanel(
            Transform parent,
            float top,
            string label,
            out Text valueText,
            out Button minusButton,
            out Button plusButton,
            Action onMinus,
            Action onPlus)
        {
            RectTransform panel = UiFactory.CreateRect("StepperPanel", parent);
            FillTopStretch(panel, SideMargin, SideMargin, top, 190f);
            var background = panel.gameObject.AddComponent<Image>();
            background.sprite = _buttonMediumSprite;
            background.type = Image.Type.Sliced;
            background.color = ColorPanel;
            background.raycastTarget = false;

            Text caption = UiFactory.CreateText("Caption", panel, _font, label, 32, ColorMuted, TextAnchor.MiddleCenter);
            caption.rectTransform.anchorMin = new Vector2(0f, 1f);
            caption.rectTransform.anchorMax = new Vector2(1f, 1f);
            caption.rectTransform.pivot = new Vector2(0.5f, 1f);
            caption.rectTransform.offsetMin = new Vector2(24f, -60f);
            caption.rectTransform.offsetMax = new Vector2(-24f, -14f);

            valueText = UiFactory.CreateText("Value", panel, _font, string.Empty, 50, ColorText, TextAnchor.MiddleCenter);
            Place(valueText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(400f, 88f));
            valueText.fontStyle = FontStyle.Normal;

            minusButton = UiFactory.CreateButton(
                "MinusButton",
                panel,
                "−",
                _font,
                _buttonSmallSprite,
                ColorPanelLight,
                ColorAccent,
                new Vector2(112f, 94f),
                54,
                () => onMinus());
            Place((RectTransform)minusButton.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(30f, 22f), new Vector2(112f, 94f));

            plusButton = UiFactory.CreateButton(
                "PlusButton",
                panel,
                "+",
                _font,
                _buttonSmallSprite,
                ColorPanelLight,
                ColorAccent,
                new Vector2(112f, 94f),
                50,
                () => onPlus());
            Place((RectTransform)plusButton.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-30f, 22f), new Vector2(112f, 94f));
        }

        private void BuildLanguageScreen()
        {
            _languageScreen = CreateScreenRoot("LanguageScreen", ColorBackground);
            RectTransform safe = GetSafeArea(_languageScreen);
            CreateTopBar(safe, _loc.Get("language"), () => SetScreen(AppScreen.Settings));

            for (int i = 0; i < AppLanguage.All.Length; i++)
            {
                string code = AppLanguage.All[i];
                bool selected = code == _settings.language;
                Button row = UiFactory.CreateSurfaceButton("Language_" + code, safe, _buttonMediumSprite, selected ? ColorPanelSelected : ColorPanel, () => OnLanguageSelected(code));
                RectTransform rowRect = (RectTransform)row.transform;
                FillTopStretch(rowRect, SideMargin, SideMargin, ContentTop + i * 126f, 110f);

                Text name = UiFactory.CreateText("Name", rowRect, GetFontForLanguage(code), AppLanguage.NativeName(code), 40, ColorText, TextAnchor.MiddleLeft);
                name.rectTransform.anchorMin = Vector2.zero;
                name.rectTransform.anchorMax = Vector2.one;
                name.rectTransform.offsetMin = new Vector2(34f, 0f);
                name.rectTransform.offsetMax = new Vector2(-120f, 0f);
                name.horizontalOverflow = HorizontalWrapMode.Overflow;

                if (selected)
                {
                    RectTransform checkRect = UiFactory.CreateRect("Check", rowRect);
                    Place(checkRect, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-34f, 0f), new Vector2(54f, 54f));
                    var check = checkRect.gameObject.AddComponent<Image>();
                    check.sprite = _checkSprite;
                    check.color = ColorAccent;
                    check.preserveAspect = true;
                    check.raycastTarget = false;
                }
            }

            AddFooter(safe);
        }

        private void BuildComplexPickerScreen()
        {
            _complexPickerScreen = CreateScreenRoot("ComplexPickerScreen", ColorBackground);
            RectTransform safe = GetSafeArea(_complexPickerScreen);
            CreateTopBar(safe, _loc.Get("select_complex_title"), () => SetScreen(AppScreen.Start));

            _complexPickerScroll = CreateScrollView(safe, out _complexPickerContent);
            RectTransform scrollRect = (RectTransform)_complexPickerScroll.transform;
            scrollRect.anchorMin = Vector2.zero;
            scrollRect.anchorMax = Vector2.one;
            scrollRect.offsetMin = new Vector2(SideMargin, 28f);
            scrollRect.offsetMax = new Vector2(-SideMargin, -ContentTop);
        }

        private void BuildComplexesScreen()
        {
            _complexesScreen = CreateScreenRoot("ComplexesScreen", ColorBackground);
            RectTransform safe = GetSafeArea(_complexesScreen);
            CreateTopBar(safe, _loc.Get("complexes_title"), () => SetScreen(AppScreen.Settings));

            _complexesScroll = CreateScrollView(safe, out _complexesContent);
            RectTransform scrollRect = (RectTransform)_complexesScroll.transform;
            scrollRect.anchorMin = Vector2.zero;
            scrollRect.anchorMax = Vector2.one;
            scrollRect.offsetMin = new Vector2(SideMargin, 166f);
            scrollRect.offsetMax = new Vector2(-SideMargin, -ContentTop);

            _addComplexButton = UiFactory.CreateButton(
                "AddComplexButton",
                safe,
                _loc.Get("add_complex"),
                _font,
                _buttonMediumSprite,
                ColorAccent,
                ColorOnAccent,
                new Vector2(976f, 118f),
                42,
                OnAddComplexButtonClicked);
            RectTransform addRect = (RectTransform)_addComplexButton.transform;
            addRect.anchorMin = new Vector2(0f, 0f);
            addRect.anchorMax = new Vector2(1f, 0f);
            addRect.pivot = new Vector2(0.5f, 0f);
            addRect.offsetMin = new Vector2(SideMargin, 28f);
            addRect.offsetMax = new Vector2(-SideMargin, 146f);
            UiFactory.FitLabel(_addComplexButton, 28, 44);
        }

        private void BuildComplexEditorScreen()
        {
            _complexEditorScreen = CreateScreenRoot("ComplexEditorScreen", ColorBackground);
            RectTransform safe = GetSafeArea(_complexEditorScreen);
            CreateTopBar(safe, _loc.Get("complex_editor_title"), () => SetScreen(AppScreen.Complexes));

            _complexEditorNameText = UiFactory.CreateText("ComplexName", safe, _font, string.Empty, 36, ColorText, TextAnchor.MiddleLeft);
            FillTopStretch(_complexEditorNameText.rectTransform, SideMargin, 370f, 142f, 84f);
            _complexEditorNameText.resizeTextForBestFit = true;
            _complexEditorNameText.resizeTextMinSize = 22;
            _complexEditorNameText.resizeTextMaxSize = 36;

            _renameComplexButton = UiFactory.CreateButton(
                "RenameButton",
                safe,
                _loc.Get("rename"),
                _font,
                _buttonSmallSprite,
                ColorPanel,
                ColorText,
                new Vector2(300f, 84f),
                32,
                OnRenameComplexClicked);
            Place((RectTransform)_renameComplexButton.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-SideMargin, -142f), new Vector2(300f, 84f));
            UiFactory.FitLabel(_renameComplexButton, 22, 32);

            _complexEditorScroll = CreateScrollView(safe, out _complexEditorContent);
            RectTransform scrollRect = (RectTransform)_complexEditorScroll.transform;
            scrollRect.anchorMin = Vector2.zero;
            scrollRect.anchorMax = Vector2.one;
            scrollRect.offsetMin = new Vector2(SideMargin, 26f);
            scrollRect.offsetMax = new Vector2(-SideMargin, -240f);
        }

        private RectTransform CreateTopBar(Transform safe, string title, Action onBack)
        {
            Button back = UiFactory.CreateButton(
                "BackButton",
                safe,
                "<",
                _font,
                _buttonSmallSprite,
                ColorPanel,
                ColorText,
                new Vector2(108f, 96f),
                46,
                () => onBack());
            Place((RectTransform)back.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -TopBarTop), new Vector2(108f, 96f));

            Text titleText = UiFactory.CreateText("Title", safe, _font, title, 46, ColorText, TextAnchor.MiddleCenter);
            FillTopStretch(titleText.rectTransform, 160f, 40f, TopBarTop, TopBarHeight);
            titleText.resizeTextForBestFit = true;
            titleText.resizeTextMinSize = 26;
            titleText.resizeTextMaxSize = 46;
            return titleText.rectTransform;
        }

        private ScrollRect CreateScrollView(Transform parent, out RectTransform content)
        {
            RectTransform scrollRect = UiFactory.CreateRect("ScrollView", parent);
            var background = scrollRect.gameObject.AddComponent<Image>();
            background.color = new Color(0f, 0f, 0f, 0f);
            background.raycastTarget = true;

            var scroll = scrollRect.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.inertia = true;
            scroll.decelerationRate = 0.135f;
            scroll.scrollSensitivity = 28f;

            RectTransform viewport = UiFactory.CreateRect("Viewport", scrollRect);
            UiFactory.Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();

            content = UiFactory.CreateRect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;

            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 0, 10);
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewport;
            scroll.content = content;
            return scroll;
        }

        private void AddFooter(Transform safe)
        {
            Text footer = UiFactory.CreateText("AuthorFooter", safe, _font, AuthorFooterText, 25, ColorMuted, TextAnchor.MiddleCenter);
            footer.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            footer.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            footer.rectTransform.pivot = new Vector2(0.5f, 0f);
            footer.rectTransform.anchoredPosition = new Vector2(0f, 20f);
            footer.rectTransform.sizeDelta = new Vector2(960f, FooterHeight);
            footer.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        private void BuildConfirmModal()
        {
            _confirmModal = CreateModalRoot("ConfirmModal");
            Transform root = _confirmModal.transform;

            RectTransform panel = UiFactory.CreateRect("Panel", root);
            Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(860f, 360f));
            var panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.sprite = _buttonMediumSprite;
            panelImage.type = Image.Type.Sliced;
            panelImage.color = ColorPanelLight;
            panelImage.raycastTarget = true;

            _confirmMessageText = UiFactory.CreateText("Message", panel, _font, string.Empty, 38, ColorText, TextAnchor.MiddleCenter);
            _confirmMessageText.rectTransform.anchorMin = Vector2.zero;
            _confirmMessageText.rectTransform.anchorMax = Vector2.one;
            _confirmMessageText.rectTransform.offsetMin = new Vector2(34f, 130f);
            _confirmMessageText.rectTransform.offsetMax = new Vector2(-34f, -30f);
            _confirmMessageText.resizeTextForBestFit = true;
            _confirmMessageText.resizeTextMinSize = 24;
            _confirmMessageText.resizeTextMaxSize = 38;
            _confirmMessageText.lineSpacing = 1.05f;

            _confirmNoButton = UiFactory.CreateButton(
                "NoButton",
                panel,
                _loc.Get("cancel"),
                _font,
                _buttonMediumSprite,
                ColorPanel,
                ColorText,
                new Vector2(382f, 102f),
                38,
                OnConfirmModalNo);
            Place((RectTransform)_confirmNoButton.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(34f, 28f), new Vector2(382f, 102f));
            _confirmNoLabel = _confirmNoButton.GetComponentInChildren<Text>();
            UiFactory.FitLabel(_confirmNoButton, 24, 38);

            _confirmYesButton = UiFactory.CreateButton(
                "YesButton",
                panel,
                _loc.Get("exit_confirm_action"),
                _font,
                _buttonMediumSprite,
                ColorDanger,
                ColorText,
                new Vector2(382f, 102f),
                38,
                OnConfirmModalYes);
            Place((RectTransform)_confirmYesButton.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-34f, 28f), new Vector2(382f, 102f));
            _confirmYesLabel = _confirmYesButton.GetComponentInChildren<Text>();
            UiFactory.FitLabel(_confirmYesButton, 24, 38);

            _confirmModal.SetActive(false);
        }

        private void BuildNameModal()
        {
            _nameModal = CreateModalRoot("NameModal");
            Transform root = _nameModal.transform;

            RectTransform panel = UiFactory.CreateRect("Panel", root);
            Place(panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -260f), new Vector2(900f, 440f));
            var panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.sprite = _buttonMediumSprite;
            panelImage.type = Image.Type.Sliced;
            panelImage.color = ColorPanelLight;
            panelImage.raycastTarget = true;

            _nameTitleText = UiFactory.CreateText("Title", panel, _font, _loc.Get("complex_name_title"), 38, ColorText, TextAnchor.MiddleCenter);
            _nameTitleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _nameTitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _nameTitleText.rectTransform.offsetMin = new Vector2(24f, -80f);
            _nameTitleText.rectTransform.offsetMax = new Vector2(-24f, -22f);

            RectTransform fieldRect = UiFactory.CreateRect("NameInput", panel);
            Place(fieldRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -92f), new Vector2(836f, 108f));
            var fieldImage = fieldRect.gameObject.AddComponent<Image>();
            fieldImage.sprite = _fieldSprite;
            fieldImage.type = Image.Type.Sliced;
            fieldImage.color = ColorBackground;
            fieldImage.raycastTarget = true;

            _nameInput = fieldRect.gameObject.AddComponent<InputField>();
            _nameInput.lineType = InputField.LineType.SingleLine;
            _nameInput.contentType = InputField.ContentType.Standard;
            _nameInput.characterLimit = NameCharacterLimit;
            _nameInput.targetGraphic = fieldImage;
            _nameInput.caretWidth = 4;
            _nameInput.customCaretColor = true;
            _nameInput.caretColor = ColorText;
            _nameInput.selectionColor = new Color(0.24f, 0.56f, 0.78f, 0.45f);

            Text inputText = UiFactory.CreateText("Text", fieldRect, _font, string.Empty, 40, ColorText, TextAnchor.MiddleLeft);
            inputText.rectTransform.anchorMin = Vector2.zero;
            inputText.rectTransform.anchorMax = Vector2.one;
            inputText.rectTransform.offsetMin = new Vector2(24f, 8f);
            inputText.rectTransform.offsetMax = new Vector2(-24f, -8f);
            inputText.supportRichText = false;
            inputText.verticalOverflow = VerticalWrapMode.Truncate;

            Text placeholder = UiFactory.CreateText("Placeholder", fieldRect, _font, _loc.Get("complex_name_placeholder"), 40, ColorPlaceholder, TextAnchor.MiddleLeft);
            placeholder.rectTransform.anchorMin = Vector2.zero;
            placeholder.rectTransform.anchorMax = Vector2.one;
            placeholder.rectTransform.offsetMin = new Vector2(24f, 8f);
            placeholder.rectTransform.offsetMax = new Vector2(-24f, -8f);
            placeholder.verticalOverflow = VerticalWrapMode.Truncate;

            _nameInput.textComponent = inputText;
            _nameInput.placeholder = placeholder;
            _nameInput.onValueChanged.AddListener(value =>
            {
                if (_nameErrorText != null)
                {
                    _nameErrorText.gameObject.SetActive(false);
                }
            });

            _nameErrorText = UiFactory.CreateText("Error", panel, _font, string.Empty, 26, ColorWarning, TextAnchor.MiddleLeft);
            _nameErrorText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _nameErrorText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _nameErrorText.rectTransform.offsetMin = new Vector2(32f, -236f);
            _nameErrorText.rectTransform.offsetMax = new Vector2(-32f, -200f);
            _nameErrorText.gameObject.SetActive(false);

            _nameCancelButton = UiFactory.CreateButton(
                "CancelButton",
                panel,
                _loc.Get("cancel"),
                _font,
                _buttonMediumSprite,
                ColorPanel,
                ColorText,
                new Vector2(408f, 100f),
                36,
                CloseNameModal);
            Place((RectTransform)_nameCancelButton.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(32f, 28f), new Vector2(408f, 100f));
            UiFactory.FitLabel(_nameCancelButton, 24, 36);

            _nameSaveButton = UiFactory.CreateButton(
                "SaveButton",
                panel,
                _loc.Get("save"),
                _font,
                _buttonMediumSprite,
                ColorAccent,
                ColorOnAccent,
                new Vector2(408f, 100f),
                36,
                OnNameSaveClicked);
            Place((RectTransform)_nameSaveButton.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-32f, 28f), new Vector2(408f, 100f));
            UiFactory.FitLabel(_nameSaveButton, 24, 36);

            _nameModal.SetActive(false);
        }

        private GameObject CreateModalRoot(string name)
        {
            RectTransform root = UiFactory.CreateRect(name, _canvas.transform);
            UiFactory.Stretch(root);
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.72f);
            dim.raycastTarget = true;
            return root.gameObject;
        }

        private static void Place(RectTransform rectTransform, Vector2 anchor, Vector2 pivot, Vector2 anchoredPosition, Vector2 size)
        {
            rectTransform.anchorMin = anchor;
            rectTransform.anchorMax = anchor;
            rectTransform.pivot = pivot;
            rectTransform.anchoredPosition = anchoredPosition;
            rectTransform.sizeDelta = size;
        }

        private static void FillTopStretch(RectTransform rectTransform, float left, float right, float top, float height)
        {
            rectTransform.anchorMin = new Vector2(0f, 1f);
            rectTransform.anchorMax = new Vector2(1f, 1f);
            rectTransform.pivot = new Vector2(0.5f, 1f);
            rectTransform.offsetMin = new Vector2(left, -(top + height));
            rectTransform.offsetMax = new Vector2(-right, -top);
        }

        private static void FillBottomStretch(RectTransform rectTransform, float left, float right, float bottom, float height)
        {
            rectTransform.anchorMin = new Vector2(0f, 0f);
            rectTransform.anchorMax = new Vector2(1f, 0f);
            rectTransform.pivot = new Vector2(0.5f, 0f);
            rectTransform.offsetMin = new Vector2(left, bottom);
            rectTransform.offsetMax = new Vector2(-right, bottom + height);
        }

        private void SetScreen(AppScreen screen)
        {
            _currentScreen = screen;
            _startScreen.SetActive(screen == AppScreen.Start);
            _exerciseScreen.SetActive(screen == AppScreen.Exercise);
            _finishScreen.SetActive(screen == AppScreen.Finish);
            _settingsScreen.SetActive(screen == AppScreen.Settings);
            _languageScreen.SetActive(screen == AppScreen.Language);
            _complexesScreen.SetActive(screen == AppScreen.Complexes);
            _complexEditorScreen.SetActive(screen == AppScreen.ComplexEditor);
            _complexPickerScreen.SetActive(screen == AppScreen.ComplexPicker);

            switch (screen)
            {
                case AppScreen.Start:
                    RefreshStartScreen();
                    break;
                case AppScreen.Settings:
                    RefreshSettingsScreen();
                    break;
                case AppScreen.Complexes:
                    RebuildComplexesList();
                    break;
                case AppScreen.ComplexEditor:
                    if (_complexEditorContent != null)
                    {
                        _complexEditorContent.anchoredPosition = Vector2.zero;
                    }

                    if (_complexEditorScroll != null)
                    {
                        _complexEditorScroll.verticalNormalizedPosition = 1f;
                    }

                    RefreshComplexEditorHeader();
                    RebuildComplexEditorContent();
                    StartCoroutine(ResetComplexEditorScrollNextFrame());
                    break;
                case AppScreen.ComplexPicker:
                    RebuildComplexPickerList();
                    break;
            }
        }

        private void RefreshStartScreen()
        {
            EnsureActiveComplexValid();
            ComplexData complex = FindComplex(_activeComplexId);
            if (_startComplexLabel != null)
            {
                _startComplexLabel.text = complex != null ? complex.name : string.Empty;
            }

            bool canStart = _catalog != null && complex != null && ResolveExercises(complex).Count > 0;
            _startButton.interactable = canStart;

            if (_startWarningText != null)
            {
                if (_catalog == null)
                {
                    _startWarningText.text = _loc.Get("catalog_error");
                    _startWarningText.gameObject.SetActive(true);
                }
                else if (!canStart)
                {
                    _startWarningText.text = _loc.Get("no_exercises_warning");
                    _startWarningText.gameObject.SetActive(true);
                }
                else
                {
                    _startWarningText.gameObject.SetActive(false);
                }
            }
        }

        private void RefreshSettingsScreen()
        {
            if (_durationValueText == null)
            {
                return;
            }

            _durationValueText.text = _loc.Format("seconds_value", _settings.exerciseSeconds);
            _delayValueText.text = _loc.Format("seconds_value", _settings.delaySeconds);
            _durationMinusButton.interactable = _settings.exerciseSeconds > DurationMinSeconds;
            _durationPlusButton.interactable = _settings.exerciseSeconds < DurationMaxSeconds;
            _delayMinusButton.interactable = _settings.delaySeconds > DelayMinSeconds;
            _delayPlusButton.interactable = _settings.delaySeconds < DelayMaxSeconds;

            if (_languageValueText != null)
            {
                _languageValueText.text = AppLanguage.NativeName(_settings.language);
                _languageValueText.font = _font;
            }
        }

        private void UpdatePauseButtonLabel()
        {
            if (_pauseButtonLabel == null)
            {
                return;
            }

            _pauseButtonLabel.text = _loc.Get(_paused ? "resume" : "pause");
        }

        private void ShowExerciseContent(Exercise exercise, int position, int total)
        {
            _headerText.text = _loc.Format("exercise_position", position, total);
            _descriptionText.text = exercise.Description;
            _exerciseImage.sprite = exercise.Image;
            _exerciseImage.enabled = exercise.Image != null;
        }

        private void SetAudioStatus()
        {
            ShowSingleStatus(_loc.Get("listen_description"), 38, ColorMuted);
        }

        private void SetPrepStatus(int secondsLeft)
        {
            ShowPairStatus(
                _loc.Get("get_ready"),
                secondsLeft.ToString(CultureInfo.InvariantCulture),
                34,
                132,
                ColorMuted,
                ColorText);
        }

        private void SetTimerStatus(float secondsLeft)
        {
            _statusHint.gameObject.SetActive(false);
            _statusValue.gameObject.SetActive(true);
            UiFactory.Stretch(_statusValue.rectTransform);
            _statusValue.fontSize = 132;
            _statusValue.resizeTextForBestFit = false;
            _statusValue.color = ColorAccent;
            _statusValue.text = FormatTime(secondsLeft);
            _statusValue.alignment = TextAnchor.MiddleCenter;
        }

        private void SetTimerDisplay(int secondsLeft)
        {
            _statusValue.text = FormatTime(secondsLeft);
        }

        private void SetTransitionStatus(int nextPosition)
        {
            ShowSingleStatus(_loc.Format("transition_to", nextPosition), 44, ColorText);
        }

        private void ShowSingleStatus(string text, int fontSize, Color color)
        {
            _statusHint.gameObject.SetActive(true);
            _statusValue.gameObject.SetActive(false);
            UiFactory.Stretch(_statusHint.rectTransform);

            _statusHint.text = text;
            _statusHint.fontSize = fontSize;
            _statusHint.resizeTextForBestFit = true;
            _statusHint.resizeTextMinSize = Mathf.Min(24, fontSize);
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
            hintRect.offsetMin = new Vector2(0f, -64f);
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
            valueRect.offsetMax = new Vector2(0f, -64f);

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

        private bool IsConfirmModalOpen()
        {
            return _confirmModal != null && _confirmModal.activeSelf;
        }

        private bool IsNameModalOpen()
        {
            return _nameModal != null && _nameModal.activeSelf;
        }

        private void ShowConfirmModal(string message, string yesLabel, bool danger, Action onYes, Action onNo)
        {
            _confirmAction = onYes;
            _confirmCancelAction = onNo;
            _confirmMessageText.text = message;
            _confirmYesLabel.text = yesLabel;
            _confirmNoLabel.text = _loc.Get("cancel");

            Image yesImage = _confirmYesButton.GetComponent<Image>();
            yesImage.color = danger ? ColorDanger : ColorAccent;
            _confirmYesLabel.color = danger ? ColorText : ColorOnAccent;
            _confirmNoLabel.color = ColorText;
            UiFactory.FitLabel(_confirmYesButton, 24, 38);
            UiFactory.FitLabel(_confirmNoButton, 24, 38);

            _confirmModal.SetActive(true);
            _confirmModal.transform.SetAsLastSibling();
        }

        private void CloseConfirmModal()
        {
            if (_confirmModal != null)
            {
                _confirmModal.SetActive(false);
            }
        }

        private void OnConfirmModalYes()
        {
            if (!IsConfirmModalOpen())
            {
                return;
            }

            Action action = _confirmAction;
            _confirmAction = null;
            _confirmCancelAction = null;
            CloseConfirmModal();
            if (action != null)
            {
                action();
            }
        }

        private void OnConfirmModalNo()
        {
            if (!IsConfirmModalOpen())
            {
                return;
            }

            Action action = _confirmCancelAction;
            _confirmAction = null;
            _confirmCancelAction = null;
            CloseConfirmModal();
            if (action != null)
            {
                action();
            }
        }

        private void ShowNameModal(string initialText, Func<string, string> validator, Action<string> onSave)
        {
            _nameValidator = validator;
            _nameCallback = onSave;
            _nameTitleText.text = _loc.Get("complex_name_title");
            _nameInput.text = initialText ?? string.Empty;
            _nameErrorText.gameObject.SetActive(false);
            _nameModal.SetActive(true);
            _nameModal.transform.SetAsLastSibling();
            StartCoroutine(FocusNameInputNextFrame());
        }

        private IEnumerator FocusNameInputNextFrame()
        {
            yield return null;
            if (!IsNameModalOpen())
            {
                yield break;
            }

            _nameInput.ActivateInputField();
            _nameInput.Select();
            yield return null;
            if (!IsNameModalOpen())
            {
                yield break;
            }

            int length = _nameInput.text != null ? _nameInput.text.Length : 0;
            _nameInput.caretPosition = length;
            _nameInput.selectionAnchorPosition = 0;
            _nameInput.selectionFocusPosition = length;
            _nameInput.ForceLabelUpdate();
        }

        private void CloseNameModal()
        {
            if (_nameModal == null || !_nameModal.activeSelf)
            {
                return;
            }

            if (_nameInput != null)
            {
                _nameInput.DeactivateInputField();
            }

            _nameValidator = null;
            _nameCallback = null;
            _nameModal.SetActive(false);
        }

        private void OnNameSaveClicked()
        {
            if (!IsNameModalOpen())
            {
                return;
            }

            string candidate = (_nameInput.text ?? string.Empty).Trim();
            string errorKey = _nameValidator != null ? _nameValidator(candidate) : null;
            if (!string.IsNullOrEmpty(errorKey))
            {
                _nameErrorText.text = _loc.Get(errorKey);
                _nameErrorText.gameObject.SetActive(true);
                return;
            }

            Action<string> callback = _nameCallback;
            CloseNameModal();
            if (callback != null)
            {
                callback(candidate);
            }
        }

        private void RebuildUiAfterLanguageChange()
        {
            BuildUi();
            EnsureActiveComplexValid();
            SetScreen(AppScreen.Settings);
            Resources.UnloadUnusedAssets();
        }
    }
}
