using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Spin.Rhythm
{
    [RequireComponent(typeof(Button))]
    public sealed class BroadcastKeyFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private RectTransform[] capParts = System.Array.Empty<RectTransform>();
        [SerializeField, Min(0f)] private float travel = 1.5f;

        private Button key;
        private Vector2[] rest;
        private float inset, pulseUntil;
        private bool held;

        private void Awake()
        {
            key = GetComponent<Button>();
            rest = new Vector2[capParts.Length];
            for (int i = 0; i < capParts.Length; i++) rest[i] = capParts[i].anchoredPosition;
            key.onClick.AddListener(Pulse);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && key.IsInteractable()) held = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) held = false;
        }

        public void OnPointerExit(PointerEventData eventData) => held = false;

        private void Pulse() => pulseUntil = Time.unscaledTime + .055f;

        private void LateUpdate()
        {
            if (!key.IsInteractable()) held = false;
            bool pressed = held || Time.unscaledTime < pulseUntil;
            float next = Mathf.MoveTowards(inset, pressed ? travel : 0f, Time.unscaledDeltaTime * (pressed ? 90f : 26f));
            if (inset != next) MoveCap(next);
        }

        private void OnDisable()
        {
            held = false;
            pulseUntil = 0f;
            if (inset != 0f) MoveCap(0f);
        }

        private void OnDestroy()
        {
            if (key != null) key.onClick.RemoveListener(Pulse);
        }

        private void MoveCap(float offset)
        {
            inset = offset;
            for (int i = 0; i < capParts.Length; i++)
                capParts[i].anchoredPosition = rest[i] + Vector2.down * inset;
        }
    }
}
