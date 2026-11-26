using UnityEngine;
using UnityEngine.UI;

public sealed class MenuBattleDemo : MonoBehaviour
{
    private const float ShotDuration = 7f;
    private const float SpawnInterval = 1.5f;
    private readonly Image[] enemies = new Image[8];
    private readonly Image[] bolts = new Image[8];
    private RectTransform stage;
    private Image shade;
    private float startedAt;

    private static readonly Vector2[] Cameras =
    {
        new(0.40f, 0.54f), new(0.51f, 0.59f), new(0.46f, 0.41f)
    };

    public void Initialize(Canvas canvas, Sprite ground, Sprite[] buildings, Sprite[] units)
    {
        var viewport = new GameObject("Menu Battle", typeof(RectTransform), typeof(RectMask2D));
        var rect = (RectTransform)viewport.transform;
        rect.SetParent(canvas.transform, false);
        rect.SetAsFirstSibling();
        Stretch(rect);

        stage = MakeImage(rect, ground, Vector2.one * 0.5f, Vector2.zero).rectTransform;
        Stretch(stage);
        stage.GetComponent<Image>().color = new Color(0.78f, 0.81f, 0.9f);
        int[] columns = {30, 42, 38, 32, 36, 40, 44, 34, 38, 52, 58};
        int[] rows = {18, 18, 18, 28, 28, 28, 28, 18, 16, 22, 22};
        for (int i = 0; i < Mathf.Min(buildings.Length, columns.Length); i++)
            if (buildings[i] != null) MakeImage(stage, buildings[i], new Vector2(columns[i] / 86f, 1f - rows[i] / 48f), new Vector2(92, 92));
        for (int i = 0; i < enemies.Length; i++)
        {
            enemies[i] = MakeImage(stage, units[i % units.Length], Vector2.zero, new Vector2(65, 65));
            bolts[i] = MakeImage(stage, null, Vector2.zero, new Vector2(18, 5));
            bolts[i].color = new Color(0.74f, 0.96f, 0.48f);
        }
        shade = MakeImage(rect, null, Vector2.one * 0.5f, Vector2.zero);
        Stretch(shade.rectTransform);
        startedAt = Time.unscaledTime;
    }

    private void Update()
    {
        if (stage == null) return;
        float elapsed = Time.unscaledTime - startedAt;
        int shot = Mathf.FloorToInt(elapsed / ShotDuration) % Cameras.Length;
        float shotTime = elapsed % ShotDuration;
        float zoom = shot == 1 ? 1.8f : 1.5f;
        stage.localScale = new Vector3(zoom, zoom, 1f);
        Vector2 offset = Vector2.Scale(Vector2.one * 0.5f - Cameras[shot], stage.rect.size) * zoom;
        stage.anchoredPosition = offset;
        shade.color = new Color(0.04f, 0.05f, 0.08f, 0.19f + 0.5f * Mathf.Clamp01(1f - shotTime * 2f));

        for (int i = 0; i < enemies.Length; i++)
        {
            float age = Mathf.Repeat(elapsed + i * SpawnInterval, enemies.Length * SpawnInterval);
            float progress = Mathf.Clamp01(age / 8f);
            float lane = i % 2 == 0 ? 0.52f : 0.36f;
            Vector2 enemyPoint = new(Mathf.Lerp(i % 2 == 0 ? 0.06f : 0.94f, 0.47f, progress),
                lane + Mathf.Sin(progress * Mathf.PI) * 0.09f);
            Position(enemies[i].rectTransform, enemyPoint);
            enemies[i].enabled = enemies[i].sprite != null;
            enemies[i].color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01((age - 7.6f) / 0.4f));
            enemies[i].rectTransform.anchoredPosition = new Vector2(0, Mathf.Abs(Mathf.Sin(age * 15f)) * 5f);
            float flight = Mathf.Repeat(age + i * 0.13f, 1.2f);
            bolts[i].enabled = progress is > 0.34f and < 1f && flight < 0.34f;
            if (!bolts[i].enabled) continue;
            Vector2 origin = new(i % 2 == 0 ? 0.37f : 0.50f, lane + 0.1f);
            Position(bolts[i].rectTransform, Vector2.Lerp(origin, enemyPoint, flight / 0.34f));
            Vector2 direction = Vector2.Scale(enemyPoint - origin, stage.rect.size);
            bolts[i].rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }
    }

    private static Image MakeImage(RectTransform parent, Sprite sprite, Vector2 point, Vector2 size)
    {
        var image = new GameObject(sprite != null ? sprite.name : "Effect", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.rectTransform.SetParent(parent, false);
        image.sprite = sprite;
        image.raycastTarget = false;
        image.preserveAspect = sprite != null && size != Vector2.zero;
        image.rectTransform.sizeDelta = size;
        Position(image.rectTransform, point);
        return image;
    }

    private static void Position(RectTransform rect, Vector2 point)
    {
        rect.anchorMin = rect.anchorMax = point;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
