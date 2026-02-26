using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public class DamageableNumber : MonoBehaviour, IDamageable
{
    [Header("HP")]
    [Min(1)] public int startHP = 60;
    public bool destroyOnZero = true;

    [Header("UI (optional)")]
    public TMP_Text label3D;

    [Header("Gun Collision")]
    [Tooltip("N?u b?t: ch? c?n 1 gun ch?m c?t s? b? consume (m?t 1 kh?u).")]
    public bool consumeGunsOnContact = true;

    int _hp;

    void Awake()
    {
        _hp = Mathf.Max(1, startHP);
        Refresh();
    }

    // ===== HP from bullets =====
    public void TakeDamage(int amount)
    {
        if (_hp <= 0) return;

        _hp -= Mathf.Max(0, amount);
        if (_hp <= 0)
        {
            _hp = 0;
            Refresh();
            if (destroyOnZero) Destroy(gameObject);
            else gameObject.SetActive(false);
        }
        else Refresh();
    }

    void Refresh()
    {
        if (label3D) label3D.text = _hp.ToString();
    }

    // ===== Contact consumes guns =====
    void OnTriggerEnter(Collider other)
    {
        if (!consumeGunsOnContact) return;
        TryConsumeGun(other);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (!consumeGunsOnContact) return;
        if (collision != null) TryConsumeGun(collision.collider);
    }

    void TryConsumeGun(Collider col)
    {
        if (!col) return;

        // Find PlayerGunShooter in parent chain of what hit the pillar
        var shooter = col.GetComponentInParent<PlayerGunShooter>();
        if (!shooter) return;

        // Consume exactly the gun that touched
        shooter.TryConsumeGunFromHit(col.transform);
    }
}