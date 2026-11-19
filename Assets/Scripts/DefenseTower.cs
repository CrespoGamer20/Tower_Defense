using UnityEngine;

public sealed class DefenseTower : MonoBehaviour
{
    public HealthController Health { get; private set; }
    public Collider2D TargetCollider { get; private set; }
    public Vector3Int Cell { get; private set; }
    public int Role { get; private set; }
    public float Range { get; private set; }

    private DamageController attack;

    public void Initialize(Vector3Int cell, int role, int health, float range, int damage, float interval)
    {
        Cell = cell;
        Role = role;
        Range = range;
        Health = gameObject.AddComponent<HealthController>();
        Health.ResetHealth(health);
        TargetCollider = gameObject.AddComponent<CircleCollider2D>();
        TargetCollider.isTrigger = true;
        attack = gameObject.AddComponent<DamageController>();
        attack.Configure(damage, interval);
    }

    public void Attack(RouteEnemy enemy, int level)
    {
        if (enemy != null)
            attack.TryAttack(enemy.Health, level - 1);
    }
}
