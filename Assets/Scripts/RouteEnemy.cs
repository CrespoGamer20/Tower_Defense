using System;
using UnityEngine;

public sealed class RouteEnemy : MonoBehaviour
{
    public HealthController Health { get; private set; }
    public float Progress { get; private set; }

    private Vector3[] route;
    private int nextPoint;
    private float speed;
    private BatController bat;

    public void Initialize(Vector3[] points, int health, float movementSpeed, BatController attacker)
    {
        route = points;
        transform.position = points[0];
        nextPoint = 1;
        speed = movementSpeed;
        bat = attacker;
        Health = gameObject.AddComponent<HealthController>();
        Health.ResetHealth(health);
    }

    public bool Advance(Collider2D target)
    {
        Vector3 destination = route[nextPoint];
        Vector3 previous = transform.position;
        if (bat != null)
        {
            bat.TryEngage(target);
            bat.FlyTowards(destination, speed);
        }
        else
            transform.position = Vector3.MoveTowards(previous, destination, speed * Time.deltaTime);

        Progress += Vector3.Distance(previous, transform.position);
        if (transform.position == destination)
            nextPoint++;

        return nextPoint == route.Length;
    }
}
