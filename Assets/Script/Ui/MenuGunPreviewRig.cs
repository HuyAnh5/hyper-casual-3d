using System.Collections.Generic;
using UnityEngine;

public class MenuGunPreviewRig : MonoBehaviour
{
    [Header("Refs")]
    public WeaponTierDatabaseSO weaponDB;
    public Transform previewRoot;

    [Tooltip("Prefab cho mỗi khẩu trong preview (chỉ là holder). Nếu để trống sẽ tạo empty.")]
    public Transform gunHolderPrefab;

    [Header("Formation")]
    public int maxCols = 5;
    public float colSpacing = 0.28f;
    public float rowSpacing = 0.40f;
    public float zOffset = 0f;
    public float yOffset = 0f;

    readonly List<Transform> _holders = new();
    readonly Dictionary<Transform, GameObject> _holderToModelInstance = new();

    int _currentPower = 1;

    public void SetPower(int power)
    {
        _currentPower = Mathf.Clamp(power, 1, 30);
        ApplyModelToAll();
    }

    public void SetCount(int count)
    {
        count = Mathf.Max(0, count);
        EnsureHolderCount(count);
        Reposition();
        ApplyModelToAll(); // đảm bảo holder mới cũng có model
    }

    void EnsureHolderCount(int desired)
    {
        while (_holders.Count > desired)
        {
            var h = _holders[^1];
            _holders.RemoveAt(_holders.Count - 1);

            if (h)
            {
                if (_holderToModelInstance.TryGetValue(h, out var m) && m) Destroy(m);
                _holderToModelInstance.Remove(h);
                Destroy(h.gameObject);
            }
        }

        while (_holders.Count < desired)
        {
            Transform h;
            if (gunHolderPrefab) h = Instantiate(gunHolderPrefab, previewRoot);
            else
            {
                var go = new GameObject($"PreviewGun_{_holders.Count}");
                h = go.transform;
                h.SetParent(previewRoot, false);
            }

            h.localPosition = Vector3.zero;
            h.localRotation = Quaternion.identity;
            _holders.Add(h);
        }
    }

    void ApplyModelToAll()
    {
        if (!weaponDB) return;
        var profile = weaponDB.GetByPower(_currentPower);
        if (profile == null) return;

        for (int i = 0; i < _holders.Count; i++)
        {
            var h = _holders[i];
            if (!h) continue;

            // clear old
            if (_holderToModelInstance.TryGetValue(h, out var old) && old)
                Destroy(old);

            _holderToModelInstance[h] = null;

            if (profile.modelPrefab)
            {
                var model = Instantiate(profile.modelPrefab, h);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                _holderToModelInstance[h] = model;
            }
        }
    }

    void Reposition()
    {
        int n = _holders.Count;
        if (n <= 0) return;

        int cols;
        if (n <= 3) cols = 3;
        else if (n <= 6) cols = 3;
        else cols = Mathf.Clamp(maxCols, 1, 15);

        int rows = Mathf.CeilToInt(n / (float)cols);

        int idx = 0;
        for (int r = 0; r < rows; r++)
        {
            int remaining = n - idx;
            int countRow = Mathf.Min(cols, remaining);

            float width = (countRow - 1) * colSpacing;
            float xStart = -width * 0.5f;

            float z = zOffset - r * rowSpacing;

            for (int c = 0; c < countRow; c++)
            {
                var h = _holders[idx];
                if (h)
                {
                    float x = xStart + c * colSpacing;
                    h.localPosition = new Vector3(x, yOffset, z);
                    h.localRotation = Quaternion.identity;
                }
                idx++;
            }
        }
    }
}