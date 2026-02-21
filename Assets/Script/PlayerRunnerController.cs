using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerRunnerController : MonoBehaviour
{
    [Header("Control Target (optional)")]
    [Tooltip("Nếu để trống thì điều khiển chính GameObject này. Nếu set thì điều khiển Transform khác (ví dụ CrowdRig).")]
    public Transform controlledTransform;

    [Tooltip("Nếu có Rigidbody thì sẽ dùng MovePosition để collision đúng (không xuyên tường).")]
    public bool useRigidbodyIfAvailable = true;

    [Header("Horizontal Control (X)")]
    public float maxX = 4.5f;
    public float followSpeed = 20f;
    public bool requireHold = true;

    [Header("Forward Move (Z)")]
    public bool moveForward = false;     // map chạy về phía player => để FALSE
    public float forwardSpeed = 6f;

    [Header("Start Position")]
    public bool resetOnStart = false;
    public Vector3 startPosition;

    [Header("Lock Axis")]
    public bool lockY = false;

    float _fixedY;
    float _targetX;

    Rigidbody _rb;

    Transform T => controlledTransform ? controlledTransform : transform;

    void Awake()
    {
        _rb = (controlledTransform ? controlledTransform.GetComponent<Rigidbody>() : GetComponent<Rigidbody>());
    }

    void Start()
    {
        if (resetOnStart)
        {
            if (useRigidbodyIfAvailable && _rb) _rb.position = startPosition;
            else T.position = startPosition;
        }

        SnapTargetToCurrent();
    }

    /// <summary>
    /// GameManager đang gọi hàm này khi Reset/Retry để tránh "giật" target.
    /// </summary>
    public void SnapTargetToCurrent()
    {
        Vector3 p = GetCurrentPos();
        _targetX = p.x;
        if (lockY) _fixedY = p.y;
    }

    void Update()
    {
        // đọc input ở Update cho mượt
        var pointer = Pointer.current;
        if (pointer != null)
        {
            bool pressed = pointer.press.isPressed;
            if (!requireHold || pressed)
            {
                float screenX = pointer.position.ReadValue().x;
                float t = (screenX / Screen.width) * 2f - 1f; // -1..+1
                _targetX = Mathf.Clamp(t * maxX, -maxX, maxX);
            }
        }
    }

    void FixedUpdate()
    {
        // di chuyển bằng physics (MovePosition) nếu có RB -> không xuyên tường
        Vector3 p = GetCurrentPos();
        float dt = Time.fixedDeltaTime;

        if (moveForward)
            p.z += forwardSpeed * dt;

        p.x = Mathf.Lerp(p.x, _targetX, 1f - Mathf.Exp(-followSpeed * dt));

        if (lockY)
            p.y = _fixedY;

        ApplyPos(p);
    }

    Vector3 GetCurrentPos()
    {
        if (useRigidbodyIfAvailable && _rb) return _rb.position;
        return T.position;
    }

    void ApplyPos(Vector3 p)
    {
        if (useRigidbodyIfAvailable && _rb) _rb.MovePosition(p);
        else T.position = p;
    }
}
