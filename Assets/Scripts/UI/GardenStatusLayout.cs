using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class GardenStatusLayout
{
    public static readonly Color Gold = new(1f, 0.83f, 0.53f);
    public static readonly Color Muted = new(0.77f, 0.73f, 0.83f);

    public static RectTransform Card(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.color = new Color(0.075f, 0.055f, 0.115f, 0.96f);
        image.raycastTarget = false;
        var outline = image.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.37f, 0.28f, 0.47f, 0.9f);
        outline.effectDistance = new Vector2(1, -1);
        Place(image.rectTransform, anchor, position, size);
        return image.rectTransform;
    }

    public static void Label(TMP_Text text, Transform parent, Vector2 anchor, Vector2 position, Vector2 size,
        float fontSize, Color color)
    {
        text.transform.SetParent(parent, false);
        Place(text.rectTransform, anchor, position, size);
        text.fontSize = fontSize;
        text.enableAutoSizing = false;
        text.color = color;
        text.raycastTarget = false;
        text.alignment = TextAlignmentOptions.Center;
        text.margin = Vector4.zero;
    }

    public static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
