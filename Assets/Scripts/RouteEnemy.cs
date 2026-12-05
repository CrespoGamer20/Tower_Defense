using UnityEngine;

public sealed class RouteEnemy : MonoBehaviour
{
    public HealthController Health { get; private set; }
    public float Progress { get; private set; }

    private Vector3[] route;
    private int nextPoint;
    private float speed;
    private BatController bat;
    private Sprite[] frames;
    private SpriteRenderer[] renderers;
    private Color[] originalColors;
    private float frame;
    private float frozenUntil;

    public void Initialize(Vector3[] points, int health, float movementSpeed, BatController attacker, Sprite[] animation)
    {
        route = points;
        transform.position = points[0];
        nextPoint = 1;
        speed = movementSpeed;
        bat = attacker;
        frames = animation;
        renderers = GetComponentsInChildren<SpriteRenderer>();
        originalColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
            originalColors[i] = renderers[i].color;
        if (bat == null)
            renderers[0].sprite = frames[0];
        Health = gameObject.AddComponent<HealthController>();
        Health.ResetHealth(health);
    }

    public void Freeze(float seconds) => frozenUntil = Mathf.Max(frozenUntil, Time.time + seconds);

    public bool Advance(Collider2D target)
    {
        bool frozen = Time.time < frozenUntil;
        for (int i = 0; i < renderers.Length; i++)
            renderers[i].color = frozen ? originalColors[i] * new Color(0.52f, 0.8f, 1f) : originalColors[i];
        if (frozen)
            return false;

        Vector3 destination = route[nextPoint];
        Vector3 previous = transform.position;
        if (bat != null)
        {
            bat.TryEngage(target);
            bat.FlyTowards(destination, speed);
        }
        else
        {
            transform.position = Vector3.MoveTowards(previous, destination, speed * Time.deltaTime);
            if (Mathf.Abs(destination.x - previous.x) > 0.001f)
                renderers[0].flipX = destination.x < previous.x;
            frame += Time.deltaTime * 10f;
            renderers[0].sprite = frames[(int)frame % frames.Length];
        }

        Progress += Vector3.Distance(previous, transform.position);
        if (transform.position == destination)
            nextPoint++;

        return nextPoint == route.Length;
    }
}
