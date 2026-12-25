using UnityEngine;

namespace OmTouk.UI
{
    [AddComponentMenu("")]
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class FestivalReveal : MonoBehaviour
    {
        const float Duration = .18f;
        CanvasGroup _group;
        float _elapsed;

        void OnEnable()
        {
            if (!Application.isPlaying) return;
            _group = GetComponent<CanvasGroup>();
            _group.alpha = 0f;
            _elapsed = 0f;
        }

        void Update()
        {
            if (_elapsed >= Duration) return;
            _elapsed = Mathf.Min(Duration, _elapsed + Time.unscaledDeltaTime);
            float remaining = 1f - _elapsed / Duration;
            _group.alpha = 1f - remaining * remaining;
        }

        void OnDisable()
        {
            if (_group != null) _group.alpha = 1f;
        }
    }
}
