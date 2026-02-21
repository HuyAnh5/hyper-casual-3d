using TMPro;
using UnityEngine;

public class Gate_ChangeScore : MonoBehaviour
{
    public GateScoreOp operation = GateScoreOp.Add;
    public int value = 10;

    [Header("Visual (optional)")]
    public TMP_Text label3D;

    [Tooltip("Để trống sẽ tự lấy tất cả Renderer con")]
    public Renderer[] targetRenderers;

    public bool autoColor = true;

    [Header("One Color Per Op")]
    public Color addColor = new Color(0.20f, 0.90f, 0.35f); // +
    public Color subtractColor = new Color(1.00f, 0.25f, 0.25f); // -
    public Color multiplyColor = new Color(0.85f, 0.30f, 1.00f); // x
    public Color divideColor = new Color(1.00f, 0.65f, 0.15f); // ÷

    static readonly int ColorID = Shader.PropertyToID("_Color");
    static readonly int BaseColorID = Shader.PropertyToID("_BaseColor");

    MaterialPropertyBlock _mpb;
    bool _used;

    void Awake()
    {
        if (targetRenderers == null || targetRenderers.Length == 0)
            targetRenderers = GetComponentsInChildren<Renderer>(true);

        ApplyVisual();
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (!Application.isPlaying)
        {
            if (targetRenderers == null || targetRenderers.Length == 0)
                targetRenderers = GetComponentsInChildren<Renderer>(true);
            ApplyVisual();
        }
    }
#endif

    void ApplyVisual()
    {
        if (label3D)
        {
            label3D.text = operation switch
            {
                GateScoreOp.Add => $"+{value}",
                GateScoreOp.Subtract => $"-{value}",
                GateScoreOp.Multiply => $"x{value}",
                GateScoreOp.Divide => $"÷{value}",
                _ => $"+{value}"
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
            if (mat.HasProperty(BaseColorID)) _mpb.SetColor(BaseColorID, c); // URP
            else if (mat.HasProperty(ColorID)) _mpb.SetColor(ColorID, c);    // Built-in
            else continue;

            r.SetPropertyBlock(_mpb);
        }
    }

    void OnTriggerEnter(Collider other) => TryUse(other);
    void OnTriggerStay(Collider other) => TryUse(other);

    void TryUse(Collider other)
    {
        if (_used) return;
        if (!GameManager.GameplayRunning) return;

        var stats = other.GetComponent<PlayerScoreSizeController>() ?? other.GetComponentInParent<PlayerScoreSizeController>();
        if (!stats) return;

        // cooldown 0.5s nằm trong PlayerScoreSizeController
        if (!stats.TryApplyOp(operation, value))
            return;

        _used = true;

        // Không destroy cửa nữa, chỉ tắt collider để khỏi trigger lại
        var col = GetComponent<Collider>();
        if (col) col.enabled = false;
    }
}
