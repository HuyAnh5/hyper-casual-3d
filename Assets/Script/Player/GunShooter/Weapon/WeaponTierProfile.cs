using System;
using UnityEngine;
using Sirenix.OdinInspector;

[Serializable]
public class WeaponTierProfile
{
    [HorizontalGroup("Row", 60)]
    [HideLabel, PreviewField(60, ObjectFieldAlignment.Left)]
    public GameObject modelPrefab;

    [VerticalGroup("Row/Info")]
    [LabelText("Power")] public int power = 1;

    [VerticalGroup("Row/Info")]
    [LabelText("Name")] public string displayName = "Weapon";

    [VerticalGroup("Row/Info")]
    [LabelText("Damage/Shot"), MinValue(0)]
    public int damage = 1;

    [VerticalGroup("Row/Info")]
    [LabelText("Shots/Sec"), MinValue(0.1f), MaxValue(5f)]
    public float shotsPerSecond = 1f;

    [VerticalGroup("Row/Info")]
    [LabelText("Bullet Speed"), MinValue(0)]
    public float bulletSpeed = 18f;

    [VerticalGroup("Row/Info")]
    [LabelText("Pool Item Name")]
    public string poolItemName = "Bullet";

    public float Dps => damage * shotsPerSecond;
}