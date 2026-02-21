using TMPro;
using UnityEngine;

public class FinishLine : MonoBehaviour
{
    [Header("Goal")]
    public int requiredScore = 10;

    [Tooltip("Text 3D trên vạch đích (TMP).")]
    public TMP_Text label3D;

    public bool showAsAtLeast = true;

    bool _done;
    Collider _col;

    void Awake()
    {
        _col = GetComponent<Collider>();
        RefreshLabel();
    }

#if UNITY_EDITOR
    void OnValidate() => RefreshLabel();
#endif

    void RefreshLabel()
    {
        if (!label3D) return;
        label3D.text = showAsAtLeast ? $"{requiredScore}" : requiredScore.ToString();
    }

    void OnTriggerEnter(Collider other)
    {
        if (_done) return;
        if (!GameManager.GameplayRunning) return;

        var player = other.GetComponent<PlayerRunnerController>() ?? other.GetComponentInParent<PlayerRunnerController>();
        if (!player) return;

        _done = true;
        if (_col) _col.enabled = false;

        var stats = other.GetComponent<PlayerScoreSizeController>() ?? other.GetComponentInParent<PlayerScoreSizeController>();
        if (!stats && GameManager.I) stats = GameManager.I.playerStats;

        if (!stats || stats.Score < requiredScore)
        {
            GameManager.I?.OnPlayerDied(); // giờ sẽ hiện Lose panel, không tự reload
            return;
        }

        GameManager.I?.OnReachedFinish();
    }
}
