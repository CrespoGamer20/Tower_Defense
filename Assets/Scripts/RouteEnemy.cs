using System;
using UnityEngine;

public sealed class RouteEnemy : MonoBehaviour
{
    public HealthController Health { get; private set; }
    public float Progress { get; private set; }

    private Vector3[] route;
    private int nextPoint;
    private Vector3 routePosition;
    private float speed;
    private BatController bat;
    private Sprite[] frames;
    private SpriteRenderer artwork;
    private float animationTime;

    public void Initialize(Vector3[] points, int health, float movementSpeed, BatController attacker, Sprite[] slimeFrames)
    {
        route = points;
        routePosition = points[0];
        transform.position = routePosition;
        nextPoint = 1;
        speed = movementSpeed;
        bat = attacker;
        if (bat == null)
        {
            frames = slimeFrames;
            artwork = GetComponent<SpriteRenderer>();
            artwork.sprite = frames[0];
        }
        Health = gameObject.AddComponent<HealthController>();
        Health.ResetHealth(health);
    }

    public bool Advance(Collider2D target)
    {
        if (bat != null)
        {
            if (bat.TryEngage(target))
                return false;

            // Return to the same point on the route after attacking a tower.
            if (transform.position != routePosition)
            {
                bat.FlyTowards(routePosition, speed);
                return false;
            }
        }

        Vector3 destination = route[nextPoint];
        Vector3 previous = routePosition;
        if (bat != null)
            bat.FlyTowards(destination, speed);
        else
            transform.position = Vector3.MoveTowards(previous, destination, speed * Time.deltaTime);

        if (artwork != null)
        {
            animationTime += Time.deltaTime;
            artwork.sprite = frames[(int)(animationTime * 8) % frames.Length];
        }

        routePosition = transform.position;
        Progress += Vector3.Distance(previous, routePosition);
        if (routePosition == destination)
            nextPoint++;

        return nextPoint == route.Length;
    }
}
