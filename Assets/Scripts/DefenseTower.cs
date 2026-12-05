using System.Collections.Generic;
using UnityEngine;

public enum TowerRole { Fairy, Elf, Snake }

public sealed class DefenseTower : MonoBehaviour
{
    private const float FreezeDuration = 0.65f;
    private const float BlastRadius = 1.1f;
    private const float BurstDuration = 0.24f;
    private static readonly float[] FrameRates = { 20f, 14f, 22f };
    private static readonly int[] ReleaseFrames = { 3, 4, 7 };

    public HealthController Health { get; private set; }
    public Collider2D TargetCollider { get; private set; }
    public Vector3Int Cell { get; private set; }
    public TowerRole Role { get; private set; }
    public float Range { get; private set; }

    private SpriteRenderer character;
    private SpriteRenderer shot;
    private Sprite[] idleFrames;
    private Sprite[] attackFrames;
    private Sprite projectile;
    private int damage;
    private float interval;
    private float attackStarted = float.NegativeInfinity;
    private float burstEnds;
    private RouteEnemy target;
    private Vector3 destination;
    private bool windingUp;
    private bool flying;

    public void Initialize(Vector3Int cell, TowerRole role, int health, float range, int amount,
        float attackInterval, SpriteRenderer effect)
    {
        Cell = cell;
        Role = role;
        Range = range;
        damage = amount;
        interval = attackInterval;
        character = GetComponent<SpriteRenderer>();
        idleFrames = DefenseSprites.Idle(role);
        attackFrames = DefenseSprites.Attack(role);
        projectile = DefenseSprites.Projectile(role);
        shot = effect;
        shot.enabled = false;
        Health = gameObject.AddComponent<HealthController>();
        Health.ResetHealth(health);
        TargetCollider = gameObject.AddComponent<CircleCollider2D>();
        TargetCollider.isTrigger = true;
    }

    private void LateUpdate()
    {
        float frame = (Time.time - attackStarted) * FrameRates[(int)Role];
        if (frame < attackFrames.Length)
            character.sprite = attackFrames[(int)frame];
        else
        {
            int idleCount = Role == TowerRole.Elf ? 4 : idleFrames.Length;
            character.sprite = idleFrames[(int)(Time.time * 8f) % idleCount];
        }

        if (!flying && shot.enabled)
        {
            float remaining = Mathf.Clamp01((burstEnds - Time.time) / BurstDuration);
            shot.enabled = remaining > 0f;
            shot.transform.localScale = Vector3.one * Mathf.Lerp(6.5f, 2f, remaining);
            shot.color = new Color(1, 1, 1, remaining);
        }
    }

    public void TickCombat(RouteEnemy candidate, IReadOnlyList<RouteEnemy> enemies, int level)
    {
        int role = (int)Role;
        if (windingUp && Time.time - attackStarted >= ReleaseFrames[role] / FrameRates[role])
        {
            windingUp = false;
            flying = true;
            shot.sprite = projectile;
            shot.transform.position = transform.position + Vector3.up * 0.12f;
            shot.transform.localScale = Vector3.one;
            shot.color = Color.white;
            shot.enabled = true;
        }

        if (flying)
        {
            if (target != null && target.Health.IsAlive)
                destination = target.transform.position;
            Vector3 direction = destination - shot.transform.position;
            shot.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            shot.transform.position = Vector3.MoveTowards(shot.transform.position, destination, Time.deltaTime * 15f);
            if (shot.transform.position == destination)
                Impact(enemies, damage + level - 1);
        }

        if (candidate == null || windingUp || flying || Time.time - attackStarted < interval)
            return;

        target = candidate;
        destination = target.transform.position;
        attackStarted = Time.time;
        windingUp = true;
    }

    private void Impact(IReadOnlyList<RouteEnemy> enemies, int amount)
    {
        flying = false;
        if (Role == TowerRole.Snake)
        {
            foreach (RouteEnemy enemy in enemies)
            {
                if ((enemy.transform.position - destination).sqrMagnitude <= BlastRadius * BlastRadius)
                    enemy.Health.TakeDamage(amount);
            }
            shot.sprite = DefenseSprites.Burst;
            shot.transform.rotation = Quaternion.identity;
            burstEnds = Time.time + BurstDuration;
        }
        else
        {
            shot.enabled = false;
            if (target != null && target.Health.IsAlive)
            {
                target.Health.TakeDamage(amount);
                if (Role == TowerRole.Elf)
                    target.Freeze(FreezeDuration);
            }
        }
        target = null;
    }

    public void EndWave()
    {
        windingUp = false;
        if (flying)
            shot.enabled = false;
        flying = false;
        target = null;
    }
}
