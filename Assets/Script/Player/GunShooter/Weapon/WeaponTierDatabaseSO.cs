using System.Collections.Generic;
using UnityEngine;
using Sirenix.OdinInspector;

[CreateAssetMenu(menuName = "Game/Weapons/Weapon Tier Database", fileName = "WeaponTierDatabase")]
public class WeaponTierDatabaseSO : ScriptableObject
{
    [Title("Weapon Tier Database (Power 1..30)")]
    [InfoBox("Mỗi Power tương ứng 1 vũ khí. Shots/Sec bị clamp <= 5 để đảm bảo performance.")]
    [TableList(AlwaysExpanded = true, DrawScrollView = true)]
    public List<WeaponTierProfile> tiers = new List<WeaponTierProfile>(30);

    [Button(ButtonSizes.Large)]
    void AutoFillPower_1_to_30()
    {
        if (tiers == null) tiers = new List<WeaponTierProfile>();
        tiers.Clear();
        for (int p = 1; p <= 30; p++)
        {
            tiers.Add(new WeaponTierProfile
            {
                power = p,
                displayName = $"Weapon {p}",
                damage = 1,
                shotsPerSecond = 1f,
                bulletSpeed = 18f,
                poolItemName = "Bullet",
                modelPrefab = null
            });
        }
    }

    public WeaponTierProfile GetByPower(int power)
    {
        if (tiers == null || tiers.Count == 0) return null;

        // power clamp theo dữ liệu đang có
        int p = Mathf.Clamp(power, 1, 30);

        // tìm đúng entry power
        for (int i = 0; i < tiers.Count; i++)
        {
            if (tiers[i] != null && tiers[i].power == p)
                return tiers[i];
        }

        // fallback: nếu list được fill theo index 1..30 thì lấy index
        int idx = Mathf.Clamp(p - 1, 0, tiers.Count - 1);
        return tiers[idx];
    }
}