using UnityEngine;

[DisallowMultipleComponent]
public class PlayerScaleByScore : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("Kéo Player root vào đây.")]
    public Transform playerRoot;

    [Header("Score Source (auto nếu để trống)")]
    public PlayerScoreController scoreController;

    [Header("Scale From Score (giống file cũ)")]
    public bool scaleWithScore = true;

    public float baseScale = 0.6f;
    public float scalePerSqrt = 0.22f;
    public float maxScale = 4.0f;
    public float zStretch = 1.15f;

    Vector3 _startLocalScale;

    void Awake()
    {
        if (!playerRoot)
        {
            Debug.LogWarning("PlayerScaleByScore: Chưa gán playerRoot.");
            return;
        }

        if (!scoreController)
            scoreController = playerRoot.GetComponent<PlayerScoreController>();

        _startLocalScale = playerRoot.localScale;
    }

    void Update()
    {
        if (!scaleWithScore) return;
        if (!playerRoot || !scoreController) return;

        int score = scoreController.Score;

        float s = baseScale + scalePerSqrt * Mathf.Sqrt(Mathf.Max(0, score) + 1);
        s = Mathf.Clamp(s, 0.2f, maxScale);

        playerRoot.localScale = new Vector3(s, s, s * zStretch);
    }
}