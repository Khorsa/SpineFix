#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace SpineApp
{
    public sealed partial class WorkoutApp
    {
        private readonly List<string> _selfTestFailures = new List<string>();
        private string _selfTestDirectory;
        private bool _selfTestCompleted;
        private bool _selfTestTimedOut;
        private string _selfTestPath;

        private void TryStartSelfTest()
        {
            string[] args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-spineSelfTest") < 0)
            {
                return;
            }

            int directoryIndex = Array.IndexOf(args, "-spineSelfTestDir");
            _selfTestDirectory = directoryIndex >= 0 && directoryIndex + 1 < args.Length
                ? args[directoryIndex + 1]
                : Path.Combine(Application.persistentDataPath, "SpineSelfTest");
            Directory.CreateDirectory(_selfTestDirectory);

            StartCoroutine(SelfTestWatchdog());
            StartCoroutine(SelfTestRoutine());
        }

        private IEnumerator SelfTestWatchdog()
        {
            float deadline = Time.realtimeSinceStartup + 150f;
            while (!_selfTestCompleted && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            if (!_selfTestCompleted)
            {
                Debug.LogError("[SpineSelfTest] TIMEOUT: тест не завершился вовремя.");
                Application.Quit(2);
            }
        }

        private IEnumerator SelfTestRoutine()
        {
            Application.runInBackground = true;
            yield return new WaitForSecondsRealtime(0.3f);

            _selfTestPath = Path.Combine(Application.persistentDataPath, "selftest-settings.dat");
            SettingsStore.OverridePathForTests = _selfTestPath;
            if (File.Exists(_selfTestPath))
            {
                File.Delete(_selfTestPath);
            }

            ResetSelfTestState();
            yield return new WaitForSecondsRealtime(0.3f);

            Check(_catalog != null, "Каталог не загрузился.");
            Check(_catalog != null && _catalog.AllExercises.Count == 15, "Ожидалось 15 упражнений.");
            Check(_catalog != null && _catalog.Sections.Count == 2, "Ожидалось 2 раздела.");
            Check(_catalog != null && _catalog.Sections[0].Exercises.Count == 5 && _catalog.Sections[1].Exercises.Count == 10, "Неверное распределение упражнений по разделам.");

            ComplexData originalDefault = FindComplex(_settings.defaultComplexId);
            Check(originalDefault != null, "Комплекс по умолчанию не создан.");
            Check(originalDefault != null && originalDefault.name == _loc.Get("default_complex_name"), "Неверное имя комплекса по умолчанию.");
            Check(originalDefault != null && originalDefault.exerciseIds.Count == 15, "В комплексе по умолчанию должны быть все упражнения.");
            Check(_settings.exerciseSeconds == 60, "Длительность по умолчанию не 60 секунд.");
            Check(_settings.delaySeconds == 5, "Задержка по умолчанию не 5 секунд.");

            if (_catalog != null)
            {
                foreach (ExerciseSection section in _catalog.Sections)
                {
                    for (int i = 0; i < section.Exercises.Count; i++)
                    {
                        Exercise exercise = section.Exercises[i];
                        Check(exercise.LocalNumber == i + 1, "Нарушена нумерация внутри раздела: " + section.Id);
                        Check(!string.IsNullOrWhiteSpace(exercise.Description), "Пустое описание: " + exercise.Id);
                        Check(exercise.Voice != null, "Нет mp3 описания: " + exercise.Id);
                        Check(exercise.Image != null, "Нет картинки: " + exercise.Id);
                    }
                }

                for (int position = 1; position <= 15; position++)
                {
                    Check(_catalog.GetNumberVoice(position) != null, "Нет mp3 номера для позиции " + position);
                }

                Exercise strengthFirst = _catalog.Find("strength:1");
                Check(
                    strengthFirst != null && BuildExerciseLabel(strengthFirst, 40).StartsWith("1. ", StringComparison.Ordinal),
                    "Нумерация упражнений в разделе должна начинаться с 1.");
            }

            foreach (string language in AppLanguage.All)
            {
                Localization localization = Localization.Load(language);
                Check(localization.Get("start") != "start", "Нет локализации интерфейса: " + language);
                ExerciseCatalog catalog = ExerciseCatalog.Load(language);
                Check(catalog != null && catalog.AllExercises.Count == 15, "Каталог языка " + language + " неполный.");
                if (catalog != null)
                {
                    Check(catalog.Find("stretch:1") != null && catalog.Find("strength:10") != null, "Несовпадение ID упражнений в языке " + language);
                    Check(catalog.GetNumberVoice(15) != null, "Нет аудио номера 15 в языке " + language);
                    Check(catalog.DoneVoice != null, "Нет озвучки завершения занятия в языке " + language);
                }
            }

            Check(_notoScFont != null, "Не загружен шрифт китайского языка.");
            Check(_notoJpFont != null, "Не загружен шрифт японского языка.");

            SaveSettings();
            byte[] fileBytes = File.ReadAllBytes(SettingsStore.FilePath);
            string rawFile = Encoding.UTF8.GetString(fileBytes);
            Check(!rawFile.Contains("exerciseSeconds"), "Файл настроек содержит открытый текст.");
            Check(!rawFile.Contains("complexes"), "Файл настроек содержит открытый текст.");
            Check(!rawFile.Contains(_loc.Get("default_complex_name")), "Файл настроек содержит имя комплекса в открытом виде.");

            AppSettingsData loaded;
            Check(SettingsStore.TryLoad(out loaded), "Зашифрованные настройки не читаются.");
            if (loaded != null)
            {
                Check(loaded.language == "ru" && loaded.exerciseSeconds == 60 && loaded.delaySeconds == 5, "Загруженные настройки не совпадают.");
                Check(loaded.complexes.Count == 1 && loaded.defaultComplexId == loaded.complexes[0].id, "Комплексы не восстановились.");
            }

            Check(FormatTime(60f) == "01:00" && FormatTime(59f) == "00:59" && FormatTime(0f) == "00:00", "Неверный формат таймера.");
            Check(_timerTickClip != null && _timerTickClip != _tickClip, "Секундный тик таймера должен быть отдельным звуком.");

            if (_catalog != null)
            {
                AudioClip numberProbe = _catalog.GetNumberVoice(1);
                if (numberProbe != null)
                {
                    _voiceSource.clip = numberProbe;
                    _voiceSource.Play();
                    yield return null;
                    Check(_voiceSource.isPlaying, "MP3 номера упражнения не воспроизводится.");
                    _voiceSource.Stop();
                }

                Exercise descriptionProbe = _catalog.Find("stretch:1");
                if (descriptionProbe != null && descriptionProbe.Voice != null)
                {
                    _voiceSource.clip = descriptionProbe.Voice;
                    _voiceSource.Play();
                    yield return null;
                    Check(_voiceSource.isPlaying, "MP3 описания упражнения не воспроизводится.");
                    _voiceSource.Stop();
                }
            }

            yield return new WaitForSecondsRealtime(0.25f);
            CaptureSelfTest("01_start");
            yield return new WaitForSecondsRealtime(0.2f);

            SetScreen(AppScreen.Settings);
            yield return new WaitForSecondsRealtime(0.25f);
            Check(_settingsScreen.activeSelf, "Экран настроек не открылся.");
            CaptureSelfTest("02_settings");
            yield return new WaitForSecondsRealtime(0.2f);

            HandleBack();
            yield return null;
            Check(IsConfirmModalOpen() && _confirmMessageText.text == _loc.Get("exit_confirm"), "Системная кнопка «Назад» не открыла подтверждение выхода.");
            OnConfirmModalNo();
            yield return null;
            Check(!IsConfirmModalOpen() && _currentScreen == AppScreen.Settings, "Отмена выхода по «Назад» не вернула на экран настроек.");

            OnExerciseSecondsPlus();
            Check(_settings.exerciseSeconds == 65, "Кнопка «+» не увеличила длительность упражнения.");
            OnExerciseSecondsMinus();
            Check(_settings.exerciseSeconds == 60, "Кнопка «−» не уменьшила длительность упражнения.");
            OnDelaySecondsPlus();
            Check(_settings.delaySeconds == 10, "Кнопка «+» не увеличила задержку.");
            OnDelaySecondsMinus();
            Check(_settings.delaySeconds == 5, "Кнопка «−» не уменьшила задержку.");

            SetScreen(AppScreen.Language);
            yield return new WaitForSecondsRealtime(0.25f);
            CaptureSelfTest("03_language_ru");
            yield return new WaitForSecondsRealtime(0.2f);

            SetScreen(AppScreen.Complexes);
            yield return new WaitForSecondsRealtime(0.25f);
            CaptureSelfTest("04_complexes_one");
            yield return new WaitForSecondsRealtime(0.2f);

            OpenComplexEditor(_settings.defaultComplexId);
            yield return new WaitForSecondsRealtime(0.3f);
            _complexEditorScroll.verticalNormalizedPosition = 1f;
            yield return new WaitForSecondsRealtime(0.4f);
            yield return new WaitForEndOfFrame();
            yield return null;
            yield return new WaitForEndOfFrame();
            CaptureSelfTest("05_editor_default_top");
            if (_complexEditorScroll != null)
            {
                _complexEditorScroll.verticalNormalizedPosition = 0f;
            }
            yield return new WaitForSecondsRealtime(0.4f);
            yield return new WaitForEndOfFrame();
            yield return null;
            yield return new WaitForEndOfFrame();
            CaptureSelfTest("06_editor_default_bottom");
            yield return new WaitForSecondsRealtime(0.2f);

            SetScreen(AppScreen.ComplexPicker);
            yield return new WaitForSecondsRealtime(0.25f);
            CaptureSelfTest("07_complex_picker");
            yield return new WaitForSecondsRealtime(0.2f);

            SetScreen(AppScreen.Start);
            yield return new WaitForSecondsRealtime(0.2f);

            ShowNameModal(
                MakeUniqueComplexName("Проверка"),
                candidate => ValidateComplexName(candidate, null),
                CreateComplexFromName);
            yield return new WaitForSecondsRealtime(0.3f);
            Check(IsNameModalOpen(), "Окно ввода имени не открылось.");
            CaptureSelfTest("08_name_modal");
            yield return new WaitForSecondsRealtime(0.15f);
            OnNameSaveClicked();
            yield return new WaitForSecondsRealtime(0.25f);

            Check(_settings.complexes.Count == 2, "Новый комплекс не создан.");
            ComplexData testComplex = null;
            foreach (ComplexData item in _settings.complexes)
            {
                if (item.name == "Проверка")
                {
                    testComplex = item;
                }
            }

            Check(testComplex != null, "Не найден созданный комплекс.");
            Check(_currentScreen == AppScreen.ComplexEditor, "После создания не открылся редактор.");
            if (testComplex != null)
            {
                string testComplexId = testComplex.id;
                Check(testComplex.exerciseIds.Count == 15, "Новый комплекс должен изначально содержать все упражнения.");
                foreach (Exercise exercise in _catalog.AllExercises)
                {
                    Check(testComplex.exerciseIds.Contains(exercise.Id), "В новом комплексе не отмечено упражнение " + exercise.Id);
                }

                OnToggleExerciseInEditor("stretch:1");
                Check(complexCount(testComplexId) == 14 && !testComplex.exerciseIds.Contains("stretch:1"), "Снятие упражнения в новом комплексе не сработало.");
                OnToggleExerciseInEditor("stretch:1");
                Check(complexCount(testComplexId) == 15 && testComplex.exerciseIds.Contains("stretch:1"), "Возврат упражнения в новом комплексе не сработал.");

                foreach (Exercise exercise in _catalog.AllExercises)
                {
                    if (exercise.Id != "stretch:1" && exercise.Id != "strength:1")
                    {
                        OnToggleExerciseInEditor(exercise.Id);
                    }
                }

                Check(complexCount(testComplexId) == 2, "Не удалось оставить в тестовом комплексе два упражнения.");
                if (complexIds(testComplexId) == "strength:1,stretch:1")
                {
                    OnMoveExerciseInEditor(0, 1);
                }

                Check(complexIds(testComplexId) == "stretch:1,strength:1", "Порядок упражнений не подготовлен.");
                OnMoveExerciseInEditor(1, -1);
                Check(complexIds(testComplexId) == "strength:1,stretch:1", "Сортировка упражнений не сработала.");
                OnMoveExerciseInEditor(0, 1);
                Check(complexIds(testComplexId) == "stretch:1,strength:1", "Обратная сортировка не сработала.");
                OnRemoveExerciseFromEditor("stretch:1");
                Check(complexCount(testComplexId) == 1, "Удаление упражнения из комплекса не сработало.");
                OnToggleExerciseInEditor("stretch:1");

                OnRenameComplexClicked();
                yield return new WaitForSecondsRealtime(0.15f);
                _nameInput.text = "Проверка 2";
                OnNameSaveClicked();
                yield return new WaitForSecondsRealtime(0.2f);
                Check(FindComplex(testComplexId).name == "Проверка 2", "Переименование комплекса не сработало.");

                ShowNameModal(
                    _loc.Get("default_complex_name"),
                    candidate => ValidateComplexName(candidate, null),
                    null);
                yield return new WaitForSecondsRealtime(0.15f);
                OnNameSaveClicked();
                Check(IsNameModalOpen() && _nameErrorText.gameObject.activeSelf, "Проверка уникальности имени не сработала.");
                CaptureSelfTest("09_name_duplicate");
                yield return new WaitForSecondsRealtime(0.15f);
                CloseNameModal();
                yield return null;

                OnSetDefaultComplexClicked(testComplexId);
                Check(_settings.defaultComplexId == testComplexId, "Комплекс не стал комплексом по умолчанию.");
                Check(_activeComplexId == testComplexId, "Выбранный комплекс не переключился на новый по умолчанию.");

                SetScreen(AppScreen.Complexes);
                yield return new WaitForSecondsRealtime(0.25f);
                CaptureSelfTest("10_complexes_two");
                yield return new WaitForSecondsRealtime(0.2f);
                SetScreen(AppScreen.Start);
                yield return new WaitForSecondsRealtime(0.2f);
                CaptureSelfTest("11_start_test_complex");
                yield return new WaitForSecondsRealtime(0.2f);

                _settings.exerciseSeconds = 6;
                _settings.delaySeconds = 1;
                _prepSteps = 5;
                _prepInterval = 0.1f;
                _testMode = true;
                _testAudioSeconds = 0.2f;
                _activeComplexId = testComplexId;

                yield return RunSelfTestWorkout();

                if (_selfTestTimedOut)
                {
                    FinishSelfTest(false);
                    yield break;
                }

                yield return RunSelfTestLanguages();

                ChangeLanguage("ru");
                yield return new WaitForSecondsRealtime(0.25f);
                SetScreen(AppScreen.Start);
                yield return new WaitForSecondsRealtime(0.2f);

                OnDeleteComplexClicked(testComplexId);
                yield return new WaitForSecondsRealtime(0.2f);
                Check(IsConfirmModalOpen(), "Подтверждение удаления не открылось.");
                CaptureSelfTest("20_delete_confirm");
                yield return new WaitForSecondsRealtime(0.15f);
                OnConfirmModalYes();
                yield return new WaitForSecondsRealtime(0.2f);
                Check(_settings.complexes.Count == 1, "Комплекс не удалился.");
                Check(_settings.defaultComplexId == originalDefault.id, "После удаления не восстановился прежний комплекс по умолчанию.");
                Check(_activeComplexId == originalDefault.id, "После удаления не восстановился выбранный комплекс.");
            }

            _selfTestCompleted = true;
            bool success = _selfTestFailures.Count == 0;
            Debug.Log("[SpineSelfTest] RESULT=" + (success ? "PASS" : "FAIL") + "; failures=" + _selfTestFailures.Count);
            for (int i = 0; i < _selfTestFailures.Count; i++)
            {
                Debug.LogError("[SpineSelfTest] FAIL: " + _selfTestFailures[i]);
            }

            Application.Quit(success ? 0 : 2);
        }

        private void ResetSelfTestState()
        {
            _running = false;
            _paused = false;
            _testMode = false;
            _settings = new AppSettingsData { language = "ru" };
            _loc = Localization.Load("ru");
            _font = GetFontForLanguage("ru");
            _catalog = ExerciseCatalog.Load("ru");
            NormalizeSettings();
            _activeComplexId = _settings.defaultComplexId;
            SaveSettings();
            BuildUi();
            SetScreen(AppScreen.Start);
        }

        private IEnumerator RunSelfTestWorkout()
        {
            SetScreen(AppScreen.Start);
            yield return new WaitForSecondsRealtime(0.2f);
            OnStartButtonClicked();
            yield return null;
            Check(_running && _currentScreen == AppScreen.Exercise, "Запуск занятия не сработал.");

            yield return WaitSelfTestUntil(
                () => _statusHint.gameObject.activeSelf && _statusHint.text == _loc.Get("listen_description"),
                10f,
                "Не дождались фазы прослушивания.");
            if (_selfTestTimedOut)
            {
                yield break;
            }

            CaptureSelfTest("12_workout_audio");
            yield return new WaitForSecondsRealtime(0.15f);

            yield return WaitSelfTestUntil(
                () => _statusHint.gameObject.activeSelf && _statusHint.text == _loc.Get("get_ready"),
                10f,
                "Не дождались фазы подготовки.");
            if (_selfTestTimedOut)
            {
                yield break;
            }

            CaptureSelfTest("13_workout_prep");
            yield return new WaitForSecondsRealtime(0.1f);

            yield return WaitSelfTestUntil(
                () => _statusValue.gameObject.activeSelf && _statusValue.text.Contains(":"),
                15f,
                "Таймер не запустился.");
            if (_selfTestTimedOut)
            {
                yield break;
            }

            CaptureSelfTest("14_workout_timer");
            yield return new WaitForSecondsRealtime(0.25f);

            string timerBeforeDialog = _statusValue.text;
            RequestExit();
            Check(_paused, "Открытие подтверждения выхода не поставило занятие на паузу.");
            Check(IsConfirmModalOpen(), "Подтверждение выхода не открылось.");
            Check(_confirmMessageText.text == _loc.Get("exit_confirm"), "Неверный текст подтверждения выхода.");
            CaptureSelfTest("15_exit_confirm");
            yield return new WaitForSecondsRealtime(0.25f);
            Check(_statusValue.text == timerBeforeDialog, "Таймер шёл во время подтверждения выхода.");
            OnConfirmModalNo();
            Check(!_paused, "После отмены выхода занятие не продолжилось.");
            Check(!IsConfirmModalOpen(), "Подтверждение выхода не закрылось.");
            yield return null;

            yield return new WaitForSecondsRealtime(0.2f);
            string timerBeforePause = _statusValue.text;
            OnPauseButtonClicked();
            Check(_paused, "Кнопка паузы не остановила занятие.");
            Check(_pauseButtonLabel.text == _loc.Get("resume"), "Надпись кнопки не сменилась на «Продолжить».");
            yield return new WaitForSecondsRealtime(0.6f);
            Check(_statusValue.text == timerBeforePause, "Таймер шёл во время паузы.");
            CaptureSelfTest("16_paused");
            yield return new WaitForSecondsRealtime(0.1f);
            OnPauseButtonClicked();
            Check(!_paused, "Кнопка продолжения не возобновила занятие.");
            Check(_pauseButtonLabel.text == _loc.Get("pause"), "Надпись кнопки не сменилась на «Пауза».");

            string transitionText = _loc.Get("transition_to");
            int placeholderIndex = transitionText.IndexOf('{');
            if (placeholderIndex > 0)
            {
                transitionText = transitionText.Substring(0, placeholderIndex);
            }

            yield return WaitSelfTestUntil(
                () => _statusHint.gameObject.activeSelf && _statusHint.text.StartsWith(transitionText, StringComparison.Ordinal),
                20f,
                "Не дождались перехода ко второму упражнению.");
            if (_selfTestTimedOut)
            {
                yield break;
            }

            Check(_statusHint.text == _loc.Format("transition_to", 2), "Неверный номер упражнения в переходе.");
            CaptureSelfTest("17_transition");
            yield return new WaitForSecondsRealtime(0.1f);

            yield return WaitSelfTestUntil(
                () => _headerText.text == _loc.Format("exercise_position", 2, 2),
                10f,
                "Второе упражнение не запустилось.");
            if (_selfTestTimedOut)
            {
                yield break;
            }

            yield return WaitSelfTestUntil(
                () => _currentScreen == AppScreen.Finish,
                20f,
                "Не дождались финального экрана.");
            if (_selfTestTimedOut)
            {
                yield break;
            }

            Check(_finishMessageText.text == _loc.Get("workout_done"), "Неверный текст финала.");
            Check(_pauseButtonLabel.text == _loc.Get("pause"), "Кнопка паузы не сброшена после финала.");
            Check(!_running, "После финала занятие всё ещё считается активным.");
            Check(
                _closeButton != null && _closeButton.GetComponentInChildren<Text>().text == _loc.Get("exit"),
                "На финальном экране должна быть кнопка «Выход».");
            yield return null;
            Check(
                _catalog != null && _voiceSource.clip == _catalog.DoneVoice && _voiceSource.isPlaying,
                "Озвучка завершения занятия не воспроизводится.");
            CaptureSelfTest("18_finish");
            yield return new WaitForSecondsRealtime(0.2f);
            _voiceSource.Stop();
            _voiceSource.clip = null;
        }

        private IEnumerator RunSelfTestLanguages()
        {
            ChangeLanguage("en");
            yield return new WaitForSecondsRealtime(0.25f);
            Check(_settings.language == "en", "Английский язык не сохранился.");
            SetScreen(AppScreen.Start);
            yield return new WaitForSecondsRealtime(0.25f);
            CaptureSelfTest("19_start_en");
            yield return new WaitForSecondsRealtime(0.15f);

            ChangeLanguage("zh");
            yield return new WaitForSecondsRealtime(0.3f);
            Check(_settings.language == "zh", "Китайский язык не сохранился.");
            Check(_font == _notoScFont, "Для китайского языка не выбран шрифт Noto SC.");
            SetScreen(AppScreen.Start);
            yield return new WaitForSecondsRealtime(0.25f);
            CaptureSelfTest("20_start_zh");
            yield return new WaitForSecondsRealtime(0.15f);
            SetScreen(AppScreen.Settings);
            yield return new WaitForSecondsRealtime(0.25f);
            CaptureSelfTest("21_settings_zh");
            yield return new WaitForSecondsRealtime(0.15f);
            SetScreen(AppScreen.Language);
            yield return new WaitForSecondsRealtime(0.25f);
            CaptureSelfTest("22_language_zh");
            yield return new WaitForSecondsRealtime(0.15f);
            yield return ShowSelfTestExerciseScreen("23_workout_zh");

            SetScreen(AppScreen.Finish);
            yield return new WaitForSecondsRealtime(0.25f);
            Check(_finishMessageText.text == _loc.Get("workout_done"), "Неверный текст финала на китайском.");
            CaptureSelfTest("23a_finish_zh");
            yield return new WaitForSecondsRealtime(0.15f);
            SetScreen(AppScreen.Start);
            yield return new WaitForSecondsRealtime(0.2f);

            ChangeLanguage("ja");
            yield return new WaitForSecondsRealtime(0.3f);
            Check(_settings.language == "ja", "Японский язык не сохранился.");
            Check(_font == _notoJpFont, "Для японского языка не выбран шрифт Noto JP.");
            SetScreen(AppScreen.Start);
            yield return new WaitForSecondsRealtime(0.25f);
            CaptureSelfTest("24_start_ja");
            yield return new WaitForSecondsRealtime(0.15f);
            yield return ShowSelfTestExerciseScreen("25_workout_ja");

            ChangeLanguage("ru");
            yield return new WaitForSecondsRealtime(0.25f);
            Check(_settings.language == "ru", "Русский язык не восстановился.");
        }

        private IEnumerator ShowSelfTestExerciseScreen(string screenshotName)
        {
            if (_catalog != null && _catalog.AllExercises.Count > 3)
            {
                ShowExerciseContent(_catalog.AllExercises[3], 1, 2);
                SetAudioStatus();
                SetScreen(AppScreen.Exercise);
                yield return new WaitForSecondsRealtime(0.3f);
                CaptureSelfTest(screenshotName);
                yield return new WaitForSecondsRealtime(0.15f);
                SetScreen(AppScreen.Start);
                yield return new WaitForSecondsRealtime(0.2f);
            }
        }

        private int complexCount(string complexId)
        {
            ComplexData complex = FindComplex(complexId);
            return complex != null ? complex.exerciseIds.Count : -1;
        }

        private string complexIds(string complexId)
        {
            ComplexData complex = FindComplex(complexId);
            return complex != null ? string.Join(",", complex.exerciseIds.ToArray()) : string.Empty;
        }

        private IEnumerator WaitSelfTestUntil(Func<bool> condition, float timeoutSeconds, string failureMessage)
        {
            float deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup >= deadline)
                {
                    _selfTestTimedOut = true;
                    Check(false, failureMessage);
                    yield break;
                }

                yield return null;
            }
        }

        private void Check(bool condition, string message)
        {
            if (condition)
            {
                return;
            }

            _selfTestFailures.Add(message);
            Debug.LogError("[SpineSelfTest] CHECK FAILED: " + message);
        }

        private void CaptureSelfTest(string fileName)
        {
            string path = Path.Combine(_selfTestDirectory, fileName + ".png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("[SpineSelfTest] screenshot " + path);
        }

        private void FinishSelfTest(bool success)
        {
            _selfTestCompleted = true;
            Debug.Log("[SpineSelfTest] ABORTED; failures=" + _selfTestFailures.Count);
            Application.Quit(success ? 0 : 2);
        }
    }
}
#else
namespace SpineApp
{
    public sealed partial class WorkoutApp
    {
        private void TryStartSelfTest()
        {
        }
    }
}
#endif
