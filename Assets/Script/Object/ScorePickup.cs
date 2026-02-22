using UnityEngine;

[DisallowMultipleComponent]
public class ScorePickup : MonoBehaviour
{
    [Header("Score")]
    [Min(0)]
    public int addScore = 1;

    [Header("Consume")]
    public bool destroyOnCollect = true;

    [Tooltip("Nếu destroyOnCollect = false thì sẽ SetActive(false).")]
    public bool disableOnCollect = true;

    [Header("Optional")]
    [Tooltip("Nếu muốn pickup chỉ ăn được khi game đang chạy.")]
    public bool requireGameplayRunning = true;

    bool _collected;

    void OnTriggerEnter(Collider other) => TryCollect(other);
    void OnTriggerStay(Collider other) => TryCollect(other);

    void TryCollect(Collider other)
    {
        if (_collected) return;
        if (requireGameplayRunning && !GameManager.GameplayRunning) return;

        var stats = other.GetComponent<PlayerScoreController>() ?? other.GetComponentInParent<PlayerScoreController>();
        if (!stats) return;

        // + điểm (không dùng gate cooldown)
        stats.ApplyOp(GateScoreOp.Add, addScore);

        _collected = true;

        // tắt collider ngay để không double-trigger
        var cols = GetComponents<Collider>();
        for (int i = 0; i < cols.Length; i++)
            if (cols[i]) cols[i].enabled = false;

        if (destroyOnCollect)
        {
            Destroy(gameObject);
        }
        else if (disableOnCollect)
        {
            gameObject.SetActive(false);
        }
    }

    // optional: nếu bạn reset attempt mà không reload scene
    public void ResetCollect()
    {
        _collected = false;
        var cols = GetComponents<Collider>();
        for (int i = 0; i < cols.Length; i++)
            if (cols[i]) cols[i].enabled = true;

        gameObject.SetActive(true);
    }
}