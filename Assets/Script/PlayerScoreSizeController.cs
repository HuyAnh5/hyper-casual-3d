using UnityEngine;

public class PlayerScoreSizeController : MonoBehaviour
{
    [Header("Score")]
    public int startScore = 1;

    [SerializeField] private int inspectorScore; // debug trong Inspector
    public int Score { get; private set; }

    [Header("Scale from Score")]
    public bool scaleWithScore = true;
    public float baseScale = 0.6f;
    public float scalePerSqrt = 0.22f;
    public float maxScale = 4.0f;
    public float zStretch = 1.15f;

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
        inspectorScore = startScore;
    }
#endif

    public void ResetToStart()
    {
        Score = startScore;
        inspectorScore = Score;

        _nextGateAllowedTime = 0f;

        if (forceRestoreStartScaleOnReset)
            transform.localScale = _startLocalScale;

        ApplyScale();
    }

    /// <summary>
    /// Dùng cho Gate: nếu đang trong cooldown thì sẽ bỏ qua.
    /// Trả về true nếu đã áp dụng thành công.
    /// </summary>
    public bool TryApplyOp(GateScoreOp op, int value)
    {
        if (Time.time < _nextGateAllowedTime) return false;
        _nextGateAllowedTime = Time.time + Mathf.Max(0f, gateConsumeCooldown);
        ApplyOp(op, value);
        return true;
    }

    public void ApplyOp(GateScoreOp op, int value)
    {
        value = Mathf.Abs(value);

        int next = Score;
        switch (op)
        {
            case GateScoreOp.Add: next = Score + value; break;
            case GateScoreOp.Subtract: next = Score - value; break;
            case GateScoreOp.Multiply: next = Score * Mathf.Max(0, value); break;
            case GateScoreOp.Divide:
                if (value <= 0) return;
                next = Mathf.FloorToInt((float)Score / value);
                break;
        }

        Score = next;
        inspectorScore = Score;

        if (Score < 0)
        {
            GameManager.I?.OnPlayerDied();
            return;
        }

        ApplyScale();
    }

    void ApplyScale()
    {
        if (!scaleWithScore) return;

        float s = baseScale + scalePerSqrt * Mathf.Sqrt(Mathf.Max(0, Score) + 1);
        s = Mathf.Clamp(s, 0.2f, maxScale);

        transform.localScale = new Vector3(s, s, s * zStretch);
    }
}

public enum GateScoreOp { Add, Subtract, Multiply, Divide }
