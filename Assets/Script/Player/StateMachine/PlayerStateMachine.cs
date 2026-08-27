using UnityEngine;

public sealed class PlayerStateMachine
{
    private readonly PlayerController owner;
    private MovementState currentMovementState;
    private ActionState currentActionState;
    private bool attackStateStarted;

    public MovementState CurrentMovementState => currentMovementState;
    public ActionState CurrentActionState => currentActionState;

    public PlayerStateMachine(PlayerController owner)
    {
        this.owner = owner;
        currentMovementState = MovementState.Idle;
        currentActionState = ActionState.None;
        EnterMovementState();
        EnterActionState();
    }

    public void UpdateCurrentState()
    {
        UpdateMovementState();
        UpdateActionState();
    }

    public void TryStartAttack()
    {
        if (currentActionState != ActionState.None)
        {
            return;
        }

        ExitActionState();
        currentActionState = ActionState.Attack;
        attackStateStarted = false;
        EnterActionState();
    }

    public void TryStartClimb(Vector3 surfaceNormal, Collider detectedCollider)
    {
        if (currentActionState != ActionState.None)
        {
            return;
        }

        owner.BeginClimb(surfaceNormal, detectedCollider);
        currentActionState = ActionState.Climb;
        EnterActionState();
    }

    public void StopClimb()
    {
        if (currentActionState != ActionState.Climb)
        {
            return;
        }

        ExitActionState();
        currentActionState = ActionState.None;
        EnterActionState();
    }

    private void UpdateMovementState()
    {
        MovementState nextState = owner.HasMovementInput ? MovementState.Run : MovementState.Idle;
        if (nextState == currentMovementState)
        {
            return;
        }

        ExitMovementState();
        currentMovementState = nextState;
        EnterMovementState();
    }

    private void UpdateActionState()
    {
        if (currentActionState == ActionState.Climb)
        {
            return;
        }

        if (currentActionState != ActionState.Attack)
        {
            return;
        }

        if (!attackStateStarted)
        {
            attackStateStarted = owner.IsAttackStateActive;
            return;
        }

        if (owner.IsAttackAnimationFinished)
        {
            ExitActionState();
            currentActionState = ActionState.None;
            attackStateStarted = false;
            EnterActionState();
        }
    }

    private void EnterMovementState()
    {
        owner.SetAnimationMovementSpeed(currentMovementState == MovementState.Run ? 1f : 0f);
    }

    private void ExitMovementState() { }

    private void EnterActionState()
    {
        if (currentActionState == ActionState.Attack)
        {
            owner.PlayAttackAnimation();
        }
        else if (currentActionState == ActionState.Climb)
        {
            owner.PlayClimbAnimation();
        }
    }

    private void ExitActionState()
    {
        if (currentActionState == ActionState.Climb)
        {
            owner.StopClimbAnimation();
        }
    }
}

public enum MovementState
{
    Idle,
    Run
}

public enum ActionState
{
    None,
    Attack,
    Climb
}
