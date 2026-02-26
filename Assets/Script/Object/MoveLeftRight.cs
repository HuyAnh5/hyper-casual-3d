using UnityEngine;
using DG.Tweening;

public class MoveLeftRight : MonoBehaviour
{
    public float moveDistance = 3f;
    public float duration = 1f;

    private Vector3 _startPos;

    void Start()
    {
        _startPos = transform.position;

        transform.DOMoveX(_startPos.x + moveDistance, duration)
            .SetEase(Ease.Linear)
            .SetLoops(-1, LoopType.Yoyo);
    }
}