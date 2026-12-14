
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;

public class ParentChildPopupEffect : MonoBehaviour
{
    [Header("Parent Object")]
    [SerializeField] private GameObject parentObject;

    [Header("Show Animation")]
    [SerializeField] private float showStartDelay = 0.2f;
    [SerializeField] private float showChildDelay = 0.15f;

    [Header("Hide Animation")]
    [SerializeField] private float hideStartDelay = 0.1f;
    [SerializeField] private float hideChildDelay = 0.1f;

    [Header("Animation Settings")]
    [SerializeField] private float animationDuration = 0.5f;
    [SerializeField] private float startScale = 0.3f;

    [Header("Animation Ease")]
    [SerializeField] private Ease showEase = Ease.OutBack;
    [SerializeField] private Ease hideEase = Ease.InBack;

    private class ChildData
    {
        public GameObject obj;
        public CanvasGroup canvasGroup;
        public RectTransform rectTransform;
        public Vector3 originalScale;
    }

    private List<ChildData> children = new List<ChildData>();

    private Sequence animationSequence;

    private void Awake()
    {
        CollectChildren();
    }

    private void CollectChildren()
    {
        children.Clear();

        if (parentObject == null)
            return;

        foreach (Transform child in parentObject.transform)
        {
            ChildData data = new ChildData();

            data.obj = child.gameObject;
            data.rectTransform = child.GetComponent<RectTransform>();

            data.canvasGroup = child.GetComponent<CanvasGroup>();

            if (data.canvasGroup == null)
                data.canvasGroup = child.gameObject.AddComponent<CanvasGroup>();

            data.originalScale = child.localScale;

            children.Add(data);
        }
    }

    // SHOW ALL CHILDREN
    public void ShowAllChildren()
    {
        StartCoroutine(ShowAllChildrenAndWait());
    }

    public IEnumerator ShowAllChildrenAndWait()
    {
        StopCurrentAnimation();

        if (parentObject == null)
            yield break;

        parentObject.SetActive(true);

        Sequence sequence = DOTween.Sequence();
        animationSequence = sequence;

        sequence.SetUpdate(true);

        float currentDelay = showStartDelay;

        foreach (ChildData child in children)
        {
            if (child.obj == null)
                continue;

            child.obj.SetActive(true);

            child.canvasGroup.alpha = 0f;
            child.canvasGroup.interactable = false;
            child.canvasGroup.blocksRaycasts = false;

            child.rectTransform.localScale =
                child.originalScale * startScale;

            sequence.Insert(
                currentDelay,
                child.rectTransform.DOScale(
                    child.originalScale,
                    animationDuration
                ).SetEase(showEase)
            );

            sequence.Insert(
                currentDelay,
                child.canvasGroup.DOFade(
                    1f,
                    animationDuration
                )
            );

            CanvasGroup group = child.canvasGroup;

            sequence.InsertCallback(
                currentDelay + animationDuration,
                () =>
                {
                    if (group != null)
                    {
                        group.interactable = true;
                        group.blocksRaycasts = true;
                    }
                }
            );

            currentDelay += showChildDelay;
        }

        yield return sequence.WaitForCompletion();

        if (animationSequence == sequence)
            animationSequence = null;
    }

    // HIDE ALL CHILDREN
    public void HideAllChildren()
    {
        StartCoroutine(HideAllChildrenAndWait());
    }

    public IEnumerator HideAllChildrenAndWait()
    {
        StopCurrentAnimation();

        if (parentObject == null)
            yield break;

        Sequence sequence = DOTween.Sequence();
        animationSequence = sequence;

        sequence.SetUpdate(true);

        float currentDelay = hideStartDelay;

        // Hide children in reverse order.
        for (int i = children.Count - 1; i >= 0; i--)
        {
            ChildData child = children[i];

            if (child.obj == null || !child.obj.activeSelf)
                continue;

            child.canvasGroup.interactable = false;
            child.canvasGroup.blocksRaycasts = false;

            sequence.Insert(
                currentDelay,
                child.rectTransform.DOScale(
                    child.originalScale * startScale,
                    animationDuration
                ).SetEase(hideEase)
            );

            sequence.Insert(
                currentDelay,
                child.canvasGroup.DOFade(
                    0f,
                    animationDuration
                )
            );

            GameObject target = child.obj;

            sequence.InsertCallback(
                currentDelay + animationDuration,
                () =>
                {
                    if (target != null)
                        target.SetActive(false);
                }
            );

            currentDelay += hideChildDelay;
        }

        // Disable parent only after all children finish hiding.
        sequence.OnComplete(() =>
        {
            //if (parentObject != null)
            //    parentObject.SetActive(false);
        });

        yield return sequence.WaitForCompletion();

        if (animationSequence == sequence)
            animationSequence = null;
    }

    private void StopCurrentAnimation()
    {
        if (animationSequence != null)
        {
            animationSequence.Kill();
            animationSequence = null;
        }
    }

    private void OnDestroy()
    {
        StopCurrentAnimation();
    }
}
