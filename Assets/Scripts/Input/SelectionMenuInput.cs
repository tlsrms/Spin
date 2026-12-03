using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace Spin.Rhythm
{
    // One consumer prevents a title-start press from also confirming a galaxy.
    [DefaultExecutionOrder(-100)]
    public sealed class SelectionMenuInput : MonoBehaviour
    {
        [SerializeField] private InputSystemUIInputModule pointerInput;
        private readonly SelectionInputBuffer buffer = new SelectionInputBuffer();
        private InputAction navigate, confirm, cancel, start;

        private void Awake()
        {
            if (pointerInput != null && pointerInput.actionsAsset == null) pointerInput.AssignDefaultActions();
            navigate = new InputAction("Selection Navigate", InputActionType.Value);
            navigate.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            navigate.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            navigate.performed += OnNavigate;
            navigate.canceled += OnNavigate;

            confirm = new InputAction("Selection Confirm", InputActionType.Button, "<Keyboard>/f");
            confirm.AddBinding("<Keyboard>/j");
            confirm.AddBinding("<Keyboard>/enter");
            confirm.AddBinding("<Keyboard>/numpadEnter");
            confirm.AddBinding("<Keyboard>/space");
            confirm.performed += OnConfirm;

            cancel = new InputAction("Selection Cancel", InputActionType.Button, "<Keyboard>/escape");
            cancel.performed += OnCancel;

            start = new InputAction("Selection Start", InputActionType.Button, "<Keyboard>/anyKey");
            start.AddBinding("<Mouse>/leftButton");
            start.AddBinding("<Mouse>/rightButton");
            start.AddBinding("<Mouse>/middleButton");
            start.AddBinding("<Mouse>/forwardButton");
            start.AddBinding("<Mouse>/backButton");
            start.performed += OnStart;
        }

        private void OnEnable()
        {
            buffer.Reset();
            navigate.Enable();
            confirm.Enable();
            cancel.Enable();
            start.Enable();
        }

        private void OnDisable()
        {
            navigate.Disable();
            confirm.Disable();
            cancel.Disable();
            start.Disable();
            buffer.Reset();
        }

        private void OnNavigate(InputAction.CallbackContext context)
        {
            Vector2 value = context.ReadValue<Vector2>();
            buffer.Navigate(value.x < -.5f ? -1 : value.x > .5f ? 1 : 0,
                value.y < -.5f ? -1 : value.y > .5f ? 1 : 0, Time.unscaledTimeAsDouble);
        }
        private void OnConfirm(InputAction.CallbackContext context) => buffer.Confirm();
        private void OnCancel(InputAction.CallbackContext context) => buffer.Cancel();
        private void OnStart(InputAction.CallbackContext context) => buffer.Start();
        internal SelectionInputFrame Consume() => buffer.Consume(Time.unscaledTimeAsDouble);
        private void OnApplicationFocus(bool focused)
        {
            if (!focused) buffer.Reset();
        }

        private void OnDestroy()
        {
            navigate?.Dispose();
            confirm?.Dispose();
            cancel?.Dispose();
            start?.Dispose();
        }
    }
}
