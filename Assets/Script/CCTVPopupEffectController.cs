
using System.Collections;
using UnityEngine;

public class CCTVPopupEffectController : MonoBehaviour
{
    [Header("Popup Object")]
    [SerializeField] private GameObject popupObject;

    [Header("Animation Settings")]
    [SerializeField] private float animationDuration = 0.4f;
    [SerializeField] private float startScale = 0.75f;
    [SerializeField] private float overshootScale = 1.05f;

    private CanvasGroup canvasGroup;
    private Coroutine animationRoutine;

    private Vector3 originalScale;
    private bool isInitialized;

    private void Awake()
    {
        if (popupObject == null)
            popupObject = gameObject;

        canvasGroup = popupObject.GetComponent<CanvasGroup>();

        if (canvasGroup == null)
            canvasGroup = popupObject.AddComponent<CanvasGroup>();

        originalScale = popupObject.transform.localScale;

        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        isInitialized = true;

        // Hide initially
        if (popupObject != gameObject)
            popupObject.SetActive(false);
    }

    // SHOW POPUP
    public void ShowPopup()
    {
        if (!isInitialized || popupObject == null)
            return;

        StopCurrentAnimation();

        popupObject.SetActive(true);

        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        popupObject.transform.localScale = originalScale * startScale;

        animationRoutine = StartCoroutine(ShowRoutine());
    }

    // HIDE POPUP
    public void HidePopup()
    {
        if (!isInitialized || popupObject == null)
            return;

        if (!popupObject.activeSelf)
            return;

        StopCurrentAnimation();

        animationRoutine = StartCoroutine(HideRoutine());
    }

    private IEnumerator ShowRoutine()
    {
        float elapsed = 0f;

        while (elapsed < animationDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / animationDuration);

            canvasGroup.alpha = Mathf.SmoothStep(0f, 1f, t);

            float scaleT = EaseOutBack(t);
            float scale = Mathf.Lerp(startScale, overshootScale, scaleT);

            popupObject.transform.localScale = originalScale * scale;

            yield return null;
        }

        float settleDuration = 0.12f;
        elapsed = 0f;

        Vector3 currentScale = popupObject.transform.localScale;

        while (elapsed < settleDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.SmoothStep(0f, 1f,
                Mathf.Clamp01(elapsed / settleDuration));

            popupObject.transform.localScale =
                Vector3.Lerp(currentScale, originalScale, t);

            yield return null;
        }

        popupObject.transform.localScale = originalScale;
        canvasGroup.alpha = 1f;

        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;

        animationRoutine = null;
    }

    private IEnumerator HideRoutine()
    {
        float elapsed = 0f;

        Vector3 start = popupObject.transform.localScale;
        Vector3 target = originalScale * startScale;

        while (elapsed < animationDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / animationDuration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            canvasGroup.alpha = 1f - smoothT;

            popupObject.transform.localScale =
                Vector3.Lerp(start, target, smoothT);

            yield return null;
        }

        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        popupObject.transform.localScale = originalScale;
        popupObject.SetActive(false);

        animationRoutine = null;
    }

    private float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;

        return 1f + c3 * Mathf.Pow(t - 1f, 3f)
                   + c1 * Mathf.Pow(t - 1f, 2f);
    }

    private void StopCurrentAnimation()
    {
        if (animationRoutine != null)
        {
            StopCoroutine(animationRoutine);
            animationRoutine = null;
        }
    }
}
