using UnityEngine;

public class LevelLoader : MonoBehaviour
{
    [Header("Spawn Parent (optional)")]
    public Transform levelParent;

    [Header("Resources Folder: Resources/Levels/")]
    public string resourcesFolder = "Levels";

    [Header("If next level missing, loop to LV_1")]
    public bool loopToFirstIfMissing = true;

    GameObject _currentLevel;

    public int CurrentLevelIndex { get; private set; } = 1;

    public bool LoadLevel(int levelIndex)
    {
        levelIndex = Mathf.Max(1, levelIndex);

        // Try load prefab first (DON'T change CurrentLevelIndex yet)
        string prefabName = $"LV_{levelIndex}";
        string path = $"{resourcesFolder}/{prefabName}";
        var prefab = Resources.Load<GameObject>(path);

        if (!prefab)
        {
            if (loopToFirstIfMissing && levelIndex != 1)
            {
                return LoadLevel(1);
            }

            Debug.LogError($"[LevelLoader] Missing: Resources/{path}.prefab");
            return false;
        }

        if (levelParent)
        {
            levelParent.position = Vector3.zero;
            levelParent.rotation = Quaternion.identity;
            levelParent.localScale = Vector3.one;
        }

        // Now it's safe to destroy old and instantiate new
        if (_currentLevel) Destroy(_currentLevel);

        _currentLevel = Instantiate(prefab, levelParent ? levelParent : transform);
        _currentLevel.name = prefabName;

        CurrentLevelIndex = levelIndex;
        return true;
    }

    public bool LoadNextLevel()
    {
        return LoadLevel(CurrentLevelIndex + 1);

    }
}
