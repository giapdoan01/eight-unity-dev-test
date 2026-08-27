using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public sealed class PlayerController : MonoBehaviour
{
    [SerializeField] private PlayerInputReader inputReader;
    [SerializeField] private PlayerAnimationController animationController;
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float rotationSpeed = 720f;
    [SerializeField] private float inputDeadZone = 0.1f;
    [SerializeField] private float gravity = -20f;
    [SerializeField] private LayerMask climbableLayers = ~0;
    [SerializeField] private LayerMask groundLayers = ~0;
    [SerializeField] private float climbDetectionDistance = 0.8f;
    [SerializeField] private float groundDetectionDistance = 0.5f;
    [SerializeField] private float climbSpeed = 2f;
    [SerializeField] private float climbTopOffset = 0.2f;
    [SerializeField] private float attackCenterOffset = 1.5f;
    [SerializeField] private float attackRadius = 2f;

    private CharacterController characterController;
    private PlayerStateMachine stateMachine;
    private Vector2 moveInput;
    private float verticalVelocity;
    private Vector3 climbSurfaceNormal;
    private Collider climbCollider;
    private bool controlsEnabled = true;

    public void SetControlsEnabled(bool enabled)
    {
        controlsEnabled = enabled;
    }

    public bool HasMovementInput => moveInput.sqrMagnitude > inputDeadZone * inputDeadZone;
    public bool IsAttackStateActive => animationController != null && animationController.IsAttackStateActive;
    public bool IsAttackAnimationFinished => animationController != null && animationController.IsAttackFinished;
    public bool IsAtClimbTop => climbCollider != null &&
                                 characterController.bounds.min.y >= climbCollider.bounds.max.y + climbTopOffset;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        stateMachine = new PlayerStateMachine(this);
    }

    private void Update()
    {
        moveInput = !controlsEnabled
            ? Vector2.zero
            : (inputReader == null ? Vector2.zero : Vector2.ClampMagnitude(inputReader.MoveInput, 1f));

        Vector3 movement = CalculateCameraRelativeMovement();
        if (controlsEnabled && stateMachine.CurrentActionState == ActionState.None)
        {
            TryStartClimb(movement);
        }

        if (stateMachine.CurrentActionState == ActionState.Climb)
        {
            if (!HasMovementInput)
            {
                stateMachine.StopClimb();
            }
            else if (moveInput.y > 0f && IsAtClimbTop)
            {
                stateMachine.StopClimb();
            }
            else
            {
                UpdateClimb();
            }
        }

        stateMachine.UpdateCurrentState();

        if (controlsEnabled && inputReader != null && inputReader.AttackPressed)
        {
            TryAttack();
        }

        if (controlsEnabled && stateMachine.CurrentActionState == ActionState.Attack)
        {
            CollectGemsInAttackArea();
        }

        if (stateMachine.CurrentActionState != ActionState.Climb)
        {
            Move(movement);
        }
    }

    public void TryAttack()
    {
        stateMachine.TryStartAttack();
    }

    private void CollectGemsInAttackArea()
    {
        if (GemManager.Instance == null)
        {
            return;
        }

        Vector3 attackCenter = transform.position + transform.forward * attackCenterOffset;
        GemManager.Instance.CollectGemsInArea(attackCenter, attackRadius);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Vector3 attackCenter = transform.position + transform.forward * attackCenterOffset;
        Gizmos.DrawWireSphere(attackCenter, attackRadius);
    }

    public void SetAnimationMovementSpeed(float speed)
    {
        if (animationController != null)
        {
            animationController.SetMovementSpeed(speed);
        }
    }

    public void PlayAttackAnimation()
    {
        if (animationController != null)
        {
            animationController.PlayAttack();
        }
    }

    public void PlayClimbAnimation()
    {
        if (animationController != null)
        {
            animationController.PlayClimb();
        }
    }

    public void StopClimbAnimation()
    {
        if (animationController != null)
        {
            animationController.StopClimb();
        }
    }

    public void BeginClimb(Vector3 surfaceNormal, Collider detectedCollider)
    {
        climbSurfaceNormal = surfaceNormal;
        climbCollider = detectedCollider;
        verticalVelocity = 0f;
    }

    private void Move(Vector3 movement)
    {
        if (movement.sqrMagnitude > 0f)
        {
            RotateTowards(movement);
        }

        if (characterController.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        verticalVelocity += gravity * Time.deltaTime;
        Vector3 velocity = movement * moveSpeed;
        velocity.y = verticalVelocity;
        characterController.Move(velocity * Time.deltaTime);
    }

    private void TryStartClimb(Vector3 movement)
    {
        if (movement.sqrMagnitude <= 0f)
        {
            return;
        }

        if (!characterController.isGrounded)
        {
            return;
        }

        if (!TryGetStandingSurfaceHeight(out float standingSurfaceHeight))
        {
            return;
        }

        if (!TryGetClimbCollider(movement, out RaycastHit hit))
        {
            return;
        }

        float targetSurfaceHeight = hit.collider.bounds.max.y;
        float heightDifference = targetSurfaceHeight - standingSurfaceHeight;

        if (heightDifference <= 0f)
        {
            return;
        }

        RotateTowards(movement);
        stateMachine.TryStartClimb(hit.normal, hit.collider);
    }

    private bool TryGetClimbCollider(Vector3 movement, out RaycastHit hit)
    {
        Vector3 capsuleCenter = transform.TransformPoint(characterController.center);
        float radius = characterController.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.z);
        float height = characterController.height * transform.lossyScale.y;
        float halfSegment = Mathf.Max(0f, height * 0.5f - radius);
        Vector3 capsuleBottom = capsuleCenter + Vector3.down * halfSegment;
        Vector3 capsuleTop = capsuleCenter + Vector3.up * halfSegment;

        return Physics.CapsuleCast(
            capsuleBottom,
            capsuleTop,
            radius,
            movement,
            out hit,
            climbDetectionDistance,
            climbableLayers,
            QueryTriggerInteraction.Ignore);
    }

    private bool TryGetStandingSurfaceHeight(out float standingSurfaceHeight)
    {
        Vector3 origin = characterController.bounds.min + Vector3.up * 0.05f;
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, groundDetectionDistance, groundLayers, QueryTriggerInteraction.Ignore))
        {
            standingSurfaceHeight = hit.point.y;
            return true;
        }

        standingSurfaceHeight = 0f;
        return false;
    }

    private void UpdateClimb()
    {
        Vector3 horizontalDirection = Vector3.Cross(Vector3.up, climbSurfaceNormal).normalized;
        Vector3 climbMovement = horizontalDirection * moveInput.x + Vector3.up * moveInput.y;
        if (climbMovement.sqrMagnitude > 1f)
        {
            climbMovement.Normalize();
        }

        characterController.Move(climbMovement * (climbSpeed * Time.deltaTime));
    }

    private Vector3 CalculateCameraRelativeMovement()
    {
        if (cameraTransform == null || !HasMovementInput)
        {
            return Vector3.zero;
        }

        Vector3 cameraForward = cameraTransform.forward;
        cameraForward.y = 0f;
        cameraForward.Normalize();

        Vector3 cameraRight = cameraTransform.right;
        cameraRight.y = 0f;
        cameraRight.Normalize();

        Vector3 movement = cameraForward * moveInput.y + cameraRight * moveInput.x;
        return movement.sqrMagnitude > 1f ? movement.normalized : movement;
    }

    private void RotateTowards(Vector3 movement)
    {
        Quaternion targetRotation = Quaternion.LookRotation(movement, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime);
    }
}
