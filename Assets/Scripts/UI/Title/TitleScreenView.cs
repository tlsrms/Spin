using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Spin.Rhythm
{
    public sealed class TitleScreenView : MonoBehaviour
    {
        [SerializeField] private RectTransform host;
        [SerializeField] private RectTransform design;
        [SerializeField] private CanvasGroup content;
        [SerializeField] private EventSystem menuEvents;
        [SerializeField] private Text prompt;

        public bool Initialize()
        {
            if (host == null || design == null || content == null || prompt == null)
            {
                Debug.LogError("SPIN: Assign the title overlay's layout.", this);
                return false;
            }
            if (menuEvents != null)
            {
                menuEvents.sendNavigationEvents = false;
                menuEvents.SetSelectedGameObject(null);
            }
            content.interactable = content.blocksRaycasts = false;
            Fit();
            return true;
        }

        public void Present(float opacity)
        {
            content.alpha = opacity;
            if (prompt != null)
                prompt.color = new Color(.76f, .82f, .9f, .58f + Mathf.Sin(Time.unscaledTime * 1.4f) * .16f);
        }

        private void LateUpdate() => Fit();
        private void Fit()
        {
            if (host != null && design != null)
                design.localScale = Vector3.one * Mathf.Max(.01f, Mathf.Min(host.rect.width / 1600f, host.rect.height / 900f));
        }
    }
}
