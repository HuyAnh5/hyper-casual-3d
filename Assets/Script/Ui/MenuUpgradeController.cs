using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class MenuUpgradeController : MonoBehaviour
{
    [Header("UI - Text")]
    public TMP_Text moneyText;
    public TMP_Text tokenText;

    public TMP_Text powerValueText;
    public TMP_Text countValueText;
    public TMP_Text incomeValueText;

    [Header("UI - Sliders")]
    public Slider powerSlider;   // min=1 max=30 wholeNumbers=true
    public Slider countSlider;   // min=1 max=maxCount wholeNumbers=true
    public Slider incomeSlider;  // min=1 max=?? wholeNumbers=true

    [Header("Preview")]
    public MenuGunPreviewRig previewRig;

    [Header("Start")]
    public string gameSceneName = "Game";

    // Allocation (reset to 1 when entering menu)
    int allocPower = 1;
    int allocCount = 1;
    int allocIncome = 1;

    // Token pool
    int TokenTotal => MetaProgressionSave.TokenTotal;

    void Start()
    {
        MetaProgressionSave.EnsureInit();

        ResetAllocationToOne();
        SetupSlidersFromAllocation();
        RefreshUI();
        RefreshPreview();
        HookSliderEvents();
    }

    void OnEnable()
    {
        // m?i l?n quay l?i menu c?ng reset allocation v? 1
        // (n?u b?n dùng load scene menu m?i l?n, Start() ?ã ??)
    }

    void HookSliderEvents()
    {
        if (powerSlider) powerSlider.onValueChanged.AddListener(_ => OnPowerSliderChanged());
        if (countSlider) countSlider.onValueChanged.AddListener(_ => OnCountSliderChanged());
        if (incomeSlider) incomeSlider.onValueChanged.AddListener(_ => OnIncomeSliderChanged());
    }

    void ResetAllocationToOne()
    {
        allocPower = 1;
        allocCount = 1;
        allocIncome = 1;
    }

    void SetupSlidersFromAllocation()
    {
        if (powerSlider)
        {
            powerSlider.minValue = 1;
            powerSlider.maxValue = 30;
            powerSlider.wholeNumbers = true;
            powerSlider.SetValueWithoutNotify(allocPower);
        }

        if (countSlider)
        {
            // l?y maxCount t? PlayerScoreController n?u b?n mu?n set ? menu:
            // ? ?ây b?n t? set max trong inspector ho?c hard 15.
            // N?u mu?n ?úng theo PlayerScoreController.maxCount, cách s?ch là b?n l?u maxCount vào m?t constant/meta config.
            countSlider.wholeNumbers = true;
            if (countSlider.minValue < 1) countSlider.minValue = 1;
            countSlider.SetValueWithoutNotify(allocCount);
        }

        if (incomeSlider)
        {
            incomeSlider.wholeNumbers = true;
            if (incomeSlider.minValue < 1) incomeSlider.minValue = 1;
            incomeSlider.SetValueWithoutNotify(allocIncome);
        }
    }

    int TokensSpentIf(int p, int c, int i)
    {
        return (Mathf.Max(1, p) - 1) + (Mathf.Max(1, c) - 1) + (Mathf.Max(1, i) - 1);
    }

    int TokensLeft()
    {
        int spent = TokensSpentIf(allocPower, allocCount, allocIncome);
        return Mathf.Max(0, TokenTotal - spent);
    }

    int ClampAllocValue(int desired, int currentOtherA, int currentOtherB)
    {
        // desired >=1
        desired = Mathf.Max(1, desired);

        // token remaining for this stat:
        int spentOthers = (Mathf.Max(1, currentOtherA) - 1) + (Mathf.Max(1, currentOtherB) - 1);
        int maxThis = 1 + Mathf.Max(0, TokenTotal - spentOthers);

        return Mathf.Min(desired, maxThis);
    }

    public void OnPowerSliderChanged()
    {
        if (!powerSlider) return;

        int desired = Mathf.RoundToInt(powerSlider.value);
        desired = ClampAllocValue(desired, allocCount, allocIncome);

        allocPower = desired;
        powerSlider.SetValueWithoutNotify(allocPower);

        RefreshUI();
        RefreshPreview();
    }

    public void OnCountSliderChanged()
    {
        if (!countSlider) return;

        int desired = Mathf.RoundToInt(countSlider.value);
        desired = ClampAllocValue(desired, allocPower, allocIncome);

        allocCount = desired;
        countSlider.SetValueWithoutNotify(allocCount);

        RefreshUI();
        RefreshPreview();
    }

    public void OnIncomeSliderChanged()
    {
        if (!incomeSlider) return;

        int desired = Mathf.RoundToInt(incomeSlider.value);
        desired = ClampAllocValue(desired, allocPower, allocCount);

        allocIncome = desired;
        incomeSlider.SetValueWithoutNotify(allocIncome);

        RefreshUI();
    }

    void RefreshUI()
    {
        if (moneyText) moneyText.text = $"${MetaProgressionSave.Money:n0}";
        if (tokenText) tokenText.text = $"YOU HAVE {TokensLeft()} ?";

        if (powerValueText) powerValueText.text = allocPower.ToString();
        if (countValueText) countValueText.text = allocCount.ToString();
        if (incomeValueText) incomeValueText.text = allocIncome.ToString();
    }

    void RefreshPreview()
    {
        if (!previewRig) return;
        previewRig.SetPower(allocPower);
        previewRig.SetCount(allocCount);
    }

    // Hook nút START
    public void OnStartPressed()
    {
        // set allocation vào runtime static ?? game scene ??c
        RunStartConfig.Power = allocPower;
        RunStartConfig.Count = allocCount;
        RunStartConfig.Income = allocIncome;

        SceneManager.LoadScene(gameSceneName);
    }
}