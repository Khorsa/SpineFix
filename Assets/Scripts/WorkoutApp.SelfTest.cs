#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SpineApp
{
    public sealed partial class WorkoutApp
    {
        private Action<string, int> _phaseCallback;
        private string _selfTestDirectory;
        private readonly List<string> _selfTestPhases = new List<string>();
        private readonly List<string> _selfTestFailures = new List<string>();
        private bool _selfTestFinished;
        private bool _selfTestCapturedAudio;
        private bool _selfTestCapturedAudioSecond;
        private bool _selfTestCapturedPrep;
        private bool _selfTestCapturedTimer;
        private bool _selfTestCapturedTransition;
        private bool _selfTestCapturedFinish;
        private string _selfTestFirstHeader = string.Empty;
        private string _selfTestAudioLabel = string.Empty;

        private void ReportPhase(string phase, int exerciseNumber)
        {
            Action<string, int> callback = _phaseCallback;
            if (callback != null)
            {
                callback(phase, exerciseNumber);
            }
        }

        private void TryEnableSelfTest()
        {
            string[] args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-spineSelfTest") < 0)
            {
                return;
            }

            _selfTestMode = true;
            _workSeconds = 3f;
            _prepInterval = 0.15f;
            _prepSteps = 5;
            _transitionSeconds = 0.45f;
            _selfTestAudioSeconds = 0.35f;

            int directoryIndex = Array.IndexOf(args, "-spineSelfTestDir");
            _selfTestDirectory = directoryIndex >= 0 && directoryIndex + 1 < args.Length
                ? args[directoryIndex + 1]
                : Path.Combine(Application.persistentDataPath, "SpineSelfTest");
            Directory.CreateDirectory(_selfTestDirectory);

            _phaseCallback = OnSelfTestPhase;
            Debug.Log("[SpineSelfTest] mode enabled; screenshots: " + _selfTestDirectory);
            StartCoroutine(SelfTestRoutine());
        }

        private IEnumerator SelfTestRoutine()
        {
            yield return new WaitForSecondsRealtime(0.8f);

            Debug.Log("[SpineSelfTest] booted; exercises=" + _exercises.Count);
            SelfTestCheck(_startScreen.activeSelf, "Стартовый экран должен быть активен.");
            SelfTestCheck(_startButton.interactable, "Кнопка «Пуск» должна быть доступна.");
            SelfTestCheck(_finishMessage.text == FinishMessageText, "Текст финального экрана изменён.");
            SelfTestCheck(_exercises.Count > 0, "Упражнения не загрузились.");
            SelfTestCheck(FormatTime(60f) == "01:00", "Формат 60 секунд.");
            SelfTestCheck(FormatTime(59f) == "00:59", "Формат 59 секунд.");
            SelfTestCheck(FormatTime(0f) == "00:00", "Формат 0 секунд.");
            SelfTestCheck(Screen.sleepTimeout == SleepTimeout.NeverSleep, "Экран не должен гаснуть.");
            SelfTestCheck(_startButton.GetComponentInChildren<Text>() != null, "У «Пуск» нет подписи.");
            SelfTestCheck(_closeButton.GetComponentInChildren<Text>() != null, "У «Закрыть» нет подписи.");

            for (int i = 0; i < _exercises.Count; i++)
            {
                Exercise exercise = _exercises[i];
                SelfTestCheck(exercise.Number == i + 1, "Нарушен порядок упражнений.");
                SelfTestCheck(exercise.Voice != null, "Нет озвучки упражнения " + exercise.Number);
                SelfTestCheck(exercise.Voice != null && exercise.Voice.length > 0.5f, "Слишком короткая озвучка " + exercise.Number);
                SelfTestCheck(exercise.Image != null, "Нет картинки упражнения " + exercise.Number);
                SelfTestCheck(!string.IsNullOrWhiteSpace(exercise.Description), "Пустое описание упражнения " + exercise.Number);
            }

            CaptureSelfTest("01_start");
            yield return new WaitForSecondsRealtime(0.25f);

            if (_exercises.Count > 0 && _exercises[0].Voice != null)
            {
                _voiceSource.clip = _exercises[0].Voice;
                _voiceSource.Play();
                yield return null;
                yield return null;
                SelfTestCheck(_voiceSource.isPlaying, "AudioSource не начал воспроизведение.");
                _voiceSource.Stop();
            }

            EventSystem eventSystem = EventSystem.current;
            SelfTestCheck(eventSystem != null, "В сцене нет EventSystem.");
            if (eventSystem != null)
            {
                var pointer = new PointerEventData(eventSystem)
                {
                    button = PointerEventData.InputButton.Left
                };
                ExecuteEvents.Execute(_startButton.gameObject, pointer, ExecuteEvents.pointerClickHandler);
            }
            else
            {
                OnStartClicked();
            }

            yield return null;
            SelfTestCheck(_exerciseScreen.activeSelf, "После нажатия «Пуск» не открылся экран упражнения.");

            float deadline = Time.realtimeSinceStartup + 120f;
            while (!_selfTestFinished && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            if (!_selfTestFinished)
            {
                Debug.LogError("[SpineSelfTest] TIMEOUT. phases=" + string.Join(",", _selfTestPhases.ToArray()));
                Application.Quit(2);
            }
        }

        private void OnSelfTestPhase(string phase, int exerciseNumber)
        {
            _selfTestPhases.Add(phase + ":" + exerciseNumber);
            Debug.Log("[SpineSelfTest] phase=" + phase + " number=" + exerciseNumber);

            if (phase == "audio")
            {
                if (_selfTestPhases.Count == 1)
                {
                    _selfTestFirstHeader = _headerText.text;
                    _selfTestAudioLabel = _statusHint.text;
                }

                if (!_selfTestCapturedAudio && _exercises.Count > 0 && exerciseNumber == _exercises[0].Number)
                {
                    _selfTestCapturedAudio = true;
                    CaptureSelfTest("02_audio");
                }

                if (!_selfTestCapturedAudioSecond && _exercises.Count > 1 && exerciseNumber == _exercises[1].Number)
                {
                    _selfTestCapturedAudioSecond = true;
                    CaptureSelfTest("06_audio_second");
                }
            }
            else if (phase == "prep" && !_selfTestCapturedPrep)
            {
                _selfTestCapturedPrep = true;
                CaptureSelfTest("03_prep");
            }
            else if (phase == "timer")
            {
                if (!_selfTestCapturedTimer)
                {
                    _selfTestCapturedTimer = true;
                    CaptureSelfTest("04_timer");
                }

                if (_exercises.Count > 0 && exerciseNumber == _exercises[_exercises.Count - 1].Number)
                {
                    CaptureSelfTest("07_timer_last");
                }
            }
            else if (phase == "transition" && !_selfTestCapturedTransition)
            {
                _selfTestCapturedTransition = true;
                CaptureSelfTest("05_transition");
            }
            else if (phase == "finish")
            {
                if (!_selfTestCapturedFinish)
                {
                    _selfTestCapturedFinish = true;
                    CaptureSelfTest("08_finish");
                }

                StartCoroutine(FinishSelfTestRoutine());
            }
        }

        private IEnumerator FinishSelfTestRoutine()
        {
            _phaseCallback = null;
            yield return new WaitForSecondsRealtime(1.0f);

            List<string> expected = new List<string>();
            for (int i = 0; i < _exercises.Count; i++)
            {
                int number = _exercises[i].Number;
                expected.Add("audio:" + number);
                expected.Add("prep:" + number);
                expected.Add("timer:" + number);
                if (i < _exercises.Count - 1)
                {
                    expected.Add("transition:" + _exercises[i + 1].Number);
                }
            }

            if (_exercises.Count > 0)
            {
                expected.Add("finish:" + _exercises[_exercises.Count - 1].Number);
            }

            SelfTestCheck(_finishScreen.activeSelf, "Финальный экран не активен.");
            SelfTestCheck(!_startScreen.activeSelf, "Стартовый экран остался активен.");
            SelfTestCheck(!_exerciseScreen.activeSelf, "Экран упражнения остался активен.");
            SelfTestCheck(_finishMessage.text == FinishMessageText, "Неверный текст финала.");
            SelfTestCheck(!_running, "Флаг выполнения не сброшен.");
            SelfTestCheck(_selfTestFirstHeader == ("Упражнение " + _exercises[0].Number + " из " + _exercises.Count), "Неверный заголовок упражнения.");
            SelfTestCheck(_selfTestAudioLabel == "Прослушайте описание", "Неверная подпись во время озвучки.");
            SelfTestCheck(expected.Count == _selfTestPhases.Count, "Неверное количество фаз.");
            int compareCount = Mathf.Min(expected.Count, _selfTestPhases.Count);
            for (int i = 0; i < compareCount; i++)
            {
                SelfTestCheck(expected[i] == _selfTestPhases[i], "Ожидалась фаза " + expected[i] + ", получена " + _selfTestPhases[i]);
            }

            bool success = _selfTestFailures.Count == 0;
            Debug.Log("[SpineSelfTest] RESULT=" + (success ? "PASS" : "FAIL") + "; phases=" + string.Join(",", _selfTestPhases.ToArray()));
            if (!success)
            {
                for (int i = 0; i < _selfTestFailures.Count; i++)
                {
                    Debug.LogError("[SpineSelfTest] " + _selfTestFailures[i]);
                }
            }

            _selfTestFinished = true;
            Application.Quit(success ? 0 : 2);
        }

        private void SelfTestCheck(bool condition, string message)
        {
            if (!condition)
            {
                _selfTestFailures.Add(message);
                Debug.LogError("[SpineSelfTest] CHECK FAILED: " + message);
            }
        }

        private void CaptureSelfTest(string fileName)
        {
            string path = Path.Combine(_selfTestDirectory, fileName + ".png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("[SpineSelfTest] screenshot " + path);
        }
    }
}
#else
namespace SpineApp
{
    public sealed partial class WorkoutApp
    {
        private void ReportPhase(string phase, int exerciseNumber)
        {
        }

        private void TryEnableSelfTest()
        {
        }
    }
}
#endif
