using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using DG.Tweening;
using System.Collections.Generic;

public class ButtonImageHoverEffect : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler
{
    [System.Serializable]
    public class ImageItem
    {
        public Image imageObject;

        [Tooltip("Delay before this image appears")]
        public float delay = 0.2f;
    }

    [Header("Hover Images")]
    public List<ImageItem> imageList = new List<ImageItem>();

    [Header("Hover Animation")]
    public float animationDuration = 0.5f;
    public float startScale = 0.3f;
    public Ease showEase = Ease.OutBack;
    public Ease hideEase = Ease.InBack;

    private Sequence animationSequence;

    private CanvasGroup GetCanvasGroup(GameObject obj)
    {
        CanvasGroup group = obj.GetComponent<CanvasGroup>();

        if (group == null)
            group = obj.AddComponent<CanvasGroup>();

        return group;
    }

    private void Start()
    {
        PrepareHoverImages();
    }

    private void PrepareHoverImages()
    {
        foreach (ImageItem item in imageList)
        {
            if (item.imageObject == null)
                continue;

            Image img = item.imageObject;
            GameObject obj = img.gameObject;

            CanvasGroup group = GetCanvasGroup(obj);

            img.raycastTarget = false;
            group.alpha = 0f;

            img.rectTransform.localScale =
                Vector3.one * startScale;

            obj.SetActive(false);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        ShowImages();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        HideImages();
    }

    private void ShowImages()
    {
        animationSequence?.Kill();
        animationSequence = DOTween.Sequence();

        foreach (ImageItem item in imageList)
        {
            if (item.imageObject == null)
                continue;

            Image img = item.imageObject;
            GameObject obj = img.gameObject;

            CanvasGroup group = GetCanvasGroup(obj);

            obj.SetActive(true);

            img.rectTransform.localScale =
                Vector3.one * startScale;

            group.alpha = 0f;

            animationSequence.Insert(
                item.delay,
                img.rectTransform.DOScale(
                    Vector3.one,
                    animationDuration
                ).SetEase(showEase)
            );

            animationSequence.Insert(
                item.delay,
                group.DOFade(1f, animationDuration)
            );
        }
    }

    private void HideImages()
    {
        animationSequence?.Kill();
        animationSequence = DOTween.Sequence();

        for (int i = imageList.Count - 1; i >= 0; i--)
        {
            ImageItem item = imageList[i];

            if (item.imageObject == null)
                continue;

            Image img = item.imageObject;
            GameObject obj = img.gameObject;

            if (!obj.activeSelf)
                continue;

            CanvasGroup group = GetCanvasGroup(obj);
            RectTransform rect = img.rectTransform;

            float hideDelay = item.delay;
            GameObject target = obj;

            animationSequence.Insert(
                hideDelay,
                rect.DOScale(
                    Vector3.one * startScale,
                    animationDuration
                ).SetEase(hideEase)
            );

            animationSequence.Insert(
                hideDelay,
                group.DOFade(0f, animationDuration)
            );

            animationSequence.InsertCallback(
                hideDelay + animationDuration,
                () =>
                {
                    if (target != null)
                        target.SetActive(false);
                }
            );
        }
    }

    private void OnDestroy()
    {
        animationSequence?.Kill();

        foreach (ImageItem item in imageList)
        {
            if (item.imageObject != null)
            {
                item.imageObject.rectTransform.DOKill();

                CanvasGroup group =
                    item.imageObject.GetComponent<CanvasGroup>();

                if (group != null)
                    group.DOKill();
            }
        }
    }
}