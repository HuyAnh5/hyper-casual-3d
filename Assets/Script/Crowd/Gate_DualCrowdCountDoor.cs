using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
public class Gate_DualCrowdCountDoor : MonoBehaviour
{
    Gate_DualCrowdCount _group;
    Collider _col;

    TMP_Text _label;
    Renderer[] _renderers;
    MaterialPropertyBlock _mpb;

    static readonly int ColorID = Shader.PropertyToID("_Color");
    static readonly int BaseColorID = Shader.PropertyToID("_BaseColor");

    bool _locked;

    void Awake()
    {
        _col = GetComponent<Collider>();
        if (_col) _col.isTrigger = true;
        CacheVisualRefsIfNeeded();
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        _col = GetComponent<Collider>();
        if (_col) _col.isTrigger = true;
        CacheVisualRefsIfNeeded();
    }
#endif

    void CacheVisualRefsIfNeeded()
    {
        // auto-find nếu group chưa override
        if (!_label) _label = GetComponentInChildren<TMP_Text>(true);
        if (_renderers == null || _renderers.Length == 0)
            _renderers = GetComponentsInChildren<Renderer>(true);
    }

    public void BindGroup(Gate_DualCrowdCount g) => _group = g;

    // group truyền label/renderers override (kéo từ inspector)
    public void SetVisualTargets(TMP_Text labelOverride, Renderer[] renderersOverride)
    {
        if (labelOverride) _label = labelOverride;
        if (renderersOverride != null && renderersOverride.Length > 0) _renderers = renderersOverride;
        CacheVisualRefsIfNeeded();
    }

    public void ApplyVisual(string text, Color color)
    {
        CacheVisualRefsIfNeeded();

        if (_label) _label.text = text;

        if (_renderers == null) return;

        _mpb ??= new MaterialPropertyBlock();
        foreach (var r in _renderers)
        {
            if (!r) continue;
            var mat = r.sharedMaterial;
            if (!mat) continue;

            r.GetPropertyBlock(_mpb);
            if (mat.HasProperty(BaseColorID)) _mpb.SetColor(BaseColorID, color); // URP
            else if (mat.HasProperty(ColorID)) _mpb.SetColor(ColorID, color);    // Built-in
            else continue;

            r.SetPropertyBlock(_mpb);
        }
    }

    public void SetLocked(bool locked)
    {
        _locked = locked;
        if (_col) _col.enabled = !locked; // lock = không thể apply cửa này nữa
    }

    void OnTriggerEnter(Collider other)
    {
        if (_locked) return;
        _group?.TryUse(this, other);
    }

    void OnTriggerStay(Collider other)
    {
        if (_locked) return;
        _group?.TryUse(this, other); // đứng trong cửa chờ hết cooldown vẫn ăn được
    }
}
