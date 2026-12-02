using System.Collections;
using UnityEngine;

public class BossController : MonoBehaviour
{
    [SerializeField, Min(1f)] private float maxHealth = 100f;
    [SerializeField, Min(0.5f)] private float attackCooldown = 7f;
    [SerializeField, Min(1f)] private float attackRange = 60f;
    [SerializeField, Min(1f)] private float rainDuration = 5f;
    [SerializeField, Min(1f)] private float rainRadius = 5f;
    [SerializeField, Min(1f)] private float cloudHeight = 7f;
    [SerializeField, Min(0f)] private float rainDamagePerSecond = 2f;

    private PlayerMovement targetPlayer;
    private GameObject lightningVfxPrefab;
    private bool useLightningNext = true;
    private float health;
    private bool isDead;

    private void Awake()
    {
        health = maxHealth;
        EnsureDamageCollider();
    }

    private void EnsureDamageCollider()
    {
        if (GetComponentInChildren<Collider>(true) != null)
            return;

        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
            return;

        Bounds bounds = renderers[0].bounds;
        for (int index = 1; index < renderers.Length; index++)
            bounds.Encapsulate(renderers[index].bounds);

        Vector3 scale = transform.lossyScale;
        Vector3 localSize = new Vector3(
            bounds.size.x / Mathf.Max(Mathf.Abs(scale.x), 0.001f),
            bounds.size.y / Mathf.Max(Mathf.Abs(scale.y), 0.001f),
            bounds.size.z / Mathf.Max(Mathf.Abs(scale.z), 0.001f));
        float radius = Mathf.Max(localSize.x, localSize.z) * 0.5f;

        CapsuleCollider damageCollider = gameObject.AddComponent<CapsuleCollider>();
        damageCollider.center = transform.InverseTransformPoint(bounds.center);
        damageCollider.radius = radius;
        damageCollider.height = Mathf.Max(localSize.y, radius * 2f);
    }

    public void ChangeHealth(float amount)
    {
        if (isDead)
            return;

        health = Mathf.Clamp(health + amount, 0f, maxHealth);
        if (health > 0f)
            return;

        isDead = true;
        StopAllCoroutines();
        Debug.Log("Boss defeated.");
        Destroy(gameObject);
    }

    public void Initialize(PlayerMovement player, GameObject lightningVfx)
    {
        targetPlayer = player;
        lightningVfxPrefab = lightningVfx;
    }

    private void Start()
    {
        if (targetPlayer == null)
            targetPlayer = FindFirstObjectByType<PlayerMovement>(FindObjectsInactive.Include);

        StartCoroutine(AttackLoop());
    }

    private IEnumerator AttackLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(attackCooldown);
            if (!IsPlayerInAttackRange())
                continue;

            if (useLightningNext)
                LightningAttack();
            else
                yield return RainAttack();

            useLightningNext = !useLightningNext;
        }
    }

    private bool IsPlayerInAttackRange()
    {
        if (targetPlayer == null || !targetPlayer.isActiveAndEnabled)
            return false;

        return (targetPlayer.transform.position - transform.position).sqrMagnitude <= attackRange * attackRange;
    }

    private void LightningAttack()
    {
        Vector3 strikePosition = targetPlayer.transform.position + Vector3.up;
        if (lightningVfxPrefab != null)
        {
            GameObject effect = Instantiate(lightningVfxPrefab, strikePosition, Quaternion.identity);
            foreach (ParticleSystem particles in effect.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule main = particles.main;
                main.startColor = Color.white;
            }

            foreach (ParticleSystemRenderer renderer in effect.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                foreach (Material material in renderer.materials)
                {
                    if (material.HasProperty("_BaseColor"))
                        material.SetColor("_BaseColor", Color.white);
                    if (material.HasProperty("_Color"))
                        material.SetColor("_Color", Color.white);
                }
            }

            Destroy(effect, 3f);
        }
        else
        {
            Debug.LogWarning("BossController: assign VFX_Zap_02_Blue to the GameManager lightning VFX field.");
        }

        float damage = targetPlayer.Health * 0.5f;
        targetPlayer.ChangeHealth(-damage);
        Debug.Log("Boss lightning hit the player for " + damage + " damage.");
    }

    private IEnumerator RainAttack()
    {
        Vector3 areaCenter = targetPlayer.transform.position;
        GameObject cloud = CreateCloud(areaCenter + Vector3.up * cloudHeight);
        GameObject rain = CreateRain(areaCenter + Vector3.up * cloudHeight);
        Debug.Log("Boss rain attack started; droplets deal " + rainDamagePerSecond + " damage per second.");

        float elapsed = 0f;
        while (elapsed < rainDuration && IsPlayerInAttackRange())
        {
            yield return new WaitForSeconds(1f);
            if (IsPlayerInAttackRange())
                targetPlayer.ChangeHealth(-rainDamagePerSecond);
            elapsed += 1f;
        }

        Destroy(cloud);
        Destroy(rain);
        Debug.Log("Boss rain attack ended.");
    }

    private GameObject CreateCloud(Vector3 position)
    {
        GameObject cloud = new GameObject("Boss Rain Cloud");
        cloud.transform.position = position;

        ParticleSystem particles = cloud.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = particles.main;
        main.loop = true;
        main.startLifetime = 3f;
        main.startSpeed = 0.15f;
        main.startSize = new ParticleSystem.MinMaxCurve(1.5f, 2.5f);
        main.startColor = new Color(0.72f, 0.78f, 0.84f, 0.9f);

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 10f;
        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.scale = new Vector3(rainRadius * 0.8f, 1.2f, rainRadius * 0.8f);

        particles.Play();
        return cloud;
    }

    private GameObject CreateRain(Vector3 position)
    {
        GameObject rain = new GameObject("Boss Rain Droplets");
        rain.transform.position = position;

        ParticleSystem particles = rain.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = particles.main;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = 1.2f;
        main.startSpeed = 0f;
        main.startSize = 0.08f;
        main.startColor = new Color(0.65f, 0.85f, 1f, 0.9f);

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 100f;
        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(rainRadius * 2f, 0.2f, rainRadius * 2f);
        ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.y = new ParticleSystem.MinMaxCurve(-12f);

        ParticleSystemRenderer renderer = rain.GetComponent<ParticleSystemRenderer>();
        if (renderer != null)
            renderer.renderMode = ParticleSystemRenderMode.Stretch;

        particles.Play();
        return rain;
    }
}