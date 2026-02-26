// PlayerGunShooter.cs
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

[DisallowMultipleComponent]
public class PlayerGunShooter : MonoBehaviour
{
    [Header("Refs")]
    public PlayerScoreController stats;

    [Tooltip("Parent to hold gun muzzle transforms.")]
    public Transform gunsRoot;

    [Tooltip("Prefab for a single gun muzzle / gun holder. (This can be an empty transform.)")]
    public Transform gunMuzzlePrefab;

    [Header("Weapon Tier (Power => Weapon)")]
    public WeaponTierDatabaseSO weaponDB;

    [Tooltip("Safety cap shots/sec (performance). You can keep DB <= 5 and leave this at 5.")]
    [Min(0.1f)] public float maxShotsPerSecond = 5f;

    [Header("Pooling (PoolBoss)")]
    public MonoBehaviour poolBoss;

    [Tooltip("Fallback pool item name (used if WeaponTier profile poolItemName is empty).")]
    public string defaultBulletPoolItemName = "Bullet";

    [Tooltip("Fallback prefab if pooling not found / spawn failed.")]
    public GameObject bulletPrefab;

    [Tooltip("BẬT cái này để ép phải spawn từ PoolBoss. Nếu fail sẽ LOG đỏ và không Instantiate nữa.")]
    public bool requirePoolBossSpawn = true;

    [Header("Bullet")]
    [Min(0.1f)] public float bulletLifeTime = 2.0f;

    [Header("Formation")]
    [Tooltip("Bật để xếp súng theo đội hình nhiều hàng (6=3x2, 15=5x3).")]
    public bool useGridFormation = true;

    [Tooltip("Số cột tối đa mỗi hàng khi Count lớn (7..maxCount dùng cột này).")]
    public int formationMaxCols = 5;

    [Tooltip("Khoảng cách ngang giữa các khẩu (local X).")]
    public float formationColSpacing = 0.26f;

    [Tooltip("Khoảng cách dọc giữa các hàng (local Z).")]
    public float formationRowSpacing = 0.42f;

    [Tooltip("Đẩy cả cụm súng ra trước/sau (local Z). Âm = lùi về phía sau player.")]
    public float formationZOffset = -0.2f;

    [Tooltip("Đẩy cả cụm súng lên/xuống (local Y).")]
    public float formationYOffset = 0f;

    [Tooltip("Spread width across X when Count increases (used if UseGridFormation = false).")]
    [Min(0f)] public float gunsSpreadWidth = 0.8f;

    [Header("Pillar Pass Cooldown")]
    public float pillarPassNoShootTime = 0.5f;   // không bắn khi đi xuyên cột
    public float regroupDelayAfterPillar = 0.5f; // hết 0.5s mới dồn

    [Header("Debug")]
    public bool logPoolSpawn = false;

    readonly List<Transform> _muzzles = new();
    readonly Dictionary<Transform, Transform> _muzzleToFirePoint = new();

    float _shotTimer;

    // weapon runtime
    WeaponTierProfile _currentProfile;
    string _currentPoolItem = "Bullet";

    // pillar window
    float _noShootUntil;
    float _regroupAt;
    bool _pendingRegroup;
    bool _suspendReposition;

    void Awake()
    {
        if (!stats) stats = GetComponentInParent<PlayerScoreController>();
        if (!gunsRoot) gunsRoot = transform;
        ApplyWeaponFromPower();
    }

    void OnEnable()
    {
        if (stats) stats.OnStatsChanged += OnStatsChanged;
        OnStatsChanged();
    }

    void OnDisable()
    {
        if (stats) stats.OnStatsChanged -= OnStatsChanged;
    }

    void Update()
    {
        if (!GameManager.GameplayRunning) return;
        if (!stats) return;

        // regroup tick (even if cannot shoot)
        if (_pendingRegroup && Time.time >= _regroupAt)
        {
            _pendingRegroup = false;
            _suspendReposition = false;
            RepositionMuzzles();
        }

        if (_muzzles.Count == 0) return;
        if (Time.time < _noShootUntil) return;

        float sps = GetCurrentShotsPerSecond();
        if (sps <= 0f) return;

        float interval = 1f / sps;
        _shotTimer += Time.deltaTime;

        while (_shotTimer >= interval)
        {
            _shotTimer -= interval;
            FireOnce();
        }
    }

    void OnStatsChanged()
    {
        if (!stats) return;

        // 1) apply weapon profile by power
        ApplyWeaponFromPower();

        // 2) sync muzzle count to Count (maxCount comes from PlayerScoreController.maxCount)
        EnsureMuzzleCount(stats.Count);

        // 3) apply model + cache FirePoint for each muzzle (from model prefab)
        ApplyModelToAllMuzzles(_currentProfile != null ? _currentProfile.modelPrefab : null);

        // during pillar window, do not reposition
        if (_suspendReposition) return;

        RepositionMuzzles();
        _shotTimer = Mathf.Min(_shotTimer, 0.05f);
    }

    void ApplyWeaponFromPower()
    {
        _currentProfile = (weaponDB != null && stats != null) ? weaponDB.GetByPower(stats.Power) : null;

        // pool item name priority: profile -> default
        if (_currentProfile != null && !string.IsNullOrEmpty(_currentProfile.poolItemName))
            _currentPoolItem = _currentProfile.poolItemName;
        else
            _currentPoolItem = defaultBulletPoolItemName;
    }

    float GetCurrentShotsPerSecond()
    {
        if (_currentProfile == null) return 1f;
        return Mathf.Clamp(_currentProfile.shotsPerSecond, 0.05f, Mathf.Max(0.05f, maxShotsPerSecond));
    }

    int GetCurrentDamagePerShot()
    {
        if (_currentProfile == null) return Mathf.Max(1, stats != null ? stats.Power : 1);
        return Mathf.Max(0, _currentProfile.damage);
    }

    float GetCurrentBulletSpeed()
    {
        if (_currentProfile == null) return 18f;
        return Mathf.Max(0f, _currentProfile.bulletSpeed);
    }

    int GetStatsMaxCountFallback()
    {
        // Read PlayerScoreController.maxCount (public or serialized private)
        try
        {
            if (stats == null) return 15;
            var f = stats.GetType().GetField("maxCount", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (f != null && f.FieldType == typeof(int))
                return Mathf.Max(0, (int)f.GetValue(stats));
        }
        catch { }
        return 15;
    }

    void EnsureMuzzleCount(int desired)
    {
        int max = GetStatsMaxCountFallback();
        desired = Mathf.Clamp(desired, 0, Mathf.Max(0, max)); // allow 0 (Count=0 => no guns)

        for (int i = _muzzles.Count - 1; i >= desired; i--)
        {
            var m = _muzzles[i];
            if (m)
            {
                _muzzleToFirePoint.Remove(m);
                Destroy(m.gameObject);
            }
            _muzzles.RemoveAt(i);
        }

        while (_muzzles.Count < desired)
        {
            Transform m;
            if (gunMuzzlePrefab)
                m = Instantiate(gunMuzzlePrefab, gunsRoot);
            else
            {
                var go = new GameObject($"Muzzle_{_muzzles.Count}");
                m = go.transform;
                m.SetParent(gunsRoot);
            }

            m.localPosition = Vector3.zero;
            m.localRotation = Quaternion.identity;
            _muzzles.Add(m);
            _muzzleToFirePoint[m] = null;
        }
    }

    void ApplyModelToAllMuzzles(GameObject modelPrefab)
    {
        // If modelPrefab is null, we CLEAR current models so it truly "changes" with power.
        // FirePoint will fallback to muzzle's own FirePoint (if you set one there).
        for (int i = 0; i < _muzzles.Count; i++)
        {
            var muzzle = _muzzles[i];
            if (!muzzle) continue;

            Transform holder = muzzle.Find("Model");
            if (!holder)
            {
                var go = new GameObject("Model");
                holder = go.transform;
                holder.SetParent(muzzle, false);
                holder.localPosition = Vector3.zero;
                holder.localRotation = Quaternion.identity;
            }

            // clear old model
            for (int c = holder.childCount - 1; c >= 0; c--)
                Destroy(holder.GetChild(c).gameObject);

            Transform cachedFp = null;

            if (modelPrefab != null)
            {
                var modelGO = Instantiate(modelPrefab, holder);
                modelGO.transform.localPosition = Vector3.zero;
                modelGO.transform.localRotation = Quaternion.identity;

                // Prefer FirePoint inside the model instance (you create it in prefab)
                cachedFp = FindChildByName(modelGO.transform, "FirePoint");
            }

            _muzzleToFirePoint[muzzle] = cachedFp; // can be null (fallback)
        }
    }

    Transform ResolveFirePoint(Transform muzzle)
    {
        if (!muzzle) return null;

        if (_muzzleToFirePoint.TryGetValue(muzzle, out var fp) && fp)
            return fp;

        // fallback: muzzle itself can have a FirePoint (optional)
        var childFp = muzzle.Find("FirePoint");
        if (childFp) return childFp;

        return muzzle;
    }

    static Transform FindChildByName(Transform root, string childName)
    {
        if (!root) return null;
        // includes inactive
        var all = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].name == childName)
                return all[i];
        }
        return null;
    }

    void RepositionMuzzles()
    {
        int n = _muzzles.Count;
        if (n <= 0) return;

        if (useGridFormation)
        {
            if (n == 1)
            {
                if (_muzzles[0]) _muzzles[0].localPosition = new Vector3(0f, formationYOffset, formationZOffset);
                return;
            }

            int cols;
            if (n <= 3) cols = 3;
            else if (n <= 6) cols = 3;
            else cols = Mathf.Clamp(formationMaxCols, 1, 15);

            cols = Mathf.Max(1, cols);
            int rows = Mathf.CeilToInt(n / (float)cols);

            float xStep = Mathf.Max(0.01f, formationColSpacing);
            float zStep = Mathf.Max(0.01f, formationRowSpacing);

            int index = 0;
            for (int r = 0; r < rows; r++)
            {
                int remaining = n - index;
                int countThisRow = Mathf.Min(cols, remaining);

                float rowWidth = (countThisRow - 1) * xStep;
                float xStart = -rowWidth * 0.5f;

                float z = formationZOffset - r * zStep;

                for (int c = 0; c < countThisRow; c++)
                {
                    var m = _muzzles[index];
                    if (m)
                    {
                        float x = xStart + c * xStep;
                        m.localPosition = new Vector3(x, formationYOffset, z);
                        m.localRotation = Quaternion.identity;
                    }
                    index++;
                }
            }
            return;
        }

        // linear spread fallback
        if (n == 1)
        {
            if (_muzzles[0]) _muzzles[0].localPosition = Vector3.zero;
            return;
        }

        float half = gunsSpreadWidth * 0.5f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / (n - 1);
            float x = Mathf.Lerp(-half, half, t);
            if (_muzzles[i]) _muzzles[i].localPosition = new Vector3(x, 0f, 0f);
        }
    }

    void FireOnce()
    {
        int damage = GetCurrentDamagePerShot();
        float speed = GetCurrentBulletSpeed();

        if (!poolBoss) poolBoss = FindAnyPoolBoss();

        for (int i = 0; i < _muzzles.Count; i++)
        {
            var muzzle = _muzzles[i];
            if (!muzzle) continue;

            Transform fp = ResolveFirePoint(muzzle);

            GameObject bulletGO = null;

            if (poolBoss)
                bulletGO = SpawnFromPoolBoss(poolBoss, _currentPoolItem, fp);

            if (!bulletGO)
            {
                if (requirePoolBossSpawn)
                {
                    if (logPoolSpawn)
                        Debug.LogError($"[GunShooter] PoolBoss spawn FAILED for '{_currentPoolItem}'. No Instantiate because requirePoolBossSpawn=true.", this);
                    continue;
                }

                if (bulletPrefab)
                    bulletGO = Instantiate(bulletPrefab, fp.position, fp.rotation);
            }

            if (!bulletGO) continue;

            var bullet = bulletGO.GetComponent<BulletProjectile>();
            if (bullet)
            {
                bullet.SetPoolBoss(poolBoss);
                bullet.Launch(damage, speed, bulletLifeTime);
            }
            else
            {
                // fallback if bullet doesn't have BulletProjectile
                var rb = bulletGO.GetComponent<Rigidbody>();
                if (rb) rb.linearVelocity = fp.forward * speed;
            }
        }
    }

    MonoBehaviour FindAnyPoolBoss()
    {
        foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (!mb) continue;
            var t = mb.GetType();
            if (t.Name.IndexOf("PoolBoss", StringComparison.OrdinalIgnoreCase) >= 0)
                return mb;
        }
        return null;
    }

    // ---- PoolBoss spawn (robust reflection) ----
    GameObject SpawnFromPoolBoss(MonoBehaviour boss, string itemName, Transform firePoint)
    {
        var t = boss.GetType();

        try
        {
            var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
            var methods = t.GetMethods(flags);

            string[] names = { "SpawnInPool", "SpawnFromPool", "Spawn" };

            foreach (var m in methods)
            {
                bool nameMatch = false;
                for (int i = 0; i < names.Length; i++)
                {
                    if (string.Equals(m.Name, names[i], StringComparison.Ordinal))
                    {
                        nameMatch = true;
                        break;
                    }
                }
                if (!nameMatch) continue;

                var ps = m.GetParameters();
                if (ps.Length == 0) continue;

                if (!TryBuildArgsLoose(ps, itemName, firePoint, boss.transform, out var args))
                    continue;

                object target = m.IsStatic ? null : boss;

                if (logPoolSpawn)
                    Debug.Log($"[GunShooter] Try {t.Name}.{m.Name}{FormatSig(ps)} static={m.IsStatic}", this);

                object ret = m.Invoke(target, args);
                var go = ExtractGO(ret);

                if (go != null)
                {
                    go.transform.SetPositionAndRotation(firePoint.position, firePoint.rotation);
                    return go;
                }
            }
        }
        catch (Exception e)
        {
            if (logPoolSpawn)
                Debug.LogError($"[GunShooter] Exception while spawning from PoolBoss type '{t.FullName}': {e}", this);
        }

        return null;
    }

    static bool TryBuildArgsLoose(ParameterInfo[] ps, string itemName, Transform fp, Transform fallbackParent, out object[] args)
    {
        args = new object[ps.Length];
        bool assignedItemName = false;

        for (int i = 0; i < ps.Length; i++)
        {
            var pType = ps[i].ParameterType;

            if (pType == typeof(string))
            {
                if (!assignedItemName)
                {
                    args[i] = itemName;
                    assignedItemName = true;
                }
                else args[i] = string.Empty;
            }
            else if (pType == typeof(Vector3))
            {
                args[i] = fp.position;
            }
            else if (pType == typeof(Quaternion))
            {
                args[i] = fp.rotation;
            }
            else if (pType == typeof(Transform))
            {
                string n = ps[i].Name ?? "";
                if (n.IndexOf("spawn", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("fire", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("muzzle", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("point", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    args[i] = fp;
                }
                else args[i] = fallbackParent;
            }
            else if (pType == typeof(bool)) args[i] = true;
            else if (pType == typeof(int)) args[i] = 0;
            else if (pType == typeof(float)) args[i] = 0f;
            else if (pType == typeof(double)) args[i] = 0d;
            else
            {
                args = null;
                return false;
            }
        }

        if (!assignedItemName)
        {
            args = null;
            return false;
        }

        return true;
    }

    static string FormatSig(ParameterInfo[] ps)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.Append("(");
        for (int i = 0; i < ps.Length; i++)
        {
            if (i > 0) sb.Append(", ");
            sb.Append(ps[i].ParameterType.Name);
        }
        sb.Append(")");
        return sb.ToString();
    }

    static GameObject ExtractGO(object ret)
    {
        if (ret == null) return null;
        if (ret is GameObject go) return go;
        if (ret is Transform tr) return tr.gameObject;
        if (ret is Component c) return c.gameObject;
        return null;
    }

    // ================================
    // GUN LOSS (collision with DamageableNumber)
    // ================================
    public bool TryConsumeGunFromHit(Transform hitTransform)
    {
        if (!hitTransform) return false;
        if (_muzzles.Count <= 0) return false;

        Transform muzzle = FindMuzzleRoot(hitTransform);
        if (!muzzle) return false;

        _muzzles.Remove(muzzle);
        _muzzleToFirePoint.Remove(muzzle);
        Destroy(muzzle.gameObject);

        // disable shooting while passing pillar
        _noShootUntil = Mathf.Max(_noShootUntil, Time.time + pillarPassNoShootTime);

        // delay regroup
        _suspendReposition = true;
        _pendingRegroup = true;
        _regroupAt = Mathf.Max(_regroupAt, Time.time + regroupDelayAfterPillar);

        if (stats)
            stats.ApplyOp(GateScoreOp.Subtract, 1, GateStatTarget.Count);

        return true;
    }

    Transform FindMuzzleRoot(Transform t)
    {
        while (t)
        {
            for (int i = 0; i < _muzzles.Count; i++)
            {
                if (_muzzles[i] == t) return t;
            }

            if (gunsRoot && t == gunsRoot) break;
            t = t.parent;
        }
        return null;
    }
}
