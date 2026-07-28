using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class InteractableUIFeedback : MonoBehaviour
{
    public static InteractableUIFeedback Instance { get; private set; }

    public RectTransform targetRectTransform;
    public TMP_Text targetText;
    public Image targetImage;
    public CanvasGroup canvasGroup;

    private Transform target;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void SetTarget(Transform target)
    {
        this.target = target;
        UpdatePosition();
    }

    public void ClearTarget()
    {
        target = null;
    }

    public void ClearFeedback()
    {
        ClearTarget();

        if (targetText != null) targetText.text = string.Empty;
        if (targetImage != null) targetImage.sprite = null;

        SetVisible(false);
    }

    public void SetText(string text)
    {
        if (targetText != null && text != null) targetText.text = text;
    }

    public void SetSprite(Sprite sprite)
    {
        if (targetImage != null && sprite != null) targetImage.sprite = sprite;
    }

    public void SetFeedback(Transform target, string text, Sprite sprite)
    {
        SetVisible(true);
        SetTarget(target);
        SetText(text);
        SetSprite(sprite);
    }

    private void SetVisible(bool visible)
    {
        if (canvasGroup == null) return;

        canvasGroup.alpha = visible ? 1f : 0f;
        canvasGroup.interactable = visible;
        canvasGroup.blocksRaycasts = visible;
    }

    private void LateUpdate()
    {
        UpdatePosition();
    }

    private void UpdatePosition()
    {
        if (target == null || targetRectTransform == null) return;

        Canvas canvas = targetRectTransform.GetComponentInParent<Canvas>();
        if (canvas == null) return;

        RectTransform canvasRectTransform = canvas.transform as RectTransform;
        if (canvasRectTransform == null) return;

        Camera worldCamera = canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
        if (worldCamera == null) return;

        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : worldCamera;
        Vector2 screenPoint = worldCamera.WorldToScreenPoint(target.position);

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRectTransform, screenPoint, uiCamera, out Vector2 localPoint))
        {
            targetRectTransform.anchoredPosition = localPoint;
        }
    }
}
