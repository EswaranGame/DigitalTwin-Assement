using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class TargetImagePopup : MonoBehaviour
{
    public Image targetImage;

    [Header("Popup Settings")]
    public float originalScale = 0.04f;
    public float startScale = 0.6f;
    public float bounceScale = 1.08f;
    public float duration = 0.7f;

    [Header("Close Settings")]
    public float closeDuration = 0.3f;

    [Header("Auto Open")]
    public bool openOnStart = true;
    public float delay = 0.3f;

    public bool IsOpen { get; private set; }

    private CanvasGroup canvasGroup;
    private RectTransform rect;
    private Sequence seq;

    private void Awake()
    {
        if (targetImage == null)
            targetImage = GetComponent<Image>();

        rect = targetImage.rectTransform;

        canvasGroup = targetImage.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = targetImage.gameObject.AddComponent<CanvasGroup>();
    }

    private void Start()
    {
        if (openOnStart)
        {
            PlayOpen(delay);
        }
        else
        {
            SetClosedInstant();
        }
    }

    // ---------- Call these from your buttons ----------

    public void Open()
    {
        if (IsOpen) return;
        PlayOpen(0f);
    }

    public void Close()
    {
        if (!IsOpen) return;
        PlayClose();
    }

    public void Toggle()
    {
        if (IsOpen) Close();
        else Open();
    }

    // ---------- Internal ----------

    private void PlayOpen(float startDelay)
    {
        KillTween();
        IsOpen = true;

        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;

        rect.localScale = Vector3.one * originalScale * startScale;
        canvasGroup.alpha = 0f;

        seq = DOTween.Sequence().SetLink(gameObject);

        seq.AppendInterval(startDelay);

        seq.Append(rect.DOScale(
            Vector3.one * originalScale * bounceScale,
            duration * 0.7f
        ).SetEase(Ease.OutCubic));

        seq.Append(rect.DOScale(
            Vector3.one * originalScale,
            duration * 0.3f
        ).SetEase(Ease.OutBack));

        seq.Insert(startDelay, canvasGroup.DOFade(1f, duration));
    }

    private void PlayClose()
    {
        KillTween();
        IsOpen = false;

        // Stop clicks on the popup while it is closing
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        seq = DOTween.Sequence().SetLink(gameObject);

        seq.Append(rect.DOScale(
            Vector3.one * originalScale * startScale,
            closeDuration
        ).SetEase(Ease.InBack));

        seq.Join(canvasGroup.DOFade(0f, closeDuration));
    }

    private void SetClosedInstant()
    {
        KillTween();
        IsOpen = false;

        rect.localScale = Vector3.one * originalScale * startScale;
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }

    private void KillTween()
    {
        if (seq != null && seq.IsActive())
            seq.Kill();
    }

    private void OnDestroy()
    {
        KillTween();
    }
}