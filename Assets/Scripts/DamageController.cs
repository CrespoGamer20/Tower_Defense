using UnityEngine;

public class DamageController : MonoBehaviour
{
    [SerializeField, Min(1)] private int damage = 2;
    [SerializeField, Min(0.05f)] private float interval = 1f;

    private float nextAttack;

    public bool TryAttack(HealthController target, int bonus = 0)
    {
        if (target == null || !target.IsAlive || Time.time < nextAttack)
            return false;

        nextAttack = Time.time + Mathf.Max(0.05f, interval);
        target.TakeDamage(damage + bonus);
        return true;
    }

    public void Configure(int amount, float seconds)
    {
        damage = amount;
        interval = seconds;
    }
}
