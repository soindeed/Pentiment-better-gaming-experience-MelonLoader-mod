using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Il2CppGame;
using Il2CppGame.UI;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

[assembly: MelonInfo(typeof(PentimentSkipTypewriter.Core), "PentimentSkipTypewriter", "1.0.0", "PentimentSkipTypewriter contributors")]
[assembly: MelonGame("Obsidian Entertainment", "Pentiment")]

namespace PentimentSkipTypewriter
{
    public class Core : MelonMod
    {
        private const float SpeedMultiplier = 3f;
        private const float PlayerSearchInterval = 0.5f;
        private const float ViewSearchInterval = 2f;
        private const float BindingCheckInterval = 0.5f;

        private static readonly string[] RowNames = { "Skip Typewriter Row", "Reveal Text Row", "Speed Boost Row" };
        private static readonly string[] RowTitles = { "Skip Typewriter", "Reveal Text", "Speed Boost" };

        private static InputActionAsset _actionsAsset;
        private static bool _actionsInitialized;
        private static float _nextActionInitTime;
        private static InputAction _skipTypewriterAction;
        private static InputAction _revealTextAction;
        private static InputAction _speedBoostAction;
        private static InputActionReference _skipTypewriterRef;
        private static InputActionReference _revealTextRef;
        private static InputActionReference _speedBoostRef;

        private static MelonPreferences_Entry<string> _skipTypewriterBindings;
        private static MelonPreferences_Entry<string> _revealTextBindings;
        private static MelonPreferences_Entry<string> _speedBoostBindings;
        private static string _lastSkipTypewriterBindings = "";
        private static string _lastRevealTextBindings = "";
        private static string _lastSpeedBoostBindings = "";

        private static Il2Cpp.OptionsViewControls _controlsView;
        private static float _nextViewSearchTime;
        private static float _nextBindingCheckTime;
        private static float _nextTitleRefreshTime;
        private static bool _rowsCreated;
        private static bool _rowSchemeApplied;
        private static bool _rowGamepadScheme;
        private static bool _viewWasActive;

        private static WalkTrackMover _playerMover;
        private static int _playerMoverId;
        private static PlayerMovementController _playerController;
        private static float _nextPlayerSearchTime;

        private static bool _baseSpeedsCaptured;
        private static float _walkTopSpeed;
        private static float _walkAcceleration;
        private static float _walkDeceleration;
        private static float _runTopSpeed;
        private static float _runAcceleration;
        private static float _runDeceleration;
        private static bool _boostApplied;

        public override void OnInitializeMelon()
        {
            var preferences = MelonPreferences.CreateCategory("PentimentSkipTypewriter");
            _skipTypewriterBindings = preferences.CreateEntry("SkipTypewriterBindings", "");
            _revealTextBindings = preferences.CreateEntry("RevealTextBindings", "");
            _speedBoostBindings = preferences.CreateEntry("SpeedBoostBindings", "");
        }

        public override void OnUpdate()
        {
            try
            {
                EnsureActions();

                if (AdvancePressedThisFrame())
                    HandleCurrentConversation(true);
                else if (RevealPressedThisFrame())
                    HandleCurrentConversation(false);

                UpdateSpeedBoost();
                UpdateControlsRows();
                SaveBindingChanges();
            }
            catch (Exception e)
            {
                MelonLogger.Error(e);
            }
        }

        private static void EnsureActions()
        {
            if (_actionsInitialized)
                return;

            if (Time.unscaledTime < _nextActionInitTime)
                return;

            _nextActionInitTime = Time.unscaledTime + 1f;

            var gameInput = UnityEngine.Object.FindObjectOfType<GameInput>();
            if (gameInput == null)
                return;

            var asset = gameInput.StandardInputs;
            if (asset == null)
                return;

            _actionsAsset = asset;

            var enabledMaps = new List<string>();
            foreach (var map in asset.actionMaps)
            {
                if (map.enabled)
                    enabledMaps.Add(map.name);
            }

            asset.Disable();

            InputActionMap actionMap;
            try
            {
                actionMap = asset.FindActionMap("PentimentSkipTypewriter", false);
                if (actionMap == null)
                    actionMap = InputActionSetupExtensions.AddActionMap(asset, "PentimentSkipTypewriter");

                _skipTypewriterAction = FindOrAddButtonAction(actionMap, "SkipTypewriter", "<Keyboard>/g", "<Gamepad>/rightTrigger");
                _revealTextAction = FindOrAddButtonAction(actionMap, "RevealText", "<Keyboard>/h", "<Gamepad>/leftTrigger");
                _speedBoostAction = FindOrAddButtonAction(actionMap, "SpeedBoost", "<Keyboard>/y", "<Gamepad>/rightShoulder");

                LoadBindings(_skipTypewriterAction, _skipTypewriterBindings, ref _lastSkipTypewriterBindings);
                LoadBindings(_revealTextAction, _revealTextBindings, ref _lastRevealTextBindings);
                LoadBindings(_speedBoostAction, _speedBoostBindings, ref _lastSpeedBoostBindings);
            }
            finally
            {
                foreach (var mapName in enabledMaps)
                {
                    var map = asset.FindActionMap(mapName, false);
                    if (map != null)
                        map.Enable();
                }
            }

            actionMap.Enable();

            _skipTypewriterRef = InputActionReference.Create(_skipTypewriterAction);
            _revealTextRef = InputActionReference.Create(_revealTextAction);
            _speedBoostRef = InputActionReference.Create(_speedBoostAction);

            _actionsInitialized = true;
            MelonLogger.Msg("Input actions initialized.");
        }

        private static InputAction FindOrAddButtonAction(InputActionMap actionMap, string name, string keyboardPath, string gamepadPath)
        {
            var action = actionMap.FindAction(name, false);
            if (action != null)
                return action;

            action = InputActionSetupExtensions.AddAction(actionMap, name, InputActionType.Button, null, null, null, null, null);
            InputActionSetupExtensions.AddBinding(action, keyboardPath, null, null, "Keyboard");
            InputActionSetupExtensions.AddBinding(action, gamepadPath, null, null, "Gamepad");
            return action;
        }

        private static void LoadBindings(InputAction action, MelonPreferences_Entry<string> entry, ref string last)
        {
            last = entry.Value ?? "";
            if (string.IsNullOrEmpty(last))
                return;

            var paths = last.Split('|');
            var bindings = action.bindings;
            for (var i = 0; i < paths.Length && i < bindings.Count; i++)
            {
                if (string.IsNullOrEmpty(paths[i]))
                    continue;

                try
                {
                    InputActionRebindingExtensions.ApplyBindingOverride(action, i, paths[i]);
                }
                catch (Exception e)
                {
                    MelonLogger.Warning($"Could not load saved binding {i} for '{action.name}': {e.Message}");
                }
            }
        }

        private static string SerializeBindings(InputAction action)
        {
            var paths = new List<string>();
            var bindings = action.bindings;
            for (var i = 0; i < bindings.Count; i++)
            {
                var binding = bindings[i];
                var path = string.IsNullOrEmpty(binding.overridePath) ? binding.path : binding.overridePath;
                paths.Add(path ?? "");
            }

            return string.Join("|", paths);
        }

        private static bool AdvancePressedThisFrame()
        {
            return _skipTypewriterAction != null && _skipTypewriterAction.WasPressedThisFrame();
        }

        private static bool RevealPressedThisFrame()
        {
            return _revealTextAction != null && _revealTextAction.WasPressedThisFrame();
        }

        private static bool BoostHeld()
        {
            return _speedBoostAction != null && _speedBoostAction.IsPressed();
        }

        private static void UpdateControlsRows()
        {
            if (Time.unscaledTime >= _nextViewSearchTime)
            {
                _nextViewSearchTime = Time.unscaledTime + ViewSearchInterval;

                if (_controlsView == null || _controlsView.gameObject == null)
                    _controlsView = FindControlsView();
            }

            if (_controlsView == null || !_controlsView.gameObject.activeInHierarchy)
            {
                _viewWasActive = false;
                return;
            }

            var justOpened = !_viewWasActive;
            _viewWasActive = true;

            if (!_rowsCreated || FindRowContent(RowNames[0]) == null)
            {
                CreateControlsRows();
                _rowsCreated = true;
                justOpened = true;
            }
            else if (Time.unscaledTime >= _nextTitleRefreshTime)
            {
                _nextTitleRefreshTime = Time.unscaledTime + 1f;
                RefreshRowTitles();
            }

            if (justOpened)
                _rowSchemeApplied = false;

            UpdateRowControlScheme();
        }

        private static void UpdateRowControlScheme()
        {
            var gamepad = GameInput.ActiveControlScheme == GameInput.ControlScheme.Gamepad;
            if (!_rowSchemeApplied || gamepad != _rowGamepadScheme || RowTargetsMissing(gamepad))
            {
                _rowSchemeApplied = true;
                _rowGamepadScheme = gamepad;
                ApplyRowControlScheme();
                RebuildRowFocusTargets(gamepad);
            }
        }

        private static bool RowTargetsMissing(bool gamepad)
        {
            var focusGroup = _controlsView.ControlsFocusGroup;
            if (focusGroup == null || focusGroup.m_targets == null)
                return false;

            foreach (var part in GetRowPartsFromCurrentScheme(gamepad))
            {
                var selectable = part.GetComponent<Selectable>();
                if (selectable != null && !focusGroup.m_targets.Contains(selectable))
                    return true;
            }

            return false;
        }

        private static List<Transform> GetRowPartsFromCurrentScheme(bool gamepad)
        {
            var parts = new List<Transform>();
            foreach (var rowName in RowNames)
            {
                var row = FindRowContent(rowName);
                if (row == null)
                    continue;

                var part = row.transform.Find(gamepad ? "BindingController" : "BindingPC");
                if (part != null)
                    parts.Add(part);
            }

            return parts;
        }

        private static void RebuildRowFocusTargets(bool gamepad)
        {
            var focusGroup = _controlsView.ControlsFocusGroup;
            if (focusGroup == null || focusGroup.m_targets == null)
                return;

            foreach (var rowName in RowNames)
            {
                var row = FindRowContent(rowName);
                if (row == null)
                    continue;

                foreach (var partName in new[] { "BindingPC", "BindingController" })
                {
                    var part = row.transform.Find(partName);
                    if (part == null)
                        continue;

                    var selectable = part.GetComponent<Selectable>();
                    if (selectable != null)
                        focusGroup.m_targets.Remove(selectable);

                    if (focusGroup.m_selectableGameObjects != null)
                        focusGroup.m_selectableGameObjects.Remove(part.gameObject);
                }
            }

            var insertIndex = focusGroup.m_targets.Count;
            var sample = FindRowContent("QuickResponse6");
            if (sample != null)
            {
                foreach (var partName in new[] { gamepad ? "BindingController" : "BindingPC", "BindingPC", "BindingController" })
                {
                    var part = sample.transform.Find(partName);
                    if (part == null)
                        continue;

                    var selectable = part.GetComponent<Selectable>();
                    if (selectable == null)
                        continue;

                    var index = focusGroup.m_targets.IndexOf(selectable);
                    if (index >= 0)
                    {
                        insertIndex = index + 1;
                        break;
                    }
                }
            }

            foreach (var part in GetRowPartsFromCurrentScheme(gamepad))
            {
                var selectable = part.GetComponent<Selectable>();
                if (selectable == null)
                    continue;

                if (focusGroup.m_selectableGameObjects != null)
                    focusGroup.m_selectableGameObjects.Add(part.gameObject);

                focusGroup.m_targets.Insert(insertIndex, selectable);
                insertIndex++;
            }

            focusGroup.RefreshTargetsAndRebuildNav();
        }

        private static void ApplyRowControlScheme()
        {
            foreach (var rowName in RowNames)
            {
                var row = FindRowContent(rowName);
                if (row == null)
                    continue;

                var pc = row.transform.Find("BindingPC");
                if (pc != null)
                    pc.gameObject.SetActive(true);

                var controller = row.transform.Find("BindingController");
                if (controller != null)
                    controller.gameObject.SetActive(true);
            }
        }

        private static Il2Cpp.OptionsViewControls FindControlsView()
        {
            foreach (var view in Resources.FindObjectsOfTypeAll<Il2Cpp.OptionsViewControls>())
            {
                if (view != null)
                    return view;
            }

            return null;
        }

        private static void CreateControlsRows()
        {
            RebindActionUI sample = null;
            foreach (var rebind in Resources.FindObjectsOfTypeAll<RebindActionUI>())
            {
                if (rebind != null && rebind.gameObject.name == "QuickResponse6")
                {
                    sample = rebind;
                    break;
                }
            }

            if (sample == null)
            {
                MelonLogger.Warning("Controls menu sample row 'QuickResponse6' was not found.");
                return;
            }

            var content = sample.transform.parent;
            if (FindRowContent(RowNames[0]) != null)
                return;

            for (var i = 0; i < RowNames.Length; i++)
            {
                var actionRef = i == 0 ? _skipTypewriterRef : i == 1 ? _revealTextRef : _speedBoostRef;
                CreateRow(sample, content, RowNames[i], RowTitles[i], actionRef, i + 1);
            }

            var focusGroup = _controlsView.ControlsFocusGroup;
            if (focusGroup != null)
                focusGroup.RefreshTargetsAndRebuildNav();

            if (content is RectTransform contentRect)
                LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
        }

        private static void CreateRow(RebindActionUI sample, Transform content, string objectName, string title, InputActionReference actionRef, int offset)
        {
            var clone = UnityEngine.Object.Instantiate<GameObject>(sample.gameObject, content);
            clone.name = objectName;
            clone.transform.SetSiblingIndex(sample.transform.GetSiblingIndex() + offset);

            var rebind = clone.GetComponent<RebindActionUI>();
            if (rebind == null)
            {
                MelonLogger.Warning($"Cloned row '{objectName}' has no RebindActionUI component.");
                return;
            }

            SetRowTitle(rebind, title);
            rebind.RebindActionType = RebindActionType.Gameplay;
            rebind.InputGroup = MakeReferenceArray(actionRef);

            if (rebind.InputActionDisplayPC != null)
                rebind.InputActionDisplayPC.SetTargetInput(actionRef);

            if (rebind.InputActionDisplayController != null)
                rebind.InputActionDisplayController.SetTargetInput(actionRef);

            rebind.UpdateBindingNames();
        }

        private static Il2CppReferenceArray<InputActionReference> MakeReferenceArray(InputActionReference reference)
        {
            var array = new Il2CppReferenceArray<InputActionReference>(1);
            array[0] = reference;
            return array;
        }

        private static void SetRowTitle(RebindActionUI rebind, string title)
        {
            if (rebind.TitleText != null)
                rebind.TitleText.text = $"<size=70%>{title}</size>";
        }

        private static void RefreshRowTitles()
        {
            for (var i = 0; i < RowNames.Length; i++)
                RefreshRowTitle(RowNames[i], RowTitles[i]);
        }

        private static void RefreshRowTitle(string objectName, string title)
        {
            var row = FindRowContent(objectName);
            if (row == null)
                return;

            var rebind = row.GetComponent<RebindActionUI>();
            if (rebind != null && rebind.TitleText != null && rebind.TitleText.text != $"<size=70%>{title}</size>")
                SetRowTitle(rebind, title);
        }

        private static GameObject FindRowContent(string objectName)
        {
            if (_controlsView == null)
                return null;

            var content = _controlsView.transform.Find("Scroll View/Viewport/Content");
            if (content == null)
                return null;

            var row = content.Find(objectName);
            return row != null ? row.gameObject : null;
        }

        private static void SaveBindingChanges()
        {
            if (Time.unscaledTime < _nextBindingCheckTime)
                return;

            _nextBindingCheckTime = Time.unscaledTime + BindingCheckInterval;

            SaveBindingChange(_skipTypewriterAction, _skipTypewriterBindings, ref _lastSkipTypewriterBindings);
            SaveBindingChange(_revealTextAction, _revealTextBindings, ref _lastRevealTextBindings);
            SaveBindingChange(_speedBoostAction, _speedBoostBindings, ref _lastSpeedBoostBindings);
        }

        private static void SaveBindingChange(InputAction action, MelonPreferences_Entry<string> entry, ref string last)
        {
            if (action == null)
                return;

            var signature = SerializeBindings(action);
            if (signature == last)
                return;

            last = signature;
            if (entry.Value == signature)
                return;

            entry.Value = signature;
            MelonPreferences.Save();
        }

        private static void HandleCurrentConversation(bool advance)
        {
            var displays = UnityEngine.Object.FindObjectsOfType<ConversationDisplay>();
            foreach (var display in displays)
            {
                if (display == null)
                    continue;

                var bubble = display.ActiveBubble;
                if (bubble == null)
                    continue;

                if (bubble.VisualType == BaseDialogueBubble.SpeechBubbleVisuals.ResponseParchment)
                    continue;

                foreach (var text in display.GetComponentsInChildren<ConversationText>(true))
                {
                    if (text != null)
                        text.EndTextAnimation();
                }

                if (advance)
                    display.OnConversationContinueInput();
            }
        }

        private static void UpdateSpeedBoost()
        {
            var mover = ResolvePlayerMover();
            if (mover == null)
            {
                _playerMover = null;
                _playerController = null;
                _baseSpeedsCaptured = false;
                _boostApplied = false;
                return;
            }

            if (_playerMoverId != mover.GetInstanceID())
            {
                _playerMoverId = mover.GetInstanceID();
                _playerController = mover.GetComponentInParent<PlayerMovementController>();
                CaptureBaseSpeeds(mover);
            }

            _playerMover = mover;

            if (BoostHeld() && IsFreeMovement(mover))
            {
                ApplyBoost(mover);
                _boostApplied = true;
            }
            else if (_boostApplied)
            {
                RestoreSpeeds(mover);
                _boostApplied = false;
            }
        }

        private static bool IsFreeMovement(WalkTrackMover mover)
        {
            if (!mover.enabled || !mover.CanRunLogic)
                return false;

            return _playerController == null || _playerController.enabled;
        }

        private static WalkTrackMover ResolvePlayerMover()
        {
            if (_playerMover != null && _playerMover.IsPlayer)
                return _playerMover;

            if (Time.unscaledTime < _nextPlayerSearchTime)
                return null;

            _nextPlayerSearchTime = Time.unscaledTime + PlayerSearchInterval;

            foreach (var mover in UnityEngine.Object.FindObjectsOfType<WalkTrackMover>())
            {
                if (mover != null && mover.IsPlayer)
                    return mover;
            }

            return null;
        }

        private static void CaptureBaseSpeeds(WalkTrackMover mover)
        {
            var walk = mover.WalkAccelerationData;
            var run = mover.RunAccelerationData;

            _walkTopSpeed = walk != null ? walk.TopSpeed : 0f;
            _walkAcceleration = walk != null ? walk.AccelerationRate : 0f;
            _walkDeceleration = walk != null ? walk.DecelerationRate : 0f;
            _runTopSpeed = run != null ? run.TopSpeed : 0f;
            _runAcceleration = run != null ? run.AccelerationRate : 0f;
            _runDeceleration = run != null ? run.DecelerationRate : 0f;

            _baseSpeedsCaptured = walk != null || run != null;
            _boostApplied = false;
        }

        private static void ApplyBoost(WalkTrackMover mover)
        {
            if (!_baseSpeedsCaptured)
                return;

            var walk = mover.WalkAccelerationData;
            if (walk != null)
            {
                walk.TopSpeed = _walkTopSpeed * SpeedMultiplier;
                walk.AccelerationRate = _walkAcceleration * SpeedMultiplier;
                walk.DecelerationRate = _walkDeceleration * SpeedMultiplier;
            }

            var run = mover.RunAccelerationData;
            if (run != null)
            {
                run.TopSpeed = _runTopSpeed * SpeedMultiplier;
                run.AccelerationRate = _runAcceleration * SpeedMultiplier;
                run.DecelerationRate = _runDeceleration * SpeedMultiplier;
            }
        }

        private static void RestoreSpeeds(WalkTrackMover mover)
        {
            if (!_baseSpeedsCaptured)
                return;

            var walk = mover.WalkAccelerationData;
            if (walk != null)
            {
                walk.TopSpeed = _walkTopSpeed;
                walk.AccelerationRate = _walkAcceleration;
                walk.DecelerationRate = _walkDeceleration;
            }

            var run = mover.RunAccelerationData;
            if (run != null)
            {
                run.TopSpeed = _runTopSpeed;
                run.AccelerationRate = _runAcceleration;
                run.DecelerationRate = _runDeceleration;
            }
        }
    }
}
