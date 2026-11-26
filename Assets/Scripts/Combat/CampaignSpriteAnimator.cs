using System.Collections.Generic;
using UnityEngine;

public sealed class CampaignSpriteAnimator : MonoBehaviour
{
    [SerializeField] private Texture2D sheet;
    [SerializeField] private bool tower;
    private float attackStarted = float.NegativeInfinity;
    public void PlayAttack() => attackStarted = Time.time;
    [SerializeField] private int[] cutsX;
    [SerializeField] private int[] cutsY;
    private static readonly Dictionary<Texture2D, Sprite[]> FramesBySheet = new();
    private Sprite[] frames;
    private SpriteRenderer art;
    private EnemyHealth health;
    private EnemyRouteFollower movement;
    private EnemySiegeAttack siege;
    private CampaignBoss boss;
    private int row;
    private bool facingLeft;
    private float elapsed;
    private const float FrameTime = .16f;
    public float DeathDuration => 4 * FrameTime;

    private void Awake()
    {
        art = GetComponent<SpriteRenderer>();
        health = GetComponentInParent<EnemyHealth>();
        movement = GetComponentInParent<EnemyRouteFollower>();
        siege = GetComponentInParent<EnemySiegeAttack>();
        boss = GetComponentInParent<CampaignBoss>();
        frames = GetFrames();
        art.sprite = frames[0];
    }

    public Sprite PreviewSprite => GetFrames()[0];

    private Sprite[] GetFrames()
    {
        if (!FramesBySheet.TryGetValue(sheet, out Sprite[] cached))
        {
            int rows = tower ? 2 : 5;
            cached = new Sprite[rows * 4];
            var source = GetComponent<SpriteRenderer>().sprite;
            float width = Mathf.Max(1f, source != null ? source.bounds.size.x : 1f);
            float pixelsPerUnit = sheet.width / 4f / (width * 1.25f);
            for (int y = 0; y < rows; y++)
            for (int x = 0; x < 4; x++)
            {
                int left = x == 0 ? 0 : cutsX[x - 1];
                int right = x == 3 ? sheet.width : cutsX[x];
                int top = y == 0 ? 0 : cutsY[y - 1];
                int bottom = y == rows - 1 ? sheet.height : cutsY[y];
                cached[y * 4 + x] = Sprite.Create(sheet, new Rect(left, sheet.height - bottom, right - left, bottom - top),
                    new Vector2(.5f, .1f), pixelsPerUnit);
            }
            FramesBySheet.Add(sheet, cached);
        }
        return cached;
    }

    private void LateUpdate()
    {
        if (tower)
        {
            float attackAge = Time.time - attackStarted;
            int towerFrame = attackAge < FrameTime * 4 ? 4 + Mathf.FloorToInt(attackAge / FrameTime)
                : Mathf.FloorToInt(Time.time / .22f) % 4;
            art.sprite = frames[towerFrame];
            return;
        }
        Vector3 delta = movement.FrameMovement;
        bool walking = delta.sqrMagnitude > .000001f;
        int nextRow = row;
        if (health.HasDied) nextRow = 4;
        else if (siege.IsAttacking || (boss != null && boss.IsTelegraphing)) nextRow = 3;
        else if (walking)
        {
            nextRow = Mathf.Abs(delta.y) > Mathf.Abs(delta.x) * 1.15f ? delta.y > 0 ? 2 : 1 : 0;
            if (nextRow == 0) facingLeft = delta.x < 0;
        }
        else if (row > 2) nextRow = 0;

        if (nextRow != row) elapsed = 0;
        row = nextRow;
        if (walking || row >= 3) elapsed += Time.deltaTime;
        int frame = Mathf.FloorToInt(elapsed / FrameTime);
        art.sprite = frames[row * 4 + (row >= 3 ? Mathf.Min(frame, 3) : walking ? frame % 4 : 0)];
        art.flipX = (row == 0 || row >= 3) && facingLeft;
    }
}
