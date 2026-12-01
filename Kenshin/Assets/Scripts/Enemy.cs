using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class Enemy : MonoBehaviour
{
    private enum AttackType { Sword, Gun }

    [SerializeField] private AttackType attackType;
    [SerializeField] private PlayerMovement player;
    [SerializeField, Min(0f)] private float moveSpeed = 3f;
    [SerializeField, Min(0.1f)] private float attackRange = 2f;
    [SerializeField, Min(0.01f)] private float attackInterval = 1f;
    [Min(0f)] public float damage = 2f;
    [Min(0f)] public float Health = 10f;
    [Min(0f)] public float MaxHealth = 10f;
    [SerializeField] private EnemyProjectile projectilePrefab;
    [SerializeField] private Transform muzzle;
    [SerializeField] private Animator animator;

    private static readonly int AttackTrigger = Animator.StringToHash("Attack");
    private CharacterController controller;
    private CharacterController playerController;
    private float nextAttackTime;
    private float lockedHeight;

    private void Awake()
    {
        ChangeHealth(0f);
        controller = GetComponent<CharacterController>();
        controller.stepOffset = 0f;
        if (player == null)
            player = FindFirstObjectByType<PlayerMovement>(FindObjectsInactive.Include);

        if (player != null)
            playerController = player.GetComponent<CharacterController>();
    }

    private void Start()
    {
        // Place the capsule on the floor once before locking its height.
        Bounds bounds = controller.bounds;
        float groundDistance = float.PositiveInfinity;
        foreach (RaycastHit hit in Physics.RaycastAll(bounds.center, Vector3.down,
                     Mathf.Infinity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.distance < groundDistance && hit.normal.y > 0.5f &&
                hit.collider.GetComponentInParent<PlayerMovement>() == null &&
                hit.collider.GetComponentInParent<Enemy>() == null)
                groundDistance = hit.distance;
        }

        Vector3 position = transform.position;
        if (!float.IsPositiveInfinity(groundDistance))
            position.y += bounds.extents.y - groundDistance;

        transform.position = position;
        lockedHeight = position.y;
    }

    public void ChangeHealth(float amount)
    {
        Health = Mathf.Clamp(Health + amount, 0f, MaxHealth);
        if (Health <= 0f)
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }

    private void Update()
    {
        if (Time.timeScale == 0f)
            return;

        Vector3 movement = Vector3.zero;
        if (player != null && player.isActiveAndEnabled)
        {
            Vector3 target = playerController.bounds.center;
            Vector3 offset = target - controller.bounds.center;
            Vector3 flatOffset = new Vector3(offset.x, 0f, offset.z);
            if (flatOffset.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(flatOffset);

            Vector3 origin = attackType == AttackType.Gun
                ? (muzzle != null ? muzzle.position : controller.bounds.center + transform.forward * (controller.radius + 0.05f))
                : controller.bounds.center;

            if (offset.sqrMagnitude <= attackRange * attackRange && HasClearShot(origin, target))
            {
                if (Time.time >= nextAttackTime)
                    Attack(origin, target);
            }
            else
            {
                movement = flatOffset.normalized * moveSpeed;
            }
        }

        if (movement != Vector3.zero)
            controller.Move(movement * Time.deltaTime);

        // Collision resolution can lift a CharacterController even with horizontal input.
        Vector3 position = transform.position;
        if (position.y != lockedHeight)
        {
            position.y = lockedHeight;
            transform.position = position;
        }
    }

    private bool HasClearShot(Vector3 origin, Vector3 target)
    {
        Vector3 direction = target - origin;
        foreach (RaycastHit hit in Physics.RaycastAll(origin, direction.normalized,
                     direction.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (!hit.transform.IsChildOf(transform) && !hit.transform.IsChildOf(player.transform))
                return false;
        }

        return true;
    }

    private void Attack(Vector3 origin, Vector3 target)
    {
        if (attackType == AttackType.Gun)
        {
            if (projectilePrefab == null)
                return;

            Vector3 direction = target - origin;
            if (direction.sqrMagnitude < 0.001f)
                return;

            EnemyProjectile projectile = Instantiate(projectilePrefab, origin, Quaternion.LookRotation(direction));
            projectile.Initialize(player, transform, damage);
        }
        else
        {
            player.ChangeHealth(-damage);
        }

        nextAttackTime = Time.time + attackInterval;
        if (animator != null)
            animator.SetTrigger(AttackTrigger);
    }
}
