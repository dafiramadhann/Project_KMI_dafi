using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ARKlinikNusantara.UI
{
    using ARKlinikNusantara.Managers;
    using ARKlinikNusantara.Utilities;

    /// <summary>
    /// Memberikan respon fisik tactile (micro-interaction juice) pada tombol UI mobile:
    /// - Saat ditekan (PointerDown): tombol mengecil sedikit (0.94x) + memutar SFX klik ramah anak.
    /// - Saat dilepas (PointerUp): tombol membal kembali (pop 1.04x) lalu kembali ke skala normal.
    /// - Responsif di bawah 50ms sehingga pemain merasa sentuhannya diakui secara nyata.
    /// </summary>
    [RequireComponent(typeof(Selectable))]
    public class UIButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [Header("Konfigurasi Skala")]
        [SerializeField] private float pressedScale = 0.94f;
        [SerializeField] private float popScale = 1.04f;
        [SerializeField] private bool playSound = true;

        private Vector3 originalScale;
        private Coroutine activeTween;

        private void Awake()
        {
            originalScale = transform.localScale;
            if (originalScale.sqrMagnitude < 0.001f)
            {
                originalScale = Vector3.one;
            }
        }

        private void OnEnable()
        {
            if (originalScale.sqrMagnitude > 0.001f)
            {
                transform.localScale = originalScale;
            }
        }

        private void OnDisable()
        {
            if (activeTween != null)
            {
                StopCoroutine(activeTween);
                activeTween = null;
            }
            if (originalScale.sqrMagnitude > 0.001f)
            {
                transform.localScale = originalScale;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            var sel = GetComponent<Selectable>();
            if (sel != null && !sel.interactable) return;

            if (playSound && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayButtonClickSFX();
            }
            MobileHapticFeedback.TriggerSelectionClick();

            StartScaleTween(originalScale * pressedScale, 0.08f, Ease.OutCubic);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            var sel = GetComponent<Selectable>();
            if (sel != null && !sel.interactable) return;

            if (gameObject.activeInHierarchy)
            {
                if (activeTween != null) StopCoroutine(activeTween);
                activeTween = StartCoroutine(PopAndSettle());
            }
        }

        private IEnumerator PopAndSettle()
        {
            Vector3 from = transform.localScale;
            Vector3 pop = originalScale * popScale;
            yield return Ease.Tween(0.12f, t => transform.localScale = Vector3.Lerp(from, pop, t), Ease.OutBack, true);
            yield return Ease.Tween(0.10f, t => transform.localScale = Vector3.Lerp(pop, originalScale, t), Ease.OutCubic, true);
            transform.localScale = originalScale;
            activeTween = null;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            var sel = GetComponent<Selectable>();
            if (sel != null && !sel.interactable) return;

            if (transform.localScale == originalScale)
            {
                StartScaleTween(originalScale * 1.02f, 0.1f, Ease.OutCubic);
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            StartScaleTween(originalScale, 0.1f, Ease.OutCubic);
        }

        private void StartScaleTween(Vector3 target, float duration, System.Func<float, float> ease)
        {
            if (!gameObject.activeInHierarchy) return;
            if (activeTween != null) StopCoroutine(activeTween);
            Vector3 start = transform.localScale;
            activeTween = StartCoroutine(Ease.Tween(duration, t => transform.localScale = Vector3.Lerp(start, target, t), ease, true));
        }
    }
}
