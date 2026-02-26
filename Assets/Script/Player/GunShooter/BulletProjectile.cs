using System.Reflection;
using UnityEngine;

public class BulletProjectile : MonoBehaviour
{
    int damage;
    float speed;
    float dieAt;

    MonoBehaviour _poolBoss;
    MethodInfo _despawnTf;
    MethodInfo _despawnGo;
    MethodInfo _despawnInPoolTf;
    MethodInfo _despawnInPoolGo;

    public void SetPoolBoss(MonoBehaviour boss)
    {
        _poolBoss = boss;

        _despawnTf = _despawnGo = _despawnInPoolTf = _despawnInPoolGo = null;

        if (_poolBoss == null) return;

        var t = _poolBoss.GetType();
        _despawnTf = t.GetMethod("Despawn",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            null, new[] { typeof(Transform) }, null);

        _despawnGo = t.GetMethod("Despawn",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            null, new[] { typeof(GameObject) }, null);

        _despawnInPoolTf = t.GetMethod("DespawnInPool",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            null, new[] { typeof(Transform) }, null);

        _despawnInPoolGo = t.GetMethod("DespawnInPool",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            null, new[] { typeof(GameObject) }, null);
    }

    public void Launch(int dmg, float spd, float lifeTime)
    {
        damage = Mathf.Max(0, dmg);
        speed = Mathf.Max(0f, spd);
        dieAt = Time.time + Mathf.Max(0.05f, lifeTime);

        if (TryGetComponent<Rigidbody>(out var rb) && rb)
        {
            rb.linearVelocity = transform.forward * speed;
            rb.angularVelocity = Vector3.zero;
        }
    }

    void Update()
    {
        if (!TryGetComponent<Rigidbody>(out var rb) || rb == null || rb.isKinematic)
        {
            transform.position += transform.forward * speed * Time.deltaTime;
        }

        if (Time.time >= dieAt)
            DespawnSelf();
    }

    void OnTriggerEnter(Collider other)
    {
        var dmgTarget = other.GetComponentInParent<IDamageable>();
        if (dmgTarget != null)
        {
            dmgTarget.TakeDamage(damage);
            DespawnSelf();
        }
    }

    void DespawnSelf()
    {
        if (_poolBoss != null)
        {
            try
            {
                if (_despawnInPoolTf != null) { _despawnInPoolTf.Invoke(_poolBoss, new object[] { transform }); return; }
                if (_despawnInPoolGo != null) { _despawnInPoolGo.Invoke(_poolBoss, new object[] { gameObject }); return; }
                if (_despawnTf != null) { _despawnTf.Invoke(_poolBoss, new object[] { transform }); return; }
                if (_despawnGo != null) { _despawnGo.Invoke(_poolBoss, new object[] { gameObject }); return; }
            }
            catch { /* fallback below */ }
        }

        // Fallback: disable (PoolBoss may catch if Can Disabled Obj. Despawn is ON)
        gameObject.SetActive(false);
    }
}

public interface IDamageable
{
    void TakeDamage(int amount);
}