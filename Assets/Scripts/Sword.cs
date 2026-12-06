using System.Collections.Generic;
using UnityEngine;

public class Sword : MonoBehaviour
{
    [Min(0f)] public float damage = 5f;
    [SerializeField, Min(0f)] private float swingCooldown = 0.45f;
    [SerializeField] private Vector3 hitCenter = new Vector3(0f, 0f, 0.65f);
    [SerializeField] private Vector3 hitSize = new Vector3(1.4f, 1f, 1.5f);

    private float nextSwingTime;

    public bool TrySwing()
    {
        if (!isActiveAndEnabled || Time.time < nextSwingTime)
            return false;

        nextSwingTime = Time.time + swingCooldown;
        Vector3 halfExtents = Vector3.Scale(hitSize * 0.5f, transform.lossyScale);
        Collider[] hits = Physics.OverlapBox(transform.TransformPoint(hitCenter), halfExtents,
            transform.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        var damagedEnemies = new HashSet<Enemy>();
        var damagedBosses = new HashSet<BossController>();
        foreach (Collider hit in hits)
        {
            Enemy enemy = hit.GetComponentInParent<Enemy>();
            if (enemy != null && enemy.isActiveAndEnabled && damagedEnemies.Add(enemy))
            {
                enemy.ChangeHealth(-Mathf.Max(0f, damage));
                continue;
            }

            BossController boss = hit.GetComponentInParent<BossController>();
            if (boss != null && boss.isActiveAndEnabled && damagedBosses.Add(boss))
                boss.ChangeHealth(-Mathf.Max(0f, damage));
        }

        return true;
    }

    private void OnDrawGizmosSelected()
    {
        Matrix4x4 previousMatrix = Gizmos.matrix;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(hitCenter, hitSize);
        Gizmos.matrix = previousMatrix;
    }
}
