using UnityEngine;

public sealed class DefenseTower : MonoBehaviour
{
    public HealthController Health { get; private set; }
    public Collider2D TargetCollider { get; private set; }
    public Vector3Int Cell { get; private set; }
    public int Role { get; private set; }
    public float Range { get; private set; }

    private DamageController attack;
    private SpriteRenderer shot;
    private float shotEnds;

    private void LateUpdate()
    {
        shot.enabled = Time.time < shotEnds;
    }

    public void Initialize(Vector3Int cell, int role, int health, float range, int damage, float interval, SpriteRenderer effect)
    {
        shot = effect;
        shot.enabled = false;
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
        if (enemy == null || !attack.TryAttack(enemy.Health, level - 1))
            return;

        Vector3 origin = transform.position + Vector3.up * 0.06f;
        Vector3 target = enemy.transform.position;
        Vector3 direction = target - origin;
        shot.transform.SetPositionAndRotation((origin + target) * 0.5f,
            Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg));
        shot.transform.localScale = new Vector3(direction.magnitude, 0.045f, 1);
        shotEnds = Time.time + 0.11f;
    }
}
