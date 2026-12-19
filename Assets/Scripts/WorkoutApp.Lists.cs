using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace SpineApp
{
    public sealed partial class WorkoutApp
    {
        private void RebuildComplexPickerList()
        {
            if (_complexPickerContent == null)
            {
                return;
            }

            ClearChildren(_complexPickerContent);

            foreach (ComplexData complex in _settings.complexes)
            {
                if (complex == null)
                {
                    continue;
                }

                string complexId = complex.id;
                bool selected = complexId == _activeComplexId;
                bool isDefault = complexId == _settings.defaultComplexId;

                Button row = UiFactory.CreateSurfaceButton(
                    "ComplexRow_" + complexId,
                    _complexPickerContent,
                    _buttonMediumSprite,
                    selected ? ColorPanelSelected : ColorPanel,
                    () => SelectComplexForRun(complexId));
                RectTransform rowRect = (RectTransform)row.transform;
                SetLayoutHeight(rowRect, 142f);

                Text name = UiFactory.CreateText("Name", rowRect, _font, complex.name, 36, ColorText, TextAnchor.MiddleLeft);
                FillTopStretchRel(name.rectTransform, 28f, 110f, 12f, 58f);
                name.resizeTextForBestFit = true;
                name.resizeTextMinSize = 24;
                name.resizeTextMaxSize = 36;
                name.horizontalOverflow = HorizontalWrapMode.Wrap;
                name.verticalOverflow = VerticalWrapMode.Truncate;

                Text count = UiFactory.CreateText("Count", rowRect, _font, _loc.Format("exercises_count", CountExercises(complexId)), 26, ColorMuted, TextAnchor.MiddleLeft);
                count.rectTransform.anchorMin = new Vector2(0f, 0f);
                count.rectTransform.anchorMax = new Vector2(0f, 0f);
                count.rectTransform.pivot = new Vector2(0f, 0f);
                count.rectTransform.anchoredPosition = new Vector2(28f, 14f);
                count.rectTransform.sizeDelta = new Vector2(520f, 38f);
                count.horizontalOverflow = HorizontalWrapMode.Overflow;

                if (isDefault)
                {
                    Text marker = UiFactory.CreateText("DefaultMarker", rowRect, _font, _loc.Get("default_marker"), 26, ColorAccent, TextAnchor.MiddleRight);
                    marker.rectTransform.anchorMin = new Vector2(1f, 0f);
                    marker.rectTransform.anchorMax = new Vector2(1f, 0f);
                    marker.rectTransform.pivot = new Vector2(1f, 0f);
                    marker.rectTransform.anchoredPosition = new Vector2(-110f, 14f);
                    marker.rectTransform.sizeDelta = new Vector2(360f, 38f);
                    marker.horizontalOverflow = HorizontalWrapMode.Overflow;
                }

                if (selected)
                {
                    RectTransform checkRect = UiFactory.CreateRect("SelectedCheck", rowRect);
                    Place(checkRect, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -20f), new Vector2(48f, 48f));
                    var check = checkRect.gameObject.AddComponent<Image>();
                    check.sprite = _checkSprite;
                    check.color = ColorAccent;
                    check.preserveAspect = true;
                    check.raycastTarget = false;
                }
            }

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_complexPickerContent);
            _complexPickerContent.anchoredPosition = Vector2.zero;
            _complexPickerScroll.verticalNormalizedPosition = 1f;
        }

        private void RebuildComplexesList()
        {
            if (_complexesContent == null)
            {
                return;
            }

            float oldY = _complexesContent.anchoredPosition.y;
            ClearChildren(_complexesContent);

            bool canDelete = _settings.complexes.Count > 1;

            foreach (ComplexData complex in _settings.complexes)
            {
                if (complex == null)
                {
                    continue;
                }

                string complexId = complex.id;
                bool isDefault = complexId == _settings.defaultComplexId;
                ComplexData captured = complex;

                RectTransform row = CreateListPanel("ComplexRow_" + complexId, _complexesContent, 252f, ColorPanel);

                Text name = UiFactory.CreateText("Name", row, _font, complex.name, 38, ColorText, TextAnchor.MiddleLeft);
                FillTopStretchRel(name.rectTransform, 28f, 28f, 14f, 56f);
                name.resizeTextForBestFit = true;
                name.resizeTextMinSize = 24;
                name.resizeTextMaxSize = 38;
                name.horizontalOverflow = HorizontalWrapMode.Wrap;
                name.verticalOverflow = VerticalWrapMode.Truncate;

                Text count = UiFactory.CreateText("Count", row, _font, _loc.Format("exercises_count", CountExercises(complex.id)), 28, ColorMuted, TextAnchor.MiddleLeft);
                FillTopStretchRel(count.rectTransform, 28f, 600f, 78f, 38f);
                count.horizontalOverflow = HorizontalWrapMode.Overflow;

                if (isDefault)
                {
                    Text marker = UiFactory.CreateText("DefaultMarker", row, _font, _loc.Get("default_marker"), 28, ColorAccent, TextAnchor.MiddleRight);
                    FillTopStretchRel(marker.rectTransform, 600f, 28f, 78f, 38f);
                    marker.horizontalOverflow = HorizontalWrapMode.Overflow;
                }

                Button editButton = UiFactory.CreateButton(
                    "EditButton",
                    row,
                    _loc.Get("edit"),
                    _font,
                    _buttonSmallSprite,
                    ColorPanelLight,
                    ColorText,
                    new Vector2(280f, 86f),
                    32,
                    () => OnEditComplexClicked(complexId));
                Place((RectTransform)editButton.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 16f), new Vector2(280f, 86f));
                UiFactory.FitLabel(editButton, 22, 32);

                if (!isDefault)
                {
                    Button defaultButton = UiFactory.CreateButton(
                        "DefaultButton",
                        row,
                        _loc.Get("set_default"),
                        _font,
                        _buttonSmallSprite,
                        ColorPanelLight,
                        ColorAccent,
                        new Vector2(360f, 86f),
                        30,
                        () => OnSetDefaultComplexClicked(complexId));
                    Place((RectTransform)defaultButton.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(324f, 16f), new Vector2(360f, 86f));
                    UiFactory.FitLabel(defaultButton, 20, 30);
                }

                if (canDelete)
                {
                    Button deleteButton = UiFactory.CreateButton(
                        "DeleteButton",
                        row,
                        _loc.Get("delete"),
                        _font,
                        _buttonSmallSprite,
                        ColorDanger,
                        ColorText,
                        new Vector2(220f, 86f),
                        32,
                        () => OnDeleteComplexClicked(complexId));
                    Place((RectTransform)deleteButton.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 16f), new Vector2(220f, 86f));
                    UiFactory.FitLabel(deleteButton, 22, 32);
                }

                if (captured == null)
                {
                    Debug.LogWarning("[Spine] Пустой комплекс пропущен при отрисовке.");
                }
            }

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_complexesContent);
            float maxY = Mathf.Max(0f, _complexesContent.rect.height - _complexesScroll.viewport.rect.height);
            _complexesContent.anchoredPosition = new Vector2(0f, Mathf.Clamp(oldY, 0f, maxY));
        }

        private void RefreshComplexEditorHeader()
        {
            ComplexData complex = FindComplex(_editingComplexId);
            if (_complexEditorNameText != null)
            {
                _complexEditorNameText.text = complex != null ? complex.name : string.Empty;
            }
        }

        private void RebuildComplexEditorContent()
        {
            if (_complexEditorContent == null)
            {
                return;
            }

            float oldY = _complexEditorContent.anchoredPosition.y;
            ClearChildren(_complexEditorContent);

            ComplexData complex = FindComplex(_editingComplexId);
            if (complex == null)
            {
                AddListText(_complexEditorContent, _loc.Get("catalog_error"), 30, ColorWarning, TextAnchor.MiddleCenter, 80f);
                return;
            }

            if (_catalog == null)
            {
                AddListText(_complexEditorContent, _loc.Get("catalog_error"), 30, ColorWarning, TextAnchor.MiddleCenter, 80f);
            }
            else
            {
                AddListText(_complexEditorContent, _loc.Get("all_program_exercises"), 34, ColorAccent, TextAnchor.MiddleLeft, 58f);

                foreach (ExerciseSection section in _catalog.Sections)
                {
                    AddListText(_complexEditorContent, section.Title, 31, ColorText, TextAnchor.MiddleLeft, 56f);

                    foreach (Exercise exercise in section.Exercises)
                    {
                        string exerciseId = exercise.Id;
                        bool selected = complex.exerciseIds.Contains(exerciseId);
                        Button row = UiFactory.CreateSurfaceButton(
                            "ExerciseRow_" + exerciseId,
                            _complexEditorContent,
                            _buttonSmallSprite,
                            selected ? ColorPanelSelected : ColorPanel,
                            () => OnToggleExerciseInEditor(exerciseId));
                        RectTransform rowRect = (RectTransform)row.transform;
                        SetLayoutHeight(rowRect, 112f);

                        RectTransform checkRect = UiFactory.CreateRect("CheckBox", rowRect);
                        Place(checkRect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(64f, 64f));
                        var box = checkRect.gameObject.AddComponent<Image>();
                        box.sprite = _buttonSmallSprite;
                        box.type = Image.Type.Sliced;
                        box.color = selected ? ColorAccent : ColorPanelLight;
                        box.raycastTarget = false;

                        if (selected)
                        {
                            RectTransform markRect = UiFactory.CreateRect("Check", checkRect);
                            UiFactory.Stretch(markRect, 10f, 10f, 10f, 10f);
                            var mark = markRect.gameObject.AddComponent<Image>();
                            mark.sprite = _checkSprite;
                            mark.color = ColorOnAccent;
                            mark.preserveAspect = true;
                            mark.raycastTarget = false;
                        }

                        Text label = UiFactory.CreateText("Label", rowRect, _font, BuildExerciseLabel(exercise, IsCjkLanguage() ? 30 : 68), 28, ColorText, TextAnchor.MiddleLeft);
                        label.rectTransform.anchorMin = Vector2.zero;
                        label.rectTransform.anchorMax = Vector2.one;
                        label.rectTransform.offsetMin = new Vector2(100f, 6f);
                        label.rectTransform.offsetMax = new Vector2(-20f, -6f);
                        label.resizeTextForBestFit = true;
                        label.resizeTextMinSize = 21;
                        label.resizeTextMaxSize = 28;
                    }
                }
            }

            AddListText(_complexEditorContent, _loc.Format("in_complex", complex.exerciseIds.Count), 34, ColorAccent, TextAnchor.MiddleLeft, 62f);

            if (complex.exerciseIds.Count == 0)
            {
                AddListText(_complexEditorContent, _loc.Get("empty_complex_hint"), 29, ColorMuted, TextAnchor.MiddleLeft, 86f);
            }
            else
            {
                for (int index = 0; index < complex.exerciseIds.Count; index++)
                {
                    string exerciseId = complex.exerciseIds[index];
                    Exercise exercise = _catalog != null ? _catalog.Find(exerciseId) : null;
                    if (exercise == null)
                    {
                        continue;
                    }

                    RectTransform row = CreateListPanel("SelectedRow_" + exerciseId, _complexEditorContent, 116f, ColorPanel);

                    Text label = UiFactory.CreateText("Label", row, _font, BuildExerciseLabel(exercise, IsCjkLanguage() ? 22 : 48), 28, ColorText, TextAnchor.MiddleLeft);
                    label.rectTransform.anchorMin = Vector2.zero;
                    label.rectTransform.anchorMax = Vector2.one;
                    label.rectTransform.offsetMin = new Vector2(18f, 6f);
                    label.rectTransform.offsetMax = new Vector2(-320f, -6f);
                    label.resizeTextForBestFit = true;
                    label.resizeTextMinSize = 21;
                    label.resizeTextMaxSize = 28;

                    int capturedIndex = index;
                    Button upButton = UiFactory.CreateButton(
                        "UpButton",
                        row,
                        "↑",
                        _font,
                        _buttonSmallSprite,
                        ColorPanelLight,
                        ColorText,
                        new Vector2(92f, 92f),
                        40,
                        () => OnMoveExerciseInEditor(capturedIndex, -1));
                    Place((RectTransform)upButton.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-216f, 0f), new Vector2(92f, 92f));
                    upButton.interactable = index > 0;

                    Button downButton = UiFactory.CreateButton(
                        "DownButton",
                        row,
                        "↓",
                        _font,
                        _buttonSmallSprite,
                        ColorPanelLight,
                        ColorText,
                        new Vector2(92f, 92f),
                        40,
                        () => OnMoveExerciseInEditor(capturedIndex, 1));
                    Place((RectTransform)downButton.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-116f, 0f), new Vector2(92f, 92f));
                    downButton.interactable = index < complex.exerciseIds.Count - 1;

                    Button removeButton = UiFactory.CreateButton(
                        "RemoveButton",
                        row,
                        "×",
                        _font,
                        _buttonSmallSprite,
                        ColorDanger,
                        ColorText,
                        new Vector2(92f, 92f),
                        48,
                        () => OnRemoveExerciseFromEditor(exerciseId));
                    Place((RectTransform)removeButton.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(92f, 92f));
                }
            }

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_complexEditorContent);
            float maxY = Mathf.Max(0f, _complexEditorContent.rect.height - _complexEditorScroll.viewport.rect.height);
            _complexEditorContent.anchoredPosition = new Vector2(0f, Mathf.Clamp(oldY, 0f, maxY));
        }

        private IEnumerator ResetComplexEditorScrollNextFrame()
        {
            yield return null;
            if (_complexEditorScroll != null)
            {
                Canvas.ForceUpdateCanvases();
                _complexEditorScroll.StopMovement();
                _complexEditorContent.anchoredPosition = Vector2.zero;
                _complexEditorScroll.verticalNormalizedPosition = 1f;
            }

            yield return null;
            if (_complexEditorScroll != null)
            {
                _complexEditorScroll.StopMovement();
                _complexEditorContent.anchoredPosition = Vector2.zero;
            }
        }

        private int CountExercises(string complexId)
        {
            ComplexData complex = FindComplex(complexId);
            return complex != null && complex.exerciseIds != null ? complex.exerciseIds.Count : 0;
        }

        private bool IsCjkLanguage()
        {
            return _settings != null && (_settings.language == "zh" || _settings.language == "ja");
        }

        private string BuildExerciseLabel(Exercise exercise, int maxDescriptionChars)
        {
            string description = ShortenDescription(exercise.Description, maxDescriptionChars);
            return exercise.SystemNumber.ToString(CultureInfo.InvariantCulture) + ". " + description;
        }

        private static string ShortenDescription(string description, int maxChars)
        {
            if (string.IsNullOrEmpty(description))
            {
                return string.Empty;
            }

            string singleLine = description.Replace("\r\n", " ").Replace('\n', ' ').Replace('\r', ' ');
            while (singleLine.Contains("  "))
            {
                singleLine = singleLine.Replace("  ", " ");
            }

            singleLine = singleLine.Trim();
            if (singleLine.Length <= maxChars)
            {
                return singleLine;
            }

            return singleLine.Substring(0, maxChars).TrimEnd() + "…";
        }

        private RectTransform CreateListPanel(string name, Transform parent, float height, Color color)
        {
            RectTransform row = UiFactory.CreateRect(name, parent);
            var image = row.gameObject.AddComponent<Image>();
            image.sprite = _buttonSmallSprite;
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = false;
            SetLayoutHeight(row, height);
            return row;
        }

        private Text AddListText(Transform parent, string text, int fontSize, Color color, TextAnchor alignment, float height)
        {
            Text label = UiFactory.CreateText("ListText", parent, _font, text, fontSize, color, alignment);
            SetLayoutHeight(label.rectTransform, height);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            return label;
        }

        private static void SetLayoutHeight(RectTransform rectTransform, float height)
        {
            var element = rectTransform.gameObject.GetComponent<LayoutElement>();
            if (element == null)
            {
                element = rectTransform.gameObject.AddComponent<LayoutElement>();
            }

            element.minHeight = height;
            element.preferredHeight = height;
            element.flexibleHeight = 0f;
        }

        private void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.GetChild(i);
                child.SetParent(null, false);
                Destroy(child.gameObject);
            }
        }

        private static void FillTopStretchRel(RectTransform rectTransform, float left, float right, float top, float height)
        {
            rectTransform.anchorMin = new Vector2(0f, 1f);
            rectTransform.anchorMax = new Vector2(1f, 1f);
            rectTransform.pivot = new Vector2(0.5f, 1f);
            rectTransform.offsetMin = new Vector2(left, -(top + height));
            rectTransform.offsetMax = new Vector2(-right, -top);
        }
    }
}
