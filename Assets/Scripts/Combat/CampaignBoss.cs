using UnityEngine;

public sealed class CampaignBoss : MonoBehaviour
{
    [SerializeField] private bool mist;
    private EnemyHealth health;
    private EnemyRoute route;
    private LineRenderer ring;
    private Material warningMaterial;
    private float recoveryUntil;
    private float nextAction;
    private float actionStarted;
    private bool windingUp;
    private int act;
    private const float Windup = 1.8f;
    private const float Radius = 4.5f;
    public bool IsTelegraphing => windingUp;
    public string Status => windingUp
        ? (mist ? "Sắp rung chuông" : "Sắp nện đất")
        : Time.time < recoveryUntil ? "Hồi sức"
        : act == 3 ? "III · Cuồng nộ" : act == 2 ? "II · Phản công" : "I · Tiến quân";

    public void SetRoute(EnemyRoute value) => route = value;

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
        var warning = new GameObject("Boss Warning");
        warning.transform.SetParent(transform, false);
        ring = warning.AddComponent<LineRenderer>();
        var shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            warningMaterial = new Material(shader);
            ring.sharedMaterial = warningMaterial;
        }
        ring.useWorldSpace = false;
        ring.loop = true;
        ring.positionCount = 48;
        ring.widthMultiplier = .09f;
        ring.sortingOrder = 30;
        for (int i = 0; i < ring.positionCount; i++)
        {
            float angle = i * 2f * Mathf.PI / ring.positionCount;
            ring.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * Radius);
        }
        ring.enabled = false;
        nextAction = Time.time + 7f;
    }

    private void Update()
    {
        if (!health.IsAlive)
        {
            ring.enabled = false;
            windingUp = false;
            return;
        }

        float ratio = health.CurrentHealth / health.MaxHealth;
        act = ratio > .70f ? 1 : ratio > .35f ? 2 : 3;
        if (!windingUp)
        {
            if (Time.time < nextAction || route == null) return;
            actionStarted = Time.time;
            windingUp = ring.enabled = true;
        }

        float progress = Mathf.Clamp01((Time.time - actionStarted) / Windup);
        Color color = mist ? new Color(.55f,.83f,1f) : new Color(1f,.44f,.20f);
        color.a = Mathf.Lerp(.32f, 1f, progress);
        ring.startColor = ring.endColor = color;
        if (progress < 1f) return;

        windingUp = ring.enabled = false;
        if (mist)
        {
            var group = transform.parent.GetComponentsInChildren<EnemyRouteFollower>();
            foreach (var ally in group)
                if (ally != null && ally.gameObject != gameObject && InRange(ally.transform.position))
                    ally.BoostSpeed(1.35f + .10f * (act - 1), 3f);
        }
        else
        {
            foreach (var tower in FindObjectsByType<BoneLilyTower>())
                if (tower.gameObject.scene == gameObject.scene && InRange(tower.transform.position))
                    tower.SuppressFor(1.6f + .4f * (act - 1));
        }
        recoveryUntil = Time.time + 1.2f;
        nextAction = Time.time + (act == 1 ? 11f : act == 2 ? 8f : 6f);
    }

    private void OnDestroy()
    {
        if (warningMaterial != null) Destroy(warningMaterial);
    }

    private bool InRange(Vector3 point) => ((Vector2)(point - transform.position)).sqrMagnitude <= Radius * Radius;
}
