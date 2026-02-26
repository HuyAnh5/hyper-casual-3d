// PlayerScoreController.cs
using UnityEngine;

public class PlayerScoreController : MonoBehaviour
{
    [Header("Player Stats")]
    [Min(0)] public int startPower = 1;
    [Min(0)] public int startCount = 1;

    [Header("Caps")]
    [Min(0)] public int maxPower = 30;
    [Min(0)] public int maxCount = 15;

    [SerializeField] private int inspectorPower; // debug trong Inspector
    [SerializeField] private int inspectorCount; // debug trong Inspector

    /// <summary>POWER: vừa là damage/đạn vừa quyết định fire-rate.</summary>
    public int Power { get; private set; }

    /// <summary>COUNT: số lượng súng/nòng bắn song song.</summary>
    public int Count { get; private set; }

    // Backward-compat nếu chỗ nào còn đọc Score
    public int Score => Power;

    public System.Action OnStatsChanged;

    [Header("Reset Behavior")]
    public bool forceRestoreStartScaleOnReset = true;

    [Header("Gate Consume Cooldown")]
    [Tooltip("Sau khi ăn 1 cửa, phải đợi X giây mới được ăn cửa tiếp theo ( + / - / x / ÷ ).")]
    public float gateConsumeCooldown = 0.5f;

    Vector3 _startLocalScale;
    float _nextGateAllowedTime;

    void Awake()
    {
        _startLocalScale = transform.localScale;
        ResetToStart();
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        // Keep debug fields roughly in sync in editor
        inspectorPower = Mathf.Clamp(startPower, 0, maxPower);
        inspectorCount = Mathf.Clamp(startCount, 0, maxCount);
    }
#endif

    public void ResetToStart()
    {
        Power = Mathf.Clamp(startPower, 0, maxPower);
        Count = Mathf.Clamp(startCount, 0, maxCount);

        inspectorPower = Power;
        inspectorCount = Count;

        _nextGateAllowedTime = 0f;

        if (forceRestoreStartScaleOnReset)
            transform.localScale = _startLocalScale;

        OnStatsChanged?.Invoke();
    }

    /// <summary>
    /// Dùng cho Gate: nếu đang trong cooldown thì sẽ bỏ qua.
    /// Trả về true nếu đã áp dụng thành công.
    /// </summary>
    public bool TryApplyOp(GateScoreOp op, int value, GateStatTarget statTarget)
    {
        if (Time.time < _nextGateAllowedTime) return false;
        _nextGateAllowedTime = Time.time + Mathf.Max(0f, gateConsumeCooldown);
        ApplyOp(op, value, statTarget);
        return true;
    }

    public void ApplyOp(GateScoreOp op, int value, GateStatTarget statTarget)
    {
        value = Mathf.Abs(value);

        if (statTarget == GateStatTarget.Power)
        {
            int next = Power;
            switch (op)
            {
                case GateScoreOp.Add: next = Power + value; break;
                case GateScoreOp.Subtract: next = Power - value; break;
                case GateScoreOp.Multiply: next = Power * Mathf.Max(0, value); break;
                case GateScoreOp.Divide:
                    if (value <= 0) return;
                    next = Mathf.FloorToInt((float)Power / value);
                    break;
            }

            Power = Mathf.Clamp(next, 0, maxPower);
            inspectorPower = Power;
        }
        else // Count
        {
            int next = Count;
            switch (op)
            {
                case GateScoreOp.Add: next = Count + value; break;
                case GateScoreOp.Subtract: next = Count - value; break;
                case GateScoreOp.Multiply: next = Count * Mathf.Max(0, value); break;
                case GateScoreOp.Divide:
                    if (value <= 0) return;
                    next = Mathf.FloorToInt((float)Count / value);
                    break;
            }

            Count = Mathf.Clamp(next, 0, maxCount);
            inspectorCount = Count;
        }

        // ✅ Thua nếu Power <= 0 hoặc Count <= 0
        if (Power <= 0 || Count <= 0)
        {
            GameManager.I?.OnPlayerDied();
            return;
        }

        OnStatsChanged?.Invoke();
    }
}