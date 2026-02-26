using TMPro;
using UnityEngine;
using Sirenix.OdinInspector;

public enum GateScoreOp { Add, Subtract, Multiply, Divide }
public enum GateStatTarget { Power, Count }

public class Gate_ChangeScore : MonoBehaviour
{
    [Title("Gate")]
    [HorizontalGroup("Core", Width = 0.35f)]
    [LabelText("Stat")]
    [OnValueChanged(nameof(RefreshVisual), true)]
    public GateStatTarget statTarget = GateStatTarget.Power;

    [HorizontalGroup("Core", Width = 0.55f)]
    [LabelText("Operation")]
    [OnValueChanged(nameof(RefreshVisual), true)]
    public GateScoreOp operation = GateScoreOp.Add;

    [HorizontalGroup("Core", Width = 0.45f)]
    [LabelText("Value"), MinValue(0)]
    [OnValueChanged(nameof(RefreshVisual), true)]
    public int value = 10;

    [FoldoutGroup("Visual (Advanced)", expanded: false)]
    public TMP_Text label3D;

    [FoldoutGroup("Visual (Advanced)", expanded: false)]
    [Tooltip("Để trống sẽ tự lấy Renderer con")]
    public Renderer[] targetRenderers;

    [FoldoutGroup("Visual (Advanced)", expanded: false)]
    public bool autoColor = true;

    [FoldoutGroup("Visual (Advanced)", expanded: false)]
    public Color addColor = new Color(0.20f, 0.90f, 0.35f);
    [FoldoutGroup("Visual (Advanced)", expanded: false)]
    public Color subtractColor = new Color(1.00f, 0.25f, 0.25f);
    [FoldoutGroup("Visual (Advanced)", expanded: false)]
    public Color multiplyColor = new Color(0.85f, 0.30f, 1.00f);
    [FoldoutGroup("Visual (Advanced)", expanded: false)]
    public Color divideColor = new Color(1.00f, 0.65f, 0.15f);

    static readonly int ColorID = Shader.PropertyToID("_Color");
    static readonly int BaseColorID = Shader.PropertyToID("_BaseColor");

    MaterialPropertyBlock _mpb;
    bool _used;
    MultipleGate _group;

    void Awake()
    {
        EnsureRenderers();
        _group = GetComponentInParent<MultipleGate>();
        RefreshVisual();
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        EnsureRenderers();
        if (!Application.isPlaying)
            RefreshVisual();
    }
#endif

    void EnsureRenderers()
    {
        if (targetRenderers == null || targetRenderers.Length == 0)
            targetRenderers = GetComponentsInChildren<Renderer>(true);
    }

    public void RefreshVisual()
    {
        if (label3D)
        {
            string prefix = statTarget == GateStatTarget.Power ? "P" : "C";
            label3D.text = operation switch
            {
                GateScoreOp.Add => $"{prefix} +{value}",
                GateScoreOp.Subtract => $"{prefix} -{value}",
                GateScoreOp.Multiply => $"{prefix} x{value}",
                GateScoreOp.Divide => $"{prefix} ÷{value}",
                _ => $"{prefix} +{value}"
            };
            label3D.color = Color.white;
        }

        if (!autoColor || targetRenderers == null) return;

        Color c = operation switch
        {
            GateScoreOp.Add => addColor,
            GateScoreOp.Subtract => subtractColor,
            GateScoreOp.Multiply => multiplyColor,
            GateScoreOp.Divide => divideColor,
            _ => addColor
        };

        _mpb ??= new MaterialPropertyBlock();

        foreach (var r in targetRenderers)
        {
            if (!r) continue;
            var mat = r.sharedMaterial;
            if (!mat) continue;

            r.GetPropertyBlock(_mpb);
            if (mat.HasProperty(BaseColorID)) _mpb.SetColor(BaseColorID, c);
            else if (mat.HasProperty(ColorID)) _mpb.SetColor(ColorID, c);
            else continue;

            r.SetPropertyBlock(_mpb);
        }
    }

    public void ExternalDisable()
    {
        _used = true;
        SetCollidersEnabled(false);
    }

    public void ResetUse()
    {
        _used = false;
        SetCollidersEnabled(true);
    }

    void SetCollidersEnabled(bool enabled)
    {
        var cols = GetComponents<Collider>();
        for (int i = 0; i < cols.Length; i++)
            if (cols[i]) cols[i].enabled = enabled;
    }

    void OnTriggerEnter(Collider other) => TryUse(other);
    void OnTriggerStay(Collider other) => TryUse(other);

    void TryUse(Collider other)
    {
        if (_used) return;
        if (!GameManager.GameplayRunning) return;

        var stats = other.GetComponent<PlayerScoreController>() ?? other.GetComponentInParent<PlayerScoreController>();
        if (!stats) return;

        _group ??= GetComponentInParent<MultipleGate>();
        bool lockedByGroup = false;

        if (_group)
        {
            if (!_group.TryBeginGateUse(this))
                return;
            lockedByGroup = true;
        }

        if (!stats.TryApplyOp(operation, value, statTarget))
        {
            if (lockedByGroup) _group.CancelPendingGateUse(this);
            return;
        }

        _used = true;
        SetCollidersEnabled(false);

        if (lockedByGroup) _group.CommitGateUse(this);
    }
}