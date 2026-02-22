using UnityEngine;

[DisallowMultipleComponent]
public class Obstacle_ChangeScore : MonoBehaviour
{
    public enum ObstacleOp { Subtract, Divide }

    [Header("Effect")]
    public ObstacleOp operation = ObstacleOp.Subtract;

    [Tooltip("Subtract: trừ bao nhiêu. Divide: chia cho bao nhiêu (>=1).")]
    [Min(0)]
    public int amount = 1;

    [Header("One-time")]
    [Tooltip("Bật = chỉ ăn 1 lần rồi tắt collider")]
    public bool oneTimeUse = true;

    [Header("Optional")]
    [Tooltip("Nếu true, sau khi kích hoạt sẽ tắt gameobject (ẩn obstacle).")]
    public bool disableObjectAfterUse = false;

    private bool _used;

    void OnTriggerEnter(Collider other) => TryApply(other);
    void OnTriggerStay(Collider other) => TryApply(other);

    void TryApply(Collider other)
    {
        if (_used) return;
        if (!GameManager.GameplayRunning) return;

        var stats = other.GetComponent<PlayerScoreController>() ?? other.GetComponentInParent<PlayerScoreController>();
        if (!stats) return;

        int val = Mathf.Abs(amount);

        // Apply trực tiếp lên Score (không dùng gate cooldown)
        switch (operation)
        {
            case ObstacleOp.Subtract:
                stats.ApplyOp(GateScoreOp.Subtract, val);
                break;

            case ObstacleOp.Divide:
                // tránh chia cho 0
                if (val <= 0) val = 1;
                stats.ApplyOp(GateScoreOp.Divide, val);
                break;
        }

        if (oneTimeUse)
        {
            _used = true;

            // tắt collider để chắc chắn không ăn lại
            var cols = GetComponents<Collider>();
            for (int i = 0; i < cols.Length; i++)
                if (cols[i]) cols[i].enabled = false;

            if (disableObjectAfterUse)
                gameObject.SetActive(false);
        }
    }

    // dùng khi bạn reset attempt mà KHÔNG reload scene (optional)
    public void ResetUse()
    {
        _used = false;
        var cols = GetComponents<Collider>();
        for (int i = 0; i < cols.Length; i++)
            if (cols[i]) cols[i].enabled = true;
    }
}