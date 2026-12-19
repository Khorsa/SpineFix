using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpineApp
{
    internal enum AppScreen
    {
        Start,
        Exercise,
        Finish,
        Settings,
        Language,
        Complexes,
        ComplexEditor,
        ComplexPicker
    }

    public sealed partial class WorkoutApp
    {
        private void LoadSettingsAndCatalog()
        {
            SettingsStore.TryLoad(out _settings);
            if (_settings == null)
            {
                _settings = new AppSettingsData();
            }

            if (!AppLanguage.IsSupported(_settings.language))
            {
                _settings.language = AppLanguage.DetectSystemLanguage();
            }
            else
            {
                _settings.language = AppLanguage.Normalize(_settings.language);
            }

            _loc = Localization.Load(_settings.language);
            _font = GetFontForLanguage(_settings.language);
            _catalog = ExerciseCatalog.Load(_settings.language);

            NormalizeSettings();
            SaveSettings();
        }

        private void NormalizeSettings()
        {
            _settings.exerciseSeconds = ClampToStep(_settings.exerciseSeconds, DurationMinSeconds, DurationMaxSeconds, DurationStepSeconds);
            _settings.delaySeconds = ClampToStep(_settings.delaySeconds, DelayMinSeconds, DelayMaxSeconds, DelayStepSeconds);
            _settings.schemaVersion = 1;

            if (_settings.complexes == null)
            {
                _settings.complexes = new List<ComplexData>();
            }

            for (int i = _settings.complexes.Count - 1; i >= 0; i--)
            {
                if (_settings.complexes[i] == null)
                {
                    _settings.complexes.RemoveAt(i);
                }
            }

            var knownIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (ComplexData complex in _settings.complexes)
            {
                if (string.IsNullOrEmpty(complex.id) || !knownIds.Add(complex.id))
                {
                    complex.id = NewComplexId();
                    knownIds.Add(complex.id);
                }

                complex.name = (complex.name ?? string.Empty).Trim();
                if (complex.name.Length == 0)
                {
                    complex.name = _loc.Get("new_complex_name");
                }

                if (complex.exerciseIds == null)
                {
                    complex.exerciseIds = new List<string>();
                }

                var seenExercises = new HashSet<string>(StringComparer.Ordinal);
                var cleaned = new List<string>();
                foreach (string exerciseId in complex.exerciseIds)
                {
                    if (string.IsNullOrEmpty(exerciseId) || !seenExercises.Add(exerciseId))
                    {
                        continue;
                    }

                    if (_catalog == null || _catalog.Find(exerciseId) != null)
                    {
                        cleaned.Add(exerciseId);
                    }
                }

                complex.exerciseIds = cleaned;
            }

            if (_settings.complexes.Count == 0)
            {
                _settings.complexes.Add(CreateAllExercisesComplex());
            }

            if (FindComplex(_settings.defaultComplexId) == null)
            {
                _settings.defaultComplexId = _settings.complexes[0].id;
            }
        }

        private ComplexData CreateAllExercisesComplex()
        {
            return CreateComplexWithAllExercises(_loc.Get("default_complex_name"));
        }

        private ComplexData CreateComplexWithAllExercises(string name)
        {
            var complex = new ComplexData
            {
                id = NewComplexId(),
                name = name
            };

            if (_catalog != null)
            {
                foreach (Exercise exercise in _catalog.AllExercises)
                {
                    complex.exerciseIds.Add(exercise.Id);
                }
            }

            return complex;
        }

        private static string NewComplexId()
        {
            return Guid.NewGuid().ToString("N");
        }

        private void SaveSettings()
        {
            SettingsStore.Save(_settings);
        }

        private static int ClampToStep(int value, int min, int max, int step)
        {
            value = Mathf.Clamp(value, min, max);
            value = Mathf.RoundToInt(value / (float)step) * step;
            return Mathf.Clamp(value, min, max);
        }

        private ComplexData FindComplex(string id)
        {
            if (string.IsNullOrEmpty(id) || _settings == null)
            {
                return null;
            }

            for (int i = 0; i < _settings.complexes.Count; i++)
            {
                ComplexData complex = _settings.complexes[i];
                if (complex != null && complex.id == id)
                {
                    return complex;
                }
            }

            return null;
        }

        private void EnsureActiveComplexValid()
        {
            if (FindComplex(_activeComplexId) != null)
            {
                return;
            }

            if (FindComplex(_settings.defaultComplexId) != null)
            {
                _activeComplexId = _settings.defaultComplexId;
            }
            else if (_settings.complexes.Count > 0)
            {
                _activeComplexId = _settings.complexes[0].id;
            }
            else
            {
                _activeComplexId = string.Empty;
            }
        }

        private List<Exercise> ResolveExercises(ComplexData complex)
        {
            var result = new List<Exercise>();
            if (complex == null || _catalog == null)
            {
                return result;
            }

            foreach (string exerciseId in complex.exerciseIds)
            {
                Exercise exercise = _catalog.Find(exerciseId);
                if (exercise != null)
                {
                    result.Add(exercise);
                }
            }

            return result;
        }

        private string ValidateComplexName(string name, string excludedComplexId)
        {
            string trimmed = (name ?? string.Empty).Trim();
            if (trimmed.Length == 0)
            {
                return "complex_name_empty";
            }

            foreach (ComplexData complex in _settings.complexes)
            {
                if (complex == null || complex.id == excludedComplexId)
                {
                    continue;
                }

                if (string.Equals(complex.name, trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    return "complex_name_duplicate";
                }
            }

            return null;
        }

        private string MakeUniqueComplexName(string baseName)
        {
            string candidate = (baseName ?? string.Empty).Trim();
            if (candidate.Length == 0)
            {
                candidate = _loc.Get("new_complex_name");
            }

            if (ValidateComplexName(candidate, null) == null)
            {
                return candidate;
            }

            for (int number = 2; number < 10000; number++)
            {
                string suffix = " " + number.ToString();
                int allowedBaseLength = Mathf.Max(1, NameCharacterLimit - suffix.Length);
                string prefix = candidate.Length > allowedBaseLength ? candidate.Substring(0, allowedBaseLength).TrimEnd() : candidate;
                string attempt = prefix + suffix;
                if (ValidateComplexName(attempt, null) == null)
                {
                    return attempt;
                }
            }

            return candidate;
        }

        private void OnAddComplexButtonClicked()
        {
            ShowNameModal(
                MakeUniqueComplexName(_loc.Get("new_complex_name")),
                candidate => ValidateComplexName(candidate, null),
                CreateComplexFromName);
        }

        private void CreateComplexFromName(string name)
        {
            ComplexData complex = CreateComplexWithAllExercises(name.Trim());
            _settings.complexes.Add(complex);
            SaveSettings();
            OpenComplexEditor(complex.id);
        }

        private void OnEditComplexClicked(string complexId)
        {
            OpenComplexEditor(complexId);
        }

        private void OpenComplexEditor(string complexId)
        {
            if (FindComplex(complexId) == null)
            {
                SetScreen(AppScreen.Complexes);
                return;
            }

            _editingComplexId = complexId;
            SetScreen(AppScreen.ComplexEditor);
        }

        private void OnRenameComplexClicked()
        {
            ComplexData complex = FindComplex(_editingComplexId);
            if (complex == null)
            {
                return;
            }

            ShowNameModal(
                complex.name,
                candidate => ValidateComplexName(candidate, complex.id),
                newName =>
                {
                    complex.name = newName.Trim();
                    SaveSettings();
                    RefreshComplexEditorHeader();
                });
        }

        private void OnSetDefaultComplexClicked(string complexId)
        {
            ComplexData complex = FindComplex(complexId);
            if (complex == null)
            {
                return;
            }

            _settings.defaultComplexId = complex.id;
            _activeComplexId = complex.id;
            SaveSettings();
            RebuildComplexesList();
        }

        private void OnDeleteComplexClicked(string complexId)
        {
            if (_settings.complexes.Count <= 1)
            {
                return;
            }

            ComplexData complex = FindComplex(complexId);
            if (complex == null)
            {
                return;
            }

            ShowConfirmModal(
                _loc.Format("delete_confirm", complex.name),
                _loc.Get("delete"),
                true,
                () => DeleteComplex(complexId),
                null);
        }

        private void DeleteComplex(string complexId)
        {
            if (_settings.complexes.Count <= 1)
            {
                return;
            }

            ComplexData complex = FindComplex(complexId);
            if (complex == null)
            {
                return;
            }

            _settings.complexes.Remove(complex);

            if (_settings.defaultComplexId == complexId)
            {
                _settings.defaultComplexId = _settings.complexes[0].id;
            }

            if (_activeComplexId == complexId)
            {
                _activeComplexId = _settings.defaultComplexId;
            }

            if (_editingComplexId == complexId)
            {
                _editingComplexId = string.Empty;
            }

            EnsureActiveComplexValid();
            SaveSettings();
            RebuildComplexesList();
        }

        private void OnToggleExerciseInEditor(string exerciseId)
        {
            ComplexData complex = FindComplex(_editingComplexId);
            if (complex == null)
            {
                return;
            }

            if (!complex.exerciseIds.Remove(exerciseId))
            {
                complex.exerciseIds.Add(exerciseId);
            }

            SaveSettings();
            RebuildComplexEditorContent();
        }

        private void OnRemoveExerciseFromEditor(string exerciseId)
        {
            ComplexData complex = FindComplex(_editingComplexId);
            if (complex == null)
            {
                return;
            }

            if (complex.exerciseIds.Remove(exerciseId))
            {
                SaveSettings();
                RebuildComplexEditorContent();
            }
        }

        private void OnMoveExerciseInEditor(int currentIndex, int direction)
        {
            ComplexData complex = FindComplex(_editingComplexId);
            if (complex == null)
            {
                return;
            }

            int targetIndex = currentIndex + direction;
            if (currentIndex < 0 || targetIndex < 0 || currentIndex >= complex.exerciseIds.Count || targetIndex >= complex.exerciseIds.Count)
            {
                return;
            }

            string temporary = complex.exerciseIds[currentIndex];
            complex.exerciseIds[currentIndex] = complex.exerciseIds[targetIndex];
            complex.exerciseIds[targetIndex] = temporary;
            SaveSettings();
            RebuildComplexEditorContent();
        }

        private void OnLanguageSelected(string languageCode)
        {
            ChangeLanguage(languageCode);
        }

        private void ChangeLanguage(string languageCode)
        {
            string normalized = AppLanguage.Normalize(languageCode);
            if (_settings.language == normalized)
            {
                SetScreen(AppScreen.Settings);
                return;
            }

            _settings.language = normalized;
            _loc = Localization.Load(normalized);
            _font = GetFontForLanguage(normalized);
            _catalog = ExerciseCatalog.Load(normalized);
            NormalizeSettings();
            EnsureActiveComplexValid();
            SaveSettings();
            RebuildUiAfterLanguageChange();
        }

        private void SelectComplexForRun(string complexId)
        {
            if (FindComplex(complexId) == null)
            {
                return;
            }

            _activeComplexId = complexId;
            SetScreen(AppScreen.Start);
        }

        private void OnExerciseSecondsMinus()
        {
            _settings.exerciseSeconds = ClampToStep(_settings.exerciseSeconds - DurationStepSeconds, DurationMinSeconds, DurationMaxSeconds, DurationStepSeconds);
            SaveSettings();
            RefreshSettingsScreen();
        }

        private void OnExerciseSecondsPlus()
        {
            _settings.exerciseSeconds = ClampToStep(_settings.exerciseSeconds + DurationStepSeconds, DurationMinSeconds, DurationMaxSeconds, DurationStepSeconds);
            SaveSettings();
            RefreshSettingsScreen();
        }

        private void OnDelaySecondsMinus()
        {
            _settings.delaySeconds = ClampToStep(_settings.delaySeconds - DelayStepSeconds, DelayMinSeconds, DelayMaxSeconds, DelayStepSeconds);
            SaveSettings();
            RefreshSettingsScreen();
        }

        private void OnDelaySecondsPlus()
        {
            _settings.delaySeconds = ClampToStep(_settings.delaySeconds + DelayStepSeconds, DelayMinSeconds, DelayMaxSeconds, DelayStepSeconds);
            SaveSettings();
            RefreshSettingsScreen();
        }
    }
}
