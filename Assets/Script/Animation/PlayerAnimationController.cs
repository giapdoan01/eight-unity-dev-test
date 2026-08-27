using UnityEngine;

public sealed class PlayerAnimationController : MonoBehaviour
{
    private static readonly int SpeedParameter = Animator.StringToHash("Speed");
    private static readonly int AttackParameter = Animator.StringToHash("Attack");
    private static readonly int ClimbParameter = Animator.StringToHash("Climb");

    [SerializeField] private Animator animator;
    [SerializeField] private string attackStateName = "Attack";
    [SerializeField] private string locomotionStateName = "Locomotion";

    public bool IsAttackFinished
    {
        get
        {
            if (animator == null)
            {
                return false;
            }

            AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
            return !stateInfo.IsName(attackStateName) || stateInfo.normalizedTime >= 1f;
        }
    }

    public bool IsAttackStateActive
    {
        get
        {
            return animator != null && !animator.IsInTransition(0)
                && animator.GetCurrentAnimatorStateInfo(0).IsName(attackStateName);
        }
    }

    private void Reset()
    {
        animator = GetComponentInChildren<Animator>();
    }

    public void SetMovementSpeed(float normalizedSpeed)
    {
        if (animator != null)
        {
            animator.SetFloat(SpeedParameter, normalizedSpeed);
        }
    }

    public void PlayAttack()
    {
        if (animator != null)
        {
            animator.SetTrigger(AttackParameter);
        }
    }

    public void PlayClimb()
    {
        if (animator != null)
        {
            animator.SetTrigger(ClimbParameter);
        }
    }

    public void StopClimb()
    {
        if (animator != null)
        {
            animator.CrossFadeInFixedTime(locomotionStateName, 0.1f);
        }
    }
}
