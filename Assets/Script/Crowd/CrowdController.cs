using System.Collections.Generic;
using UnityEngine;

public class CrowdController : MonoBehaviour
{
    public static CrowdController I { get; private set; }

    [Header("Unit Prefab (Capsule only)")]
    public GameObject unitPrefab;
    public string unitTag = "Player";
    public Transform unitsParent;

    [Header("Follow Target (CrowdRig)")]
    public Transform followTarget;
    public bool respectGameplayRunning = true;

    [Header("Count")]
    public int startCount = 10;

    [Header("Formation (blob)")]
    public float spacing = 0.55f;
    public float jitter = 0.08f;
    public float maxZSpread = 1.2f;

    [Header("Movement")]
    public float followSpeed = 10f;
    public bool lockY = true;
    public float fixedY = 0f;

    [Header("Pooling (optional)")]
    public bool usePooling = true;
    public int warmPool = 0;

    [Header("Gate Cooldown")]
    public float gateConsumeCooldown = 0.5f;

    public int Count => _active.Count;

    struct Unit
    {
        public Transform t;
        public Rigidbody rb;
        public int slotIndex;
        public float speedMul;
        public float noisePhase;
    }

    readonly List<Unit> _active = new();
    readonly Stack<Unit> _pool = new();

    Transform _poolParent;
    float _nextGateAllowedTime;

    void Awake()
    {
        I = this;

        if (!unitsParent) unitsParent = transform;

        if (usePooling)
        {
            var go = new GameObject("CrowdPool");
            go.transform.SetParent(transform, false);
            _poolParent = go.transform;
        }

        if (lockY && followTarget) fixedY = followTarget.position.y;
    }

    void Start()
    {
        WarmPoolIfNeeded();
        ResetToStart();
    }

    void WarmPoolIfNeeded()
    {
        if (!usePooling) return;
        if (!unitPrefab) return;

        for (int i = 0; i < warmPool; i++)
        {
            var u = CreateNewUnit(i, active: false);
            _pool.Push(u);
        }
    }

    public void ResetToStart()
    {
        // trả hết active về pool (hoặc destroy nếu không pooling)
        for (int i = _active.Count - 1; i >= 0; i--)
            DespawnUnit(_active[i]);

        _active.Clear();

        SetCount(startCount, immediate: true);
        _nextGateAllowedTime = 0f;
    }

    public bool TryApplyOp(GateScoreOp op, int value)
    {
        if (Time.time < _nextGateAllowedTime) return false;
        _nextGateAllowedTime = Time.time + Mathf.Max(0f, gateConsumeCooldown);

        ApplyOp(op, value);
        return true;
    }

    void ApplyOp(GateScoreOp op, int value)
    {
        value = Mathf.Abs(value);
        int cur = Count;
        int next = cur;

        switch (op)
        {
            case GateScoreOp.Add: next = cur + value; break;
            case GateScoreOp.Subtract: next = cur - value; break;
            case GateScoreOp.Multiply: next = cur * Mathf.Max(0, value); break;
            case GateScoreOp.Divide:
                if (value <= 0) return;
                next = Mathf.FloorToInt((float)cur / value);
                break;
        }

        if (next <= 0)
        {
            SetCount(0, immediate: true);
            GameManager.I?.OnPlayerDied();
            return;
        }

        SetCount(next);
    }

    void SetCount(int newCount, bool immediate = false)
    {
        newCount = Mathf.Max(0, newCount);
        int cur = _active.Count;

        if (newCount == cur) return;

        if (newCount > cur)
        {
            int add = newCount - cur;
            for (int i = 0; i < add; i++)
                SpawnOne(cur + i, immediate);
        }
        else
        {
            int remove = cur - newCount;
            for (int i = 0; i < remove; i++)
            {
                int idx = _active.Count - 1;
                var u = _active[idx];
                _active.RemoveAt(idx);
                DespawnUnit(u);
            }
        }
    }

    void SpawnOne(int slotIndex, bool immediate)
    {
        if (!unitPrefab)
        {
            Debug.LogError("[CrowdController] Missing unitPrefab!");
            return;
        }

        Unit u;
        if (usePooling && _pool.Count > 0)
        {
            u = _pool.Pop();
            u.slotIndex = slotIndex;
            u.speedMul = Random.Range(0.92f, 1.08f);
            u.noisePhase = Random.Range(0f, 999f);

            u.t.gameObject.SetActive(true);
            u.t.SetParent(unitsParent, true);
        }
        else
        {
            u = CreateNewUnit(slotIndex, active: true);
        }

        Vector3 basePos = followTarget ? followTarget.position : transform.position;
        if (lockY) basePos.y = fixedY;

        Vector3 pos = basePos + GetSlotOffset(slotIndex);

        if (immediate)
        {
            u.rb.position = pos;
            u.t.position = pos;
        }
        else
        {
            u.rb.position = pos;
        }

        _active.Add(u);
    }

    Unit CreateNewUnit(int slotIndex, bool active)
    {
        Vector3 basePos = followTarget ? followTarget.position : transform.position;
        if (lockY) basePos.y = fixedY;

        Vector3 pos = basePos + GetSlotOffset(slotIndex);
        var go = Instantiate(unitPrefab, pos, Quaternion.identity, active ? unitsParent : _poolParent);
        go.name = $"CrowdUnit_{slotIndex}";

        // đảm bảo trigger hoạt động ổn định
        var rb = go.GetComponent<Rigidbody>();
        if (!rb) rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        if (!string.IsNullOrEmpty(unitTag))
        {
            try { go.tag = unitTag; } catch { /* nếu tag chưa tạo */ }
        }

        if (!active) go.SetActive(false);

        return new Unit
        {
            t = go.transform,
            rb = rb,
            slotIndex = slotIndex,
            speedMul = Random.Range(0.92f, 1.08f),
            noisePhase = Random.Range(0f, 999f),
        };
    }

    void DespawnUnit(Unit u)
    {
        if (u.t == null) return;

        if (!usePooling)
        {
            Destroy(u.t.gameObject);
            return;
        }

        u.t.gameObject.SetActive(false);
        u.t.SetParent(_poolParent ? _poolParent : transform, true);
        _pool.Push(u);
    }

    void FixedUpdate()
    {
        if (respectGameplayRunning && !GameManager.GameplayRunning) return;
        if (!followTarget) return;

        Vector3 center = followTarget.position;
        if (lockY) center.y = fixedY;

        float dt = Time.fixedDeltaTime;

        for (int i = 0; i < _active.Count; i++)
        {
            var u = _active[i];
            if (!u.t) continue;

            Vector3 desired = center + GetSlotOffset(u.slotIndex);

            // jitter nhẹ cho tự nhiên
            float n = Mathf.PerlinNoise(u.noisePhase, Time.time * 0.7f) - 0.5f;
            desired.x += n * jitter;
            desired.z += (0.5f - Mathf.PerlinNoise(u.noisePhase + 13.7f, Time.time * 0.7f)) * jitter;

            Vector3 cur = u.rb.position;
            Vector3 next = Vector3.Lerp(cur, desired, 1f - Mathf.Exp(-(followSpeed * u.speedMul) * dt));
            u.rb.MovePosition(next);

            _active[i] = u;
        }
    }

    Vector3 GetSlotOffset(int idx)
    {
        // sunflower / spiral distribution (blob)
        const float goldenAngle = 2.39996323f; // ~137.5deg
        float r = spacing * Mathf.Sqrt(idx);
        float a = idx * goldenAngle;

        float x = r * Mathf.Cos(a);
        float z = r * Mathf.Sin(a);

        z = Mathf.Clamp(z, -maxZSpread, maxZSpread);
        return new Vector3(x, 0f, z);
    }
}
