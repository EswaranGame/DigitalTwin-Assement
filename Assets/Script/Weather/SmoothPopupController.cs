using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class SequentialPopupFade : MonoBehaviour
{
    [System.Serializable]
    public class PopupItem
    {
        public GameObject popupObject;

        [Tooltip("Delay before the NEXT object starts appearing (items overlap, so the popup feels smooth)")]
        public float delay = 0.1f;
    }

    [Header("Popup")]
    [SerializeField] private GameObject popupParent;

    [Header("Objects - Assign in Display Order")]
    [SerializeField]
    private List<PopupItem> popupObjects =
        new List<PopupItem>();

    [Header("Buttons")]
    [SerializeField] private Button openButton;
    [SerializeField] private Button closeButton;

    [Header("Animation Settings")]
    [SerializeField] private float showDuration = 0.3f;
    [SerializeField] private float hideDuration = 0.25f;
    [Tooltip("Gap between objects when closing (they overlap, so keep it small)")]
    [SerializeField] private float delayBetweenObjects = 0.04f;

    [Tooltip("Scale the objects start from / shrink back to. Use 0.8 - 0.9 for a soft effect")]
    [SerializeField] private float startScale = 0.85f;

    [Tooltip("OutCubic or OutQuad = smooth. OutBack = bouncy")]
    [SerializeField] private Ease showEase = Ease.OutCubic;

    [Tooltip("InCubic or InQuad = smooth. InBack makes a jerk before closing")]
    [SerializeField] private Ease hideEase = Ease.InCubic;

    [Header("Background (popupParent) Fade")]
    [SerializeField] private float parentFadeDuration = 0.25f;
    [SerializeField] private bool ignoreTimeScale = true;

    private Sequence animationSequence;
    private bool isOpen;

    private void Awake()
    {
        PreparePopupObjects();

        if (popupParent != null)
        {
            GetCanvasGroup(popupParent).alpha = 0f;
            popupParent.SetActive(false);
        }
    }

    private void Start()
    {
        if (openButton != null)
            openButton.onClick.AddListener(OpenPopup);

        if (closeButton != null)
            closeButton.onClick.AddListener(ClosePopup);
    }

    private void PreparePopupObjects()
    {
        foreach (PopupItem item in popupObjects)
        {
            if (item.popupObject == null)
                continue;

            GameObject obj = item.popupObject;
            CanvasGroup group = GetCanvasGroup(obj);

            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            obj.transform.localScale = Vector3.one * startScale;
            obj.SetActive(false);
        }
    }

    private CanvasGroup GetCanvasGroup(GameObject obj)
    {
        CanvasGroup group = obj.GetComponent<CanvasGroup>();

        if (group == null)
            group = obj.AddComponent<CanvasGroup>();

        return group;
    }

    private Sequence NewSequence()
    {
        return DOTween.Sequence()
            .SetUpdate(ignoreTimeScale)
            .SetLink(gameObject);
    }

    public void OpenPopup()
    {
        if (isOpen) return;
        isOpen = true;

        animationSequence?.Kill();

        CanvasGroup parentGroup = null;

        if (popupParent != null)
        {
            parentGroup = GetCanvasGroup(popupParent);

            if (!popupParent.activeSelf)
            {
                parentGroup.alpha = 0f;
                popupParent.SetActive(true);
            }

            parentGroup.interactable = true;
            parentGroup.blocksRaycasts = true;
        }

        animationSequence = NewSequence();

        if (parentGroup != null)
        {
            animationSequence.Insert(
                0f,
                parentGroup.DOFade(1f, parentFadeDuration)
                    .SetEase(Ease.OutQuad));
        }

        float time = parentGroup != null ? parentFadeDuration * 0.4f : 0f;

        foreach (PopupItem item in popupObjects)
        {
            if (item.popupObject == null)
                continue;

            GameObject obj = item.popupObject;
            CanvasGroup group = GetCanvasGroup(obj);
            Transform target = obj.transform;

            if (!obj.activeSelf)
            {
                group.alpha = 0f;
                target.localScale = Vector3.one * startScale;
            }

            group.interactable = false;
            group.blocksRaycasts = false;

            animationSequence.InsertCallback(time, () =>
            {
                if (obj != null)
                    obj.SetActive(true);
            });

            animationSequence.Insert(
                time,
                target.DOScale(Vector3.one, showDuration).SetEase(showEase));

            animationSequence.Insert(
                time,
                group.DOFade(1f, showDuration).SetEase(Ease.OutQuad));

            animationSequence.InsertCallback(time + showDuration, () =>
            {
                if (obj == null) return;

                group.interactable = true;
                group.blocksRaycasts = true;
            });


            time += Mathf.Max(item.delay, 0f);
        }
    }

    public void ClosePopup()
    {
        if (!isOpen) return;
        isOpen = false;

        animationSequence?.Kill();
        animationSequence = NewSequence();

        float time = 0f;
        float total = 0f;

        for (int i = popupObjects.Count - 1; i >= 0; i--)
        {
            PopupItem item = popupObjects[i];

            if (item.popupObject == null)
                continue;

            GameObject obj = item.popupObject;

            if (!obj.activeSelf)
                continue;

            CanvasGroup group = GetCanvasGroup(obj);
            Transform target = obj.transform;

            group.interactable = false;
            group.blocksRaycasts = false;

            animationSequence.Insert(
                time,
                target.DOScale(Vector3.one * startScale, hideDuration)
                    .SetEase(hideEase));

            animationSequence.Insert(
                time,
                group.DOFade(0f, hideDuration).SetEase(Ease.InQuad));

            animationSequence.InsertCallback(time + hideDuration, () =>
            {
                if (obj != null)
                    obj.SetActive(false);
            });

            total = time + hideDuration;
            time += delayBetweenObjects;
        }

        // Background fades out together with the children (no sudden disappear)
        if (popupParent != null)
        {
            CanvasGroup parentGroup = GetCanvasGroup(popupParent);

            parentGroup.interactable = false;
            parentGroup.blocksRaycasts = false;

            float parentDuration = Mathf.Max(parentFadeDuration, total);

            animationSequence.Insert(
                0f,
                parentGroup.DOFade(0f, parentDuration)
                    .SetEase(Ease.InOutSine));
        }

        animationSequence.OnComplete(() =>
        {
            if (popupParent != null)
                popupParent.SetActive(false);
        });
    }

    private void OnDestroy()
    {
        animationSequence?.Kill();

        foreach (PopupItem item in popupObjects)
        {
            if (item.popupObject == null)
                continue;

            item.popupObject.transform.DOKill();

            CanvasGroup group =
                item.popupObject.GetComponent<CanvasGroup>();

            if (group != null)
                group.DOKill();
        }

        if (popupParent != null)
        {
            CanvasGroup parentGroup = popupParent.GetComponent<CanvasGroup>();

            if (parentGroup != null)
                parentGroup.DOKill();
        }

        if (openButton != null)
            openButton.onClick.RemoveListener(OpenPopup);

        if (closeButton != null)
            closeButton.onClick.RemoveListener(ClosePopup);
    }
}