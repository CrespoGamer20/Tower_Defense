using System;
using UnityEngine;

public class HealthController : MonoBehaviour
{
    [SerializeField, Min(1)] private int maximum = 10;

    public int Current { get; private set; }
    public int Maximum => maximum;
    public bool IsAlive => Current > 0;
    public event Action Died;

    private void Awake() => ResetHealth(maximum);

    public void ResetHealth(int amount)
    {
        maximum = Mathf.Max(1, amount);
        Current = maximum;
    }

    public void TakeDamage(int amount)
    {
        if (!IsAlive || amount <= 0)
            return;

        Current = Mathf.Max(0, Current - amount);
        if (Current == 0)
            Died?.Invoke();
    }
}
