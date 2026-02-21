using System;
using TMPro;
using UnityEngine;

public class Gate_DualCrowdCount : MonoBehaviour
{
    [Serializable]
    public class DoorConfig
    {
        public Gate_DualCrowdCountDoor door;

        [Header("Operation")]
        public GateScoreOp operation = GateScoreOp.Add;
        public int value = 10;

        [Header("Visual Targets (drag here)")]
        [Tooltip("Nếu Text không nằm con trong door object, kéo TMP_Text của cửa vào đây.")]
        public TMP_Text label3D;

        [Tooltip("Nếu muốn đổi màu đúng mesh của cửa, kéo Renderer(s) của cửa vào đây. Nếu để trống sẽ auto-find trong door.")]
        public Renderer[] targetRenderers;
    }

    [Header("Doors (2 or 3)")]
    [Tooltip("Kéo 2 hoặc 3 cửa vào đây. Thằng đầu tiên chạm cửa nào thì chọn cửa đó và lock tất cả cửa còn lại.")]
    public DoorConfig[] doors;

    [Header("Detect")]
    public string unitTag = "Player";

    [Header("Auto Color")]
    public bool autoColor = true;
    public Color addColor = new Color(0.20f, 0.90f, 0.35f);
    public Color subtractColor = new Color(1.00f, 0.25f, 0.25f);
    public Color multiplyColor = new Color(0.85f, 0.30f, 1.00f);
    public Color divideColor = new Color(1.00f, 0.65f, 0.15f);

    bool _locked;

    void Awake() => RebindAndRefreshVisuals();

#if UNITY_EDITOR
    void OnValidate() => RebindAndRefreshVisuals();
#endif

    void RebindAndRefreshVisuals()
    {
        if (doors == null) return;

        for (int i = 0; i < doors.Length; i++)
        {
            var cfg = doors[i];
            if (cfg == null || !cfg.door) continue;

            cfg.door.BindGroup(this);
            cfg.door.SetVisualTargets(cfg.label3D, cfg.targetRenderers);

            string txt = FormatDoorText(cfg.operation, cfg.value);
            Color col = autoColor ? GetColorForOp(cfg.operation) : Color.white;

            cfg.door.ApplyVisual(txt, col);
        }
    }

    string FormatDoorText(GateScoreOp op, int value)
    {
        value = Mathf.Abs(value);
        return op switch
        {
            GateScoreOp.Add => $"+{value}",
            GateScoreOp.Subtract => $"-{value}",
            GateScoreOp.Multiply => $"x{value}",
            GateScoreOp.Divide => $"÷{value}",
            _ => $"+{value}"
        };
    }

    Color GetColorForOp(GateScoreOp op) => op switch
    {
        GateScoreOp.Add => addColor,
        GateScoreOp.Subtract => subtractColor,
        GateScoreOp.Multiply => multiplyColor,
        GateScoreOp.Divide => divideColor,
        _ => addColor
    };

    DoorConfig FindConfig(Gate_DualCrowdCountDoor door)
    {
        if (doors == null) return null;
        for (int i = 0; i < doors.Length; i++)
            if (doors[i] != null && doors[i].door == door)
                return doors[i];
        return null;
    }

    public void TryUse(Gate_DualCrowdCountDoor door, Collider other)
    {
        if (_locked) return;
        if (!GameManager.GameplayRunning) return;

        if (!string.IsNullOrEmpty(unitTag) && !other.CompareTag(unitTag))
            return;

        var cfg = FindConfig(door);
        if (cfg == null) return;

        var crowd = CrowdController.I ? CrowdController.I : FindObjectOfType<CrowdController>(true);
        if (!crowd) return;

        // cooldown fail => chưa lock, để OnTriggerStay thử lại
        if (!crowd.TryApplyOp(cfg.operation, cfg.value))
            return;

        // apply thành công => lock toàn bộ cửa trong group (2 hoặc 3)
        _locked = true;

        for (int i = 0; i < doors.Length; i++)
        {
            if (doors[i] == null || !doors[i].door) continue;
            doors[i].door.SetLocked(true);
        }
    }
}
