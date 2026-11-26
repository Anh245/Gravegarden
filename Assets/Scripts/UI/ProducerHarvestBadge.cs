using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class ProducerHarvestBadge
{
    private static readonly Color IdleBorder = new(0.34f, 0.29f, 0.43f);
    private static readonly Color FullBorder = new(0.82f, 0.59f, 0.25f);
    private static readonly Color IdleText = new(0.88f, 0.84f, 0.94f);
    private static readonly Color FullText = new(1f, 0.87f, 0.61f);

    private readonly RectTransform canvasRect;
    private readonly RectTransform root;
    private readonly SpriteRenderer buildingArt;
    private readonly Camera worldCamera;
    private readonly Camera canvasCamera;
    private readonly Image border;
    private readonly Image fill;
    private readonly Button button;
    private readonly TMP_Text label;
    private int lastAmount = -1;
    private int lastCapacity = -1;
    private bool lastFull;

    public ProducerHarvestBadge(Canvas canvas, Camera camera, SpriteRenderer art, TMP_FontAsset font,
        Sprite coin, UnityEngine.Events.UnityAction collect)
    {
        canvasRect = (RectTransform)canvas.transform;
        worldCamera = camera;
        canvasCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        buildingArt = art;

        border = AddImage(canvasRect, "Harvest Badge", IdleBorder, Vector2.one * 0.5f, Vector2.one * 0.5f,
            new Vector2(-79, 0), new Vector2(79, 42));
        root = border.rectTransform;
        root.SetAsFirstSibling();
        root.gameObject.SetActive(false);
        Image background = AddImage(root, "Surface", new Color(0.09f, 0.07f, 0.13f, 0.98f),
            Vector2.zero, Vector2.one, new Vector2(2, 2), new Vector2(-2, -2));
        button = root.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        var colors = button.colors;
        colors.highlightedColor = new Color(1.26f, 1.20f, 1.30f);
        colors.pressedColor = new Color(0.80f, 0.76f, 0.91f);
        colors.colorMultiplier = 1.2f;
        button.colors = colors;
        button.onClick.AddListener(collect);

        if (coin != null)
        {
            Image icon = AddImage(root, "Gravecoin", new Color(1f, 0.88f, 0.66f),
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, -10), new Vector2(30, 10));
            icon.sprite = coin;
            icon.preserveAspect = true;
        }
        var textObject = new GameObject("Storage", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(root, false);
        label = textObject.GetComponent<TextMeshProUGUI>();
        Stretch(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(coin != null ? 35 : 9, 8), new Vector2(-9, -4));
        if (font != null) label.font = font;
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = 19f;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;

        Image track = AddImage(root, "Storage Track", new Color(0.22f, 0.18f, 0.28f),
            Vector2.zero, Vector2.right, new Vector2(7, 4), new Vector2(-7, 7));
        fill = AddImage(track.rectTransform, "Storage Fill", IdleBorder, Vector2.zero, Vector2.up, Vector2.zero, Vector2.zero);
    }

    public void Refresh(int amount, int capacity, bool canCollect, bool visible)
    {
        if (root == null) return;
        bool onScreen = false;
        if (visible && buildingArt != null && worldCamera != null)
        {
            Bounds bounds = buildingArt.bounds;
            Vector3 screen = worldCamera.WorldToScreenPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));
            Vector2 point = default;
            onScreen = screen.z > 0 && worldCamera.pixelRect.Contains(screen)
                && RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, canvasCamera, out point);
            if (onScreen)
            {
                Rect area = canvasRect.rect;
                Vector2 offset = new(0f, 7f);
                root.localPosition = (Vector3)(point + offset + new Vector2(0f, root.rect.height * 0.5f));
                onScreen = point.x - 79 >= area.xMin && point.x + 79 <= area.xMax && point.y + 49 <= area.yMax;
            }
        }
        if (root.gameObject.activeSelf != onScreen) root.gameObject.SetActive(onScreen);
        if (!onScreen) return;

        button.interactable = canCollect;
        border.raycastTarget = canCollect;
        bool full = amount >= capacity;
        if (amount == lastAmount && capacity == lastCapacity && full == lastFull) return;

        lastAmount = amount;
        lastCapacity = capacity;
        lastFull = full;
        border.color = fill.color = full ? FullBorder : IdleBorder;
        label.color = full ? FullText : IdleText;
        label.text = full ? $"Thu {amount}" : $"{amount} / {capacity}";
        fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01((float)amount / Mathf.Max(1, capacity)), 1f);
    }

    public void Hide()
    {
        if (root != null) root.gameObject.SetActive(false);
    }

    public void Destroy()
    {
        if (root != null) Object.Destroy(root.gameObject);
    }

    private static Image AddImage(RectTransform parent, string name, Color color,
        Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        Stretch(image.rectTransform, min, max, offsetMin, offsetMax);
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static void Stretch(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }
}
