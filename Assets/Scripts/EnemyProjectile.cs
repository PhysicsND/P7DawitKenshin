using UnityEngine;

public class EnemyProjectile : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float speed = 20f;
    [SerializeField, Min(0.1f)] private float lifetime = 3f;

    private PlayerMovement player;
    private Transform owner;
    [Min(0f)] public float damage;

    public void Initialize(PlayerMovement target, Transform shooter, float attackDamage)
    {
        player = target;
        owner = shooter;
        damage = attackDamage;
        Destroy(gameObject, lifetime);
    }

    private void Update()
    {
        if (player == null || !player.isActiveAndEnabled)
        {
            Destroy(gameObject);
            return;
        }

        float distance = speed * Time.deltaTime;
        Vector3 origin = transform.position;
        Vector3 direction = transform.forward;
        RaycastHit closestHit = default;
        float closestDistance = float.PositiveInfinity;

        foreach (RaycastHit hit in Physics.RaycastAll(origin, direction, distance,
                     Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if ((owner != null && hit.transform.IsChildOf(owner)) || hit.distance >= closestDistance)
                continue;

            closestHit = hit;
            closestDistance = hit.distance;
        }

        if (closestHit.collider != null)
        {
            transform.position = closestHit.point;
            if (closestHit.transform.IsChildOf(player.transform))
                player.ChangeHealth(-damage);

            Destroy(gameObject);
            return;
        }

        transform.position = origin + direction * distance;
    }
}
