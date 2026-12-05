using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace UI
{
    /// <summary>
    /// Applies and saves the control options on the GameControls asset. Anything that reads that asset
    /// gets the rebound keys and the sensitivity without extra code.
    /// </summary>
    public static class ControlsOptions
    {
        private const string ASSET = "GameControls";
        private const string MAP = "Player";
        private const string LOOK = "Look";
        private const string MOUSE_GROUP = "Keyboard&Mouse";
        private const string GAMEPAD_GROUP = "Gamepad";

        private const string BINDINGS = "Controls.Bindings";
        private const string SENSITIVITY = "Controls.MouseSensitivity";
        private const string INVERT_Y = "Controls.InvertY";

        private static readonly Dictionary<string, string> PartNames = new Dictionary<string, string>
        {
            { "up", "Forward" }, { "down", "Back" }, { "left", "Left" }, { "right", "Right" },
        };

        private static InputActionAsset actions;
        private static InputActionRebindingExtensions.RebindingOperation operation;

        public static InputActionAsset Actions => actions != null ? actions : actions = Resources.Load<InputActionAsset>(ASSET);
        private static InputActionMap Map => Actions.FindActionMap(MAP, true);

        public static float MouseSensitivity
        {
            get => PlayerPrefs.GetFloat(SENSITIVITY, 1f);
            set
            {
                PlayerPrefs.SetFloat(SENSITIVITY, value);
                ApplyLook();
            }
        }

        public static bool InvertY
        {
            get => PlayerPrefs.GetInt(INVERT_Y, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(INVERT_Y, value ? 1 : 0);
                ApplyLook();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            Actions.RemoveAllBindingOverrides();
            string saved = PlayerPrefs.GetString(BINDINGS, string.Empty);
            if (!string.IsNullOrEmpty(saved)) Actions.LoadBindingOverridesFromJson(saved);
            ApplyLook();
        }

        public static void ResetToDefaults()
        {
            PlayerPrefs.DeleteKey(BINDINGS);
            PlayerPrefs.DeleteKey(SENSITIVITY);
            PlayerPrefs.DeleteKey(INVERT_Y);
            Initialize();
        }

        /// <summary>Keys that the player can rebind.</summary>
        public static IEnumerable<(InputAction action, int binding, string label)> GetBindings()
        {
            foreach (InputAction action in Map.actions)
            {
                if (action.name == LOOK) continue;
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    InputBinding binding = action.bindings[i];
                    if (binding.isComposite || binding.groups == null || !binding.groups.Contains(MOUSE_GROUP)) continue;

                    string label = action.name;
                    if (binding.isPartOfComposite)
                        label += " " + (PartNames.TryGetValue(binding.name, out string part) ? part : binding.name);
                    yield return (action, i, label);
                }
            }
        }

        public static void StartRebind(InputAction action, int binding, Action onFinished)
        {
            CancelRebind();

            string previousPath = action.bindings[binding].effectivePath;
            bool wasEnabled = action.enabled;
            action.Disable();

            void Finish()
            {
                operation.Dispose();
                operation = null;
                if (wasEnabled) action.Enable();
                onFinished?.Invoke();
            }

            operation = action.PerformInteractiveRebinding(binding)
                .WithExpectedControlType("Button")
                .WithControlsHavingToMatchPath("<Keyboard>")
                .WithControlsHavingToMatchPath("<Mouse>")
                .WithCancelingThrough("<Keyboard>/escape")
                .OnCancel(_ => Finish())
                .OnComplete(_ =>
                {
                    SwapDuplicate(action, binding, previousPath);
                    PlayerPrefs.SetString(BINDINGS, Actions.SaveBindingOverridesAsJson());
                    Finish();
                })
                .Start();
        }

        public static void CancelRebind()
        {
            operation?.Cancel();
        }

        // If the key was already in use, the other action gets the key that was freed.
        private static void SwapDuplicate(InputAction action, int binding, string previousPath)
        {
            string newPath = action.bindings[binding].effectivePath;
            foreach (var (other, index, _) in GetBindings())
            {
                if (other == action && index == binding) continue;
                if (string.Equals(other.bindings[index].effectivePath, newPath, StringComparison.OrdinalIgnoreCase))
                    other.ApplyBindingOverride(index, previousPath);
            }
        }

        private static void ApplyLook()
        {
            InputAction look = Map.FindAction(LOOK, true);
            float vertical = InvertY ? -1f : 1f;
            look.ApplyParameterOverride("scaleVector2:x", MouseSensitivity, InputBinding.MaskByGroup(MOUSE_GROUP));
            look.ApplyParameterOverride("scaleVector2:y", MouseSensitivity * vertical, InputBinding.MaskByGroup(MOUSE_GROUP));
            look.ApplyParameterOverride("scaleVector2:y", vertical, InputBinding.MaskByGroup(GAMEPAD_GROUP));
        }
    }
}
