using System;
using System.Collections.Generic;
using UnityEngine;
using Sirenix.OdinInspector;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

[DisallowMultipleComponent]
public class MultipleGate : MonoBehaviour
{
    [Serializable]
    [InlineProperty]
    [HideLabel]
    public class GateEntry
    {
        // Dòng 1: Gate
        [LabelText("Gate")]
        [Required]
        [OnValueChanged(nameof(NotifyOwner), true)]
        public Gate_ChangeScore gate;

        // Dòng 2: Operation + Value (nằm chung 1 hàng)
        [HorizontalGroup("OpRow", Width = 0.55f)]
        [LabelText("Operation")]
        [OnValueChanged(nameof(NotifyOwner), true)]
        public GateScoreOp operation = GateScoreOp.Add;

        [HorizontalGroup("OpRow", Width = 0.45f)]
        [LabelText("Value")]
        [MinValue(0)]
        [OnValueChanged(nameof(NotifyOwner), true)]
        public int value = 10;

        [NonSerialized] private MultipleGate _owner;

        public void Bind(MultipleGate owner) => _owner = owner;
        void NotifyOwner()
        {
            if (_owner) _owner.ApplyEntryToGate(this);
        }
    }

    [Title("Gates")]
    [InfoBox("Ấn + để thêm gate. Mỗi entry: kéo Gate_ChangeScore vào rồi chỉnh Operation/Value. Chạm 1 gate -> các gate còn lại bị vô hiệu.")]
    [ListDrawerSettings(Expanded = true, DraggableItems = true, ShowIndexLabels = false, ShowPaging = false)]
    public List<GateEntry> gates = new();

    [Title("Group Rule")]
    public bool disableOtherGatesAfterChoose = true;

    private Gate_ChangeScore _pendingGate;
    private Gate_ChangeScore _chosenGate;

    void Awake()
    {
        BindOwners();
        ApplyAllToGates();
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (Application.isPlaying) return;
        BindOwners();
        ApplyAllToGates();
    }
#endif

    void BindOwners()
    {
        for (int i = 0; i < gates.Count; i++)
            if (gates[i] != null) gates[i].Bind(this);
    }

    [Button("Auto Collect Child Gates", ButtonSizes.Medium)]
    public void AutoCollectChildGates()
    {
        var found = GetComponentsInChildren<Gate_ChangeScore>(true);
        gates.Clear();
        foreach (var g in found)
        {
            if (!g) continue;
            gates.Add(new GateEntry
            {
                gate = g,
                operation = g.operation,
                value = g.value
            });
        }
        BindOwners();
        ApplyAllToGates();
    }

    public void ApplyAllToGates()
    {
        for (int i = 0; i < gates.Count; i++)
            ApplyEntryToGate(gates[i]);
    }

    public void ApplyEntryToGate(GateEntry e)
    {
        if (e == null || !e.gate) return;

        // Sync đúng 2 field bạn muốn chỉnh
        e.gate.operation = e.operation;
        e.gate.value = e.value;

        // Update text/màu theo logic sẵn có của Gate
        e.gate.RefreshVisual();
    }

    // ====== Group lock logic (được Gate_ChangeScore gọi) ======

    public bool TryBeginGateUse(Gate_ChangeScore gate)
    {
        if (!gate) return false;

        // đã chọn 1 gate rồi -> chặn tất cả gate khác
        if (_chosenGate)
            return _chosenGate == gate;

        // tránh 2 gate trigger cùng frame
        if (_pendingGate && _pendingGate != gate)
            return false;

        _pendingGate = gate;
        return true;
    }

    public void CancelPendingGateUse(Gate_ChangeScore gate)
    {
        if (_chosenGate) return;
        if (_pendingGate == gate) _pendingGate = null;
    }

    public void CommitGateUse(Gate_ChangeScore gate)
    {
        if (_chosenGate) return;

        _chosenGate = gate;
        _pendingGate = null;

        if (!disableOtherGatesAfterChoose) return;

        for (int i = 0; i < gates.Count; i++)
        {
            var g = gates[i]?.gate;
            if (!g || g == gate) continue;
            g.ExternalDisable();
        }
    }

    [Button("Reset Group Lock (Test)", ButtonSizes.Medium)]
    public void ResetGroupLock()
    {
        _pendingGate = null;
        _chosenGate = null;

        for (int i = 0; i < gates.Count; i++)
        {
            var g = gates[i]?.gate;
            if (g) g.ResetUse();
        }
    }

#if UNITY_EDITOR
    private int _editorSyncHash;

    // Odin gọi mỗi lần vẽ inspector -> mình dùng để phát hiện thay đổi và sync ngay
    [OnInspectorGUI]
    private void EditorLiveSync()
    {
        if (Application.isPlaying) return;

        int h = ComputeEditorHash();
        if (h == _editorSyncHash) return;

        _editorSyncHash = h;

        // Sync xuống gate + refresh visual
        ApplyAllToGates();

        // Mark dirty để Prefab/Scene lưu thay đổi
        EditorUtility.SetDirty(this);
        for (int i = 0; i < gates.Count; i++)
        {
            var g = gates[i]?.gate;
            if (!g) continue;
            EditorUtility.SetDirty(g);

            // Ghi nhận prefab modifications (khi gate là prefab instance)
            PrefabUtility.RecordPrefabInstancePropertyModifications(g);
        }

        // Nếu đang ở scene (không phải prefab asset) thì mark scene dirty
        if (gameObject.scene.IsValid())
            EditorSceneManager.MarkSceneDirty(gameObject.scene);
    }

    private int ComputeEditorHash()
    {
        unchecked
        {
            int h = 17;
            h = h * 23 + disableOtherGatesAfterChoose.GetHashCode();
            h = h * 23 + (gates?.Count ?? 0);

            if (gates != null)
            {
                for (int i = 0; i < gates.Count; i++)
                {
                    var e = gates[i];
                    int id = (e != null && e.gate) ? e.gate.GetInstanceID() : 0;
                    int op = (e != null) ? (int)e.operation : 0;
                    int val = (e != null) ? e.value : 0;

                    h = h * 23 + id;
                    h = h * 23 + op;
                    h = h * 23 + val;
                }
            }
            return h;
        }
    }
#endif
}