using UnityEngine;

public class PlayerAnimDriver : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private Animator animator;

    [Header("Animator Params (must match Animator Controller)")]
    public string runBool = "run";
    public string winTrigger = "win";
    public string dieTrigger = "die";

    [Header("State name (fallback)")]
    public string idleStateName = "Idle"; // ?úng tên state trong Animator

    void Awake()
    {
        if (!animator) animator = GetComponentInChildren<Animator>(true);
    }

    public void ToIdle(bool forcePlayState = true)
    {
        if (!animator) return;

        animator.SetBool(runBool, false);
        animator.ResetTrigger(winTrigger);
        animator.ResetTrigger(dieTrigger);

        if (forcePlayState && !string.IsNullOrEmpty(idleStateName))
            animator.Play(idleStateName, 0, 0f);
    }

    public void SetRunning(bool running)
    {
        if (!animator) return;

        // khi b?t ??u ch?y thì clear các trigger th?ng/thua
        if (running)
        {
            animator.ResetTrigger(winTrigger);
            animator.ResetTrigger(dieTrigger);
        }

        animator.SetBool(runBool, running);
    }

    // Win: loop cho t?i khi player b?m Continue (không t? thoát)
    public void PlayWinLoop()
    {
        if (!animator) return;

        animator.SetBool(runBool, false);
        animator.ResetTrigger(dieTrigger);
        animator.SetTrigger(winTrigger);
    }

    // Die: play 1 l?n r?i ??ng yên (clip Die ph?i t?t Loop Time + state Die không có transition ra)
    public void PlayDieOnce()
    {
        if (!animator) return;

        animator.SetBool(runBool, false);
        animator.ResetTrigger(winTrigger);
        animator.SetTrigger(dieTrigger);
    }
}
