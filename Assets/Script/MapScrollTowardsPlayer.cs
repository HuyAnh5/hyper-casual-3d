using UnityEngine;

public class MapScrollTowardsPlayer : MonoBehaviour
{
    public float speed = 6f;

    void Update()
    {
        if (!GameManager.GameplayRunning) return; // <— quan trọng

        var p = transform.position;
        p.z -= speed * Time.deltaTime;
        transform.position = p;
    }
}
