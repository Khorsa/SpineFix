using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SpineApp
{
    [DefaultExecutionOrder(-1000)]
    public sealed partial class WorkoutApp : MonoBehaviour
    {
        private const int DurationMinSeconds = 10;
        private const int DurationMaxSeconds = 600;
        private const int DurationStepSeconds = 5;
        private const int DelayMinSeconds = 0;
        private const int DelayMaxSeconds = 60;
        private const int DelayStepSeconds = 5;
        private const int NameCharacterLimit = 50;

        private AudioSource _voiceSource;
        private AudioSource _signalSource;
        private AudioClip _tickClip;
        private AudioClip _timerTickClip;
        private AudioClip _finalClip;

        private AppSettingsData _settings;
        private Localization _loc;
        private ExerciseCatalog _catalog;
        private string _activeComplexId;
        private string _editingComplexId;
        private AppScreen _currentScreen;

        private Font _liberationFont;
        private Font _notoScFont;
        private Font _notoJpFont;
        private Font _font;
        private Sprite _buttonLargeSprite;
        private Sprite _buttonMediumSprite;
        private Sprite _buttonSmallSprite;
        private Sprite _cardSprite;
        private Sprite _fieldSprite;
        private Sprite _checkSprite;
        private Texture2D _appIconTexture;
        private Sprite _appIconSprite;

        private Canvas _canvas;
        private GameObject _canvasObject;
        private GameObject _startScreen;
        private GameObject _exerciseScreen;
        private GameObject _finishScreen;
        private GameObject _settingsScreen;
        private GameObject _languageScreen;
        private GameObject _complexesScreen;
        private GameObject _complexEditorScreen;
        private GameObject _complexPickerScreen;

        private Button _startButton;
        private Text _startComplexLabel;
        private Text _startWarningText;
        private Image _startIcon;

        private Text _headerText;
        private Text _descriptionText;
        private Image _exerciseImage;
        private RectTransform _statusPanel;
        private Text _statusHint;
        private Text _statusValue;
        private Button _pauseButton;
        private Text _pauseButtonLabel;
        private Button _exitButton;

        private Text _finishMessageText;
        private Button _closeButton;

        private Text _languageValueText;
        private Text _durationValueText;
        private Text _delayValueText;
        private Button _durationMinusButton;
        private Button _durationPlusButton;
        private Button _delayMinusButton;
        private Button _delayPlusButton;
        private Button _languageButton;
        private Button _complexesButton;

        private ScrollRect _complexesScroll;
        private RectTransform _complexesContent;
        private Button _addComplexButton;
        private ScrollRect _complexEditorScroll;
        private RectTransform _complexEditorContent;
        private Text _complexEditorNameText;
        private Button _renameComplexButton;
        private ScrollRect _complexPickerScroll;
        private RectTransform _complexPickerContent;

        private GameObject _confirmModal;
        private Text _confirmMessageText;
        private Text _confirmYesLabel;
        private Text _confirmNoLabel;
        private Button _confirmYesButton;
        private Button _confirmNoButton;
        private Action _confirmAction;
        private Action _confirmCancelAction;

        private GameObject _nameModal;
        private InputField _nameInput;
        private Text _nameTitleText;
        private Text _nameErrorText;
        private Button _nameSaveButton;
        private Button _nameCancelButton;
        private Func<string, string> _nameValidator;
        private Action<string> _nameCallback;

        private bool _running;
        private bool _paused;
        private Coroutine _flowCoroutine;
        private int _sessionExerciseSeconds;
        private int _sessionDelaySeconds;
        private int _prepSteps = 5;
        private float _prepInterval = 1f;
        private bool _testMode;
        private float _testAudioSeconds = 0.05f;

        private void Awake()
        {
            ConfigureDevice();
            LoadUiAssets();
            LoadSettingsAndCatalog();

            _tickClip = SoundSignalFactory.CreateTick();
            _timerTickClip = SoundSignalFactory.CreateTimerTick();
            _finalClip = SoundSignalFactory.CreateFinalSignal();

            EnsureAudioListener();
            CreateAudioSources();
            EnsureEventSystem();
            BuildUi();

            _activeComplexId = _settings.defaultComplexId;
            SetScreen(AppScreen.Start);

            Debug.Log("[Spine] Приложение запущено. Язык: " + _settings.language + ", упражнений: " + (_catalog != null ? _catalog.AllExercises.Count : 0));
            TryStartSelfTest();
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

            Application.backButtonLeavesApp = false;
        }

        private void EnsureAudioListener()
        {
            if (FindAnyObjectByType<AudioListener>() == null)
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
            if (FindAnyObjectByType<EventSystem>() != null)
            {
                return;
            }

            var eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.transform.SetParent(transform, false);
            eventSystemObject.AddComponent<EventSystem>();
            var inputModule = eventSystemObject.AddComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();
        }

        private void Update()
        {
            if (!BackPressedThisFrame())
            {
                return;
            }

            HandleBack();
        }

        private static bool BackPressedThisFrame()
        {
            bool pressed = false;

#if ENABLE_LEGACY_INPUT_MANAGER
            pressed = Input.GetKeyDown(KeyCode.Escape);
#endif

#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                pressed = true;
            }
#endif

            return pressed;
        }

        private void HandleBack()
        {
            if (IsConfirmModalOpen())
            {
                OnConfirmModalNo();
                return;
            }

            if (IsNameModalOpen())
            {
                CloseNameModal();
                return;
            }

            RequestExit();
        }

        private void OnStartButtonClicked()
        {
            if (_running)
            {
                return;
            }

            if (_catalog == null)
            {
                RefreshStartScreen();
                return;
            }

            EnsureActiveComplexValid();
            ComplexData complex = FindComplex(_activeComplexId);
            List<Exercise> exercises = ResolveExercises(complex);
            if (exercises.Count == 0)
            {
                RefreshStartScreen();
                return;
            }

            _running = true;
            _paused = false;
            _sessionExerciseSeconds = Mathf.Max(1, _settings.exerciseSeconds);
            _sessionDelaySeconds = Mathf.Max(0, _settings.delaySeconds);

            _voiceSource.Stop();
            _signalSource.Stop();
            UpdatePauseButtonLabel();
            SetScreen(AppScreen.Exercise);
            _flowCoroutine = StartCoroutine(RunWorkout(exercises));
        }

        private IEnumerator RunWorkout(List<Exercise> exercises)
        {
            for (int index = 0; index < exercises.Count; index++)
            {
                Exercise exercise = exercises[index];
                int position = index + 1;

                ShowExerciseContent(exercise, position, exercises.Count);
                SetAudioStatus();
                Debug.Log("[Spine] Упражнение " + position + " из " + exercises.Count + ": " + exercise.Id);

                AudioClip numberVoice = _catalog != null ? _catalog.GetNumberVoice(position) : null;
                if (numberVoice == null)
                {
                    Debug.LogWarning("[Spine] Нет озвучки номера для позиции " + position);
                }

                yield return PlayVoiceClip(numberVoice);
                yield return PlayVoiceClip(exercise.Voice);

                for (int secondsLeft = _prepSteps; secondsLeft >= 1; secondsLeft--)
                {
                    while (_paused)
                    {
                        yield return null;
                    }

                    SetPrepStatus(secondsLeft);
                    PlayTick();
                    yield return WaitActive(_prepInterval);
                }

                SetTimerStatus(_sessionExerciseSeconds);
                yield return RunTimer();
                PlayFinalSignal();

                if (index == exercises.Count - 1)
                {
                    float finalSignalDelay = _finalClip != null ? _finalClip.length + 0.05f : 0f;
                    if (finalSignalDelay > 0f)
                    {
                        yield return WaitActive(finalSignalDelay);
                    }

                    _running = false;
                    _paused = false;
                    _flowCoroutine = null;
                    UpdatePauseButtonLabel();
                    SetScreen(AppScreen.Finish);
                    PlayDoneVoice();
                    Debug.Log("[Spine] Упражнения закончены.");
                    yield break;
                }

                int nextPosition = position + 1;
                SetTransitionStatus(nextPosition);
                yield return WaitActive(_sessionDelaySeconds);
            }

            _running = false;
            _flowCoroutine = null;
        }

        private IEnumerator PlayVoiceClip(AudioClip clip)
        {
            if (clip == null)
            {
                yield break;
            }

            while (_paused)
            {
                yield return null;
            }

            if (_testMode)
            {
                yield return WaitActive(_testAudioSeconds);
                yield break;
            }

            _voiceSource.clip = clip;
            _voiceSource.Play();
            yield return null;

            while (_paused || _voiceSource.isPlaying)
            {
                yield return null;
            }

            _voiceSource.Stop();
            _voiceSource.clip = null;
        }

        private IEnumerator RunTimer()
        {
            double remaining = _sessionExerciseSeconds;
            int lastShown = -1;

            while (remaining > 0.0)
            {
                if (_paused)
                {
                    yield return null;
                    continue;
                }

                int secondsLeft = Mathf.CeilToInt((float)remaining);
                if (secondsLeft != lastShown)
                {
                    lastShown = secondsLeft;
                    SetTimerDisplay(secondsLeft);
                    PlayTimerTick();
                }

                yield return null;
                if (!_paused)
                {
                    remaining -= Time.unscaledDeltaTime;
                }
            }

            SetTimerDisplay(0);
        }

        private IEnumerator WaitActive(float seconds)
        {
            double remaining = seconds;
            while (remaining > 0.0)
            {
                if (_paused)
                {
                    yield return null;
                    continue;
                }

                yield return null;
                if (!_paused)
                {
                    remaining -= Time.unscaledDeltaTime;
                }
            }
        }

        private void OnPauseButtonClicked()
        {
            if (!_running)
            {
                return;
            }

            SetPaused(!_paused);
        }

        private void SetPaused(bool paused)
        {
            if (_paused == paused)
            {
                return;
            }

            _paused = paused;
            if (paused)
            {
                _voiceSource.Pause();
                _signalSource.Pause();
            }
            else
            {
                _voiceSource.UnPause();
                _signalSource.UnPause();
            }

            UpdatePauseButtonLabel();
        }

        private void OnExitButtonClicked()
        {
            if (_currentScreen == AppScreen.Finish)
            {
                QuitApplication();
                return;
            }

            RequestExit();
        }

        private void RequestExit()
        {
            if (IsConfirmModalOpen() || IsNameModalOpen())
            {
                return;
            }

            bool autoResume = _running && !_paused;
            if (autoResume)
            {
                SetPaused(true);
            }

            ShowConfirmModal(
                _loc.Get("exit_confirm"),
                _loc.Get("exit_confirm_action"),
                true,
                QuitApplication,
                () =>
                {
                    if (autoResume && _running)
                    {
                        SetPaused(false);
                    }
                });
        }

        private void QuitApplication()
        {
            if (_voiceSource != null)
            {
                _voiceSource.Stop();
            }

            if (_signalSource != null)
            {
                _signalSource.Stop();
            }

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnComplexSelectorClicked()
        {
            SetScreen(AppScreen.ComplexPicker);
        }

        private void OnSettingsButtonClicked()
        {
            SetScreen(AppScreen.Settings);
        }

        private void PlayTick()
        {
            if (_tickClip != null)
            {
                _signalSource.PlayOneShot(_tickClip, 0.32f);
            }
        }

        private void PlayTimerTick()
        {
            if (_timerTickClip != null)
            {
                _signalSource.PlayOneShot(_timerTickClip, 0.32f);
            }
        }

        private void PlayFinalSignal()
        {
            if (_finalClip != null)
            {
                _signalSource.PlayOneShot(_finalClip, 0.9f);
            }
        }

        private void PlayDoneVoice()
        {
            AudioClip clip = _catalog != null ? _catalog.DoneVoice : null;
            if (clip == null)
            {
                Debug.LogWarning("[Spine] Нет озвучки завершения занятия.");
                return;
            }

            _voiceSource.Stop();
            _voiceSource.clip = clip;
            _voiceSource.Play();
        }
    }
}
