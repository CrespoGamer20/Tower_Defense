using UnityEngine;

public class BatController : MonoBehaviour
{
    [SerializeField] private Transform pivot;
    [SerializeField] private float radius = 1.39f;
    [SerializeField] private LayerMask layers;
    [SerializeField] private Collider2D _target;
    [SerializeField] private float attackDistance = 0.5f;
    [SerializeField] private float _flySpeed = 1f;
    [SerializeField] private Animator animator;

    public Collider2D Target => _target;
    public float FlySpeed => _flySpeed;

    private DamageController damage;
    private bool followsRoute;

    private void Awake()
    {
        if (!TryGetComponent(out damage))
            damage = gameObject.AddComponent<DamageController>();
    }

    public bool TryEngage(Collider2D candidate)
    {
        _target = candidate;
        bool inRange = candidate != null &&
            Vector2.Distance(transform.position, candidate.transform.position) <= attackDistance;

        if (animator != null)
        {
            animator.SetBool("Target", candidate != null);
            animator.SetBool("CanAttack", inRange);
        }

        if (candidate == null)
            return false;

        if (inRange)
            damage.TryAttack(candidate.GetComponentInParent<HealthController>());
        else
            FlyTowards(candidate.transform.position, FlySpeed);

        return true;
    }

    public bool CanDetect(Vector2 position)
    {
        Vector2 origin = pivot != null ? pivot.position : transform.position;
        return (origin - position).sqrMagnitude <= radius * radius;
    }

    public void FlyTowards(Vector3 position, float speed)
    {
        float direction = position.x - transform.position.x;
        if (Mathf.Abs(direction) > 0.001f)
            transform.rotation = Quaternion.Euler(0f, direction < 0f ? 180f : 0f, 0f);

        transform.position = Vector3.MoveTowards(transform.position, position, speed * Time.deltaTime);
    }

    public void UseRouteMovement() => followsRoute = true;

    private void Update()
    {
        if (followsRoute)
            return;

        Vector2 origin = pivot != null ? pivot.position : transform.position;
        TryEngage(Physics2D.OverlapCircle(origin, radius, layers));
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.DrawWireSphere(pivot != null ? pivot.position : transform.position, radius);
    }
}
