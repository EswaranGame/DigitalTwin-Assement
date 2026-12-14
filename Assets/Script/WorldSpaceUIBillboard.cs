
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class WorldSpaceUIBillboard : MonoBehaviour
{
    public enum BillboardMode
    {
        FullFacing,
        YAxisOnly
    }

    [Header("Camera")]
    public Camera targetCamera;

    [Header("Billboard Settings")]
    public BillboardMode mode = BillboardMode.FullFacing;
    public bool smoothRotation = true;
    public float rotationSpeed = 10f;
    public bool flip180 = false;
    public bool showOnStart = false;

    [Header("Popup Settings")]
    public GameObject popupObject;
    public CanvasGroup canvasGroup;

    [Header("Enable Delay")]
    public float enableDelay = 1f;

    public float popupDuration = 0.35f;
    public float popupScale = 1f;
    public Ease showEase = Ease.OutBack;
    public Ease hideEase = Ease.InBack;

    private Vector3 originalScale;
    private Tween popupTween;


    private void Awake()
    {
        if (popupObject == null)
        {
            popupObject = gameObject;
        }

        originalScale = popupObject.transform.localScale;

        if (canvasGroup == null)
        {
            canvasGroup = popupObject.GetComponent<CanvasGroup>();
        }
    }

    private void Start()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;

        if (showOnStart)
        {
            popupObject.SetActive(false);
            Invoke(nameof(ShowPopup), enableDelay);
        }
        else
        {
            popupObject.SetActive(false);
        }
    }

    public void ShowPopup()
    {
        if (popupObject == null)
            return;

        popupTween?.Kill();
        CancelInvoke(nameof(PlayShowAnimation));

        popupObject.SetActive(false);

        Invoke(nameof(PlayShowAnimation), enableDelay);
    }

    private void PlayShowAnimation()
    {
        popupObject.SetActive(true);
        popupObject.transform.localScale = Vector3.zero;

        if (canvasGroup != null)
            canvasGroup.alpha = 0f;

        Sequence sequence = DOTween.Sequence();

        sequence.Append(
            popupObject.transform.DOScale(
                originalScale * popupScale,
                popupDuration
            ).SetEase(showEase)
        );

        if (canvasGroup != null)
            sequence.Join(canvasGroup.DOFade(1f, popupDuration));

        popupTween = sequence;
    }

    public void HidePopup()
    {
        if (popupObject == null)
        {
            Debug.LogError("Popup Object is not assigned!");
            return;
        }

        popupTween?.Kill();

        Sequence sequence = DOTween.Sequence();

        sequence.Append(
            popupObject.transform.DOScale(
                Vector3.zero,
                popupDuration
            ).SetEase(hideEase)
        );

        if (canvasGroup != null)
            sequence.Join(canvasGroup.DOFade(0f, popupDuration));

        sequence.OnComplete(() =>
        {
            popupObject.SetActive(false);
        });

        popupTween = sequence;
    }

    public void TogglePopup()
    {
        if (popupObject == null)
            return;

        if (popupObject.activeSelf)
            HidePopup();
        else
            ShowPopup();
    }


    private void LateUpdate()
    {
        if (targetCamera == null)
            return;

        Quaternion targetRotation;

        if (mode == BillboardMode.FullFacing)
        {
            targetRotation = targetCamera.transform.rotation;
        }
        else
        {
            Vector3 direction =
                targetCamera.transform.position - transform.position;

            direction.y = 0f;

            if (direction.sqrMagnitude < 0.001f)
                return;

            targetRotation = Quaternion.LookRotation(-direction);
        }

        if (flip180)
            targetRotation *= Quaternion.Euler(0f, 180f, 0f);

        if (smoothRotation)
        {
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
        }
        else
        {
            transform.rotation = targetRotation;
        }
    }
}
