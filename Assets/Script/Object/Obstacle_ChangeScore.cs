using UnityEngine;

[DisallowMultipleComponent]
public class Obstacle_ChangeScore : MonoBehaviour
{
    public enum ObstacleOp { Subtract, Divide }

    [Header("Target Stat")]
    public GateStatTarget statTarget = GateStatTarget.Power;

    [Header("Effect")]
    public ObstacleOp operation = ObstacleOp.Subtract;

    [Tooltip("Subtract: trừ bao nhiêu. Divide: chia cho bao nhiêu (>=1).")]
    [Min(0)]
    public int amount = 1;

    [Header("One-time")]
    public bool oneTimeUse = true;

    [Header("Optional")]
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

        switch (operation)
        {
            case ObstacleOp.Subtract:
                stats.ApplyOp(GateScoreOp.Subtract, val, statTarget);
                break;

            case ObstacleOp.Divide:
                if (val <= 0) val = 1;
                stats.ApplyOp(GateScoreOp.Divide, val, statTarget);
                break;
        }

        if (oneTimeUse)
        {
            _used = true;

            var cols = GetComponents<Collider>();
            for (int i = 0; i < cols.Length; i++)
                if (cols[i]) cols[i].enabled = false;

            if (disableObjectAfterUse)
                gameObject.SetActive(false);
        }
    }

    public void ResetUse()
    {
        _used = false;
        var cols = GetComponents<Collider>();
        for (int i = 0; i < cols.Length; i++)
            if (cols[i]) cols[i].enabled = true;
    }
}