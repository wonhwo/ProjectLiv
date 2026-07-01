using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class LivController2D : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float walkSpeed = 1.4f;
    [SerializeField] private float runSpeed = 2.5f;
    [SerializeField] private float sprintSpeed = 5f;
    [SerializeField] private float jumpForce = 8f;
    [SerializeField] private float impulseJumpForce = 9.5f;
    [SerializeField] private float impulseJumpSpeed = 6.5f;
    [SerializeField] private float gravity = 28f;

    [Header("Mode")]
    [SerializeField] private bool useWalkMode;
    [SerializeField] private bool useImpulseSprintJump;

    [Header("References")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float groundCheckRadius = 0.05f;

    [Header("Animation")]
    [SerializeField] private float stopInputGrace = 0.12f;
    [SerializeField] private float turnCooldown = 0.18f;
    [SerializeField] private bool lockMovementDuringTurn = true;
    [SerializeField] private float diagonalJumpInput = 0.25f;
    [SerializeField] private float hardLandDropHeight = 1.75f;
    [SerializeField] private float hardLandFallSpeed = 11f;
    [SerializeField] private float quickLandMoveMin = 0.88f;
    [SerializeField] private float sLandMoveMin = 0.76f;
    [SerializeField] private float sprintLandRollHandoff = 0.86f;
    [SerializeField] private float sLandHandoff = 0.98f;
    [SerializeField] private float airTurnMinTime = 0.08f;
    [SerializeField] private float airTurnMoveMin = 0.9f;
    [SerializeField] private float sprintTurnMoveMin = 0.9f;
    [SerializeField] private float doubleTapSprintWindow = 0.28f;

    private float horizontal;
    private float verticalVelocity;
    private bool isGrounded;
    private bool isOnGround;
    private bool isAirborne;
    private bool isSprinting;
    private bool jumpRequested;
    private bool impulseJumpActive;
    private int groundedFrames;
    private int facingSign = 1;
    private bool isTurning;
    private bool turnAnimEntered;
    private float lastMoveInputTime;
    private float turnCooldownUntil;
    private int turnTargetSign = 1;
    private int pendingTurnSign;
    private float turnRequestTime;
    private float turnStartTime;
    private bool turnFromSprint;
    private float airbornePeakY;
    private float peakFallSpeed;
    private float jumpStartTime;
    private bool wasOnGround;
    private bool landRollHandedOff;
    private bool sLandHandedOff;
    private bool awaitingImpulseLandRoll;
    private bool impulseLandSprintLocked;
    private bool heavyFallCommitted;
    private bool turnFacingApplied;
    private bool turnNeedsLoopHandoff;
    private bool doubleTapSprintActive;
    private float lastTapTimeLeft;
    private float lastTapTimeRight;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int WantsMoveHash = Animator.StringToHash("WantsMove");
    private static readonly int HasMoveInputHash = Animator.StringToHash("HasMoveInput");
    private static readonly int IsTurningHash = Animator.StringToHash("IsTurning");
    private static readonly int IsAirborneHash = Animator.StringToHash("IsAirborne");
    private static readonly int IsSprintingHash = Animator.StringToHash("IsSprinting");
    private static readonly int IsWalkingHash = Animator.StringToHash("IsWalking");
    private static readonly int YVelocityHash = Animator.StringToHash("YVelocity");
    private static readonly int JumpHash = Animator.StringToHash("Jump");
    private static readonly int ImpulseJumpHash = Animator.StringToHash("ImpulseJump");
    private static readonly int IsImpulseJumpHash = Animator.StringToHash("IsImpulseJump");
    private static readonly int IsDiagonalJumpHash = Animator.StringToHash("IsDiagonalJump");
    private static readonly int TurnLeftHash = Animator.StringToHash("TurnLeft");
    private static readonly int TurnRightHash = Animator.StringToHash("TurnRight");
    private static readonly int HardLandHash = Animator.StringToHash("HardLand");
    private static readonly int QuickLandHash = Animator.StringToHash("QuickLand");
    private static readonly int SLandRecoverHash = Animator.StringToHash("SLandRecover");
    private static readonly int AirTurnHash = Animator.StringToHash("AirTurn");
    private static readonly int LandRollSprintHash = Animator.StringToHash("Land_Roll_Sprint");
    private static readonly int SLandHash = Animator.StringToHash("SLand");
    private static readonly int SprintLoopHash = Animator.StringToHash("Sprint_Loop");

    public bool UseWalkMode
    {
        get => useWalkMode;
        set => useWalkMode = value;
    }

    public bool UseImpulseSprintJump
    {
        get => useImpulseSprintJump;
        set => useImpulseSprintJump = value;
    }

    private void Reset()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponentInChildren<Animator>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    private void Awake()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.useFullKinematicContacts = true;
            rb.interpolation = RigidbodyInterpolation2D.None;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        if (animator != null)
        {
            animator.updateMode = AnimatorUpdateMode.Normal;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        if (spriteRenderer != null)
        {
            facingSign = GetFacingSignFromRenderer();
        }
    }

    private int GetFacingSignFromRenderer()
    {
        return spriteRenderer != null && spriteRenderer.flipX ? -1 : 1;
    }

    private void ApplyFacing(int sign)
    {
        facingSign = sign < 0 ? -1 : 1;
        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = facingSign < 0;
        }
    }

    private void PrepareTurnSpriteFacing()
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = false;
        }
    }

    private void Update()
    {
        horizontal = ReadHorizontalInput();
        UpdateDoubleTapSprint();
        isSprinting = !useWalkMode && (impulseLandSprintLocked || doubleTapSprintActive || IsSprintHeld());

        if (WasJumpPressed())
        {
            jumpRequested = true;
        }

        if (WasWalkModeToggled())
        {
            useWalkMode = !useWalkMode;
            if (useWalkMode)
            {
                doubleTapSprintActive = false;
            }
        }

        UpdateFacing();

        if (isTurning)
        {
            QueueTurnInputDuringTurn();
            CompleteTurnIfFinished();
        }

        TryStartPendingTurn();

        if (animator != null)
        {
            var recoveringSLand = IsInSLandRecovery();
            var wantsMove = GetWantsMove();
            if (!recoveringSLand && IsInLandRollState() && !landRollHandedOff)
            {
                wantsMove = true;
            }

            var landMul = GetLandMoveMultiplier();
            var moveInput = GetTurnLockedHorizontal();
            var animSpeed = isTurning || IsInStationaryLandState() || recoveringSLand
                ? 0f
                : wantsMove ? Mathf.Abs(moveInput) * landMul : 0f;
            animator.SetFloat(SpeedHash, animSpeed);
            animator.SetBool(WantsMoveHash, recoveringSLand ? false : wantsMove);
            animator.SetBool(HasMoveInputHash, recoveringSLand ? false : GetAnimHasMoveInput());
            animator.SetBool(IsTurningHash, isTurning);
            animator.SetBool(IsSprintingHash, GetAnimIsSprinting());
            animator.SetBool(IsImpulseJumpHash, impulseJumpActive);
            animator.SetBool(SLandRecoverHash, recoveringSLand);
        }
    }

    private bool IsInSLandRecovery()
    {
        return awaitingImpulseLandRoll && !sLandHandedOff;
    }

    private void LateUpdate()
    {
        EnforceImpulseLandRoll();
        SyncLocomotionLoopPhaseAfterSLand();
        SyncLocomotionLoopPhaseAfterLandRoll();
        SyncLocomotionLoopPhaseAfterTurn();
    }

    private void EnforceImpulseLandRoll()
    {
        if (!IsInSLandRecovery() || animator == null || !isOnGround)
        {
            return;
        }

        if (IsAnimatorInState("SLand"))
        {
            return;
        }

        ForceSLandPlayback();
    }

    private void ForceSLandPlayback()
    {
        lastMoveInputTime = Time.time;
        impulseJumpActive = false;
        sLandHandedOff = false;
        landRollHandedOff = false;
        animator.SetBool(IsImpulseJumpHash, false);
        animator.SetBool(HardLandHash, false);
        animator.SetBool(QuickLandHash, true);
        animator.SetBool(IsAirborneHash, false);
        animator.SetBool(SLandRecoverHash, true);
        animator.SetBool(HasMoveInputHash, false);
        animator.SetBool(WantsMoveHash, false);
        animator.SetFloat(SpeedHash, 0f);
        animator.Play(SLandHash, 0, 0f);
    }

    private bool IsAnimatorInState(string stateName)
    {
        if (animator == null)
        {
            return false;
        }

        if (animator.GetCurrentAnimatorStateInfo(0).IsName(stateName))
        {
            return true;
        }

        return animator.IsInTransition(0)
            && animator.GetNextAnimatorStateInfo(0).IsName(stateName);
    }

    private bool GetWantsMove()
    {
        if (isTurning)
        {
            return HasMoveIntent();
        }

        if (Mathf.Abs(horizontal) > 0.01f)
        {
            return true;
        }

        return Time.time - lastMoveInputTime < stopInputGrace;
    }

    private void UpdateFacing()
    {
        if (spriteRenderer == null)
        {
            return;
        }

        if (Mathf.Abs(horizontal) > 0.01f)
        {
            lastMoveInputTime = Time.time;
        }

        if (isTurning || Mathf.Abs(horizontal) < 0.01f)
        {
            return;
        }

        var inputSign = horizontal < 0f ? -1 : 1;
        if (TryHandleAirTurn(inputSign))
        {
            return;
        }

        if (inputSign == facingSign)
        {
            pendingTurnSign = 0;
            ApplyFacing(facingSign);
            return;
        }

        if (ShouldQueueTurn(inputSign))
        {
            pendingTurnSign = inputSign;
            return;
        }

        if (pendingTurnSign != 0 && TryStartTurn(pendingTurnSign))
        {
            pendingTurnSign = 0;
            return;
        }

        if (useWalkMode)
        {
            if (isGrounded && TryStartTurn(inputSign))
            {
                pendingTurnSign = 0;
                return;
            }

            if (inputSign != facingSign)
            {
                pendingTurnSign = inputSign;
                return;
            }

            ApplyFacing(inputSign);
            return;
        }

        if (isGrounded && TryStartTurn(inputSign))
        {
            pendingTurnSign = 0;
            return;
        }

        if (inputSign != facingSign)
        {
            pendingTurnSign = inputSign;
            return;
        }

        ApplyFacing(inputSign);
    }

    private bool TryHandleAirTurn(int inputSign)
    {
        if (isGrounded || animator == null)
        {
            return false;
        }

        if (inputSign == facingSign)
        {
            return false;
        }

        var state = animator.GetCurrentAnimatorStateInfo(0);
        var inDiagonalJump = state.IsName("Jump_Diagonal");
        var inAirTurn = state.IsName("Air_Turn");
        var inFall = state.IsName("Fall");

        if (!inDiagonalJump && !inAirTurn && !inFall)
        {
            return false;
        }

        pendingTurnSign = 0;
        ApplyFacing(inputSign);

        if (inDiagonalJump && Time.time - jumpStartTime >= airTurnMinTime)
        {
            animator.SetTrigger(AirTurnHash);
        }

        return true;
    }

    private bool ShouldQueueTurn(int inputSign)
    {
        if (animator == null || inputSign == facingSign)
        {
            return false;
        }

        if (!isGrounded || isAirborne)
        {
            return true;
        }

        var state = animator.GetCurrentAnimatorStateInfo(0);
        return state.IsName("Land")
            || state.IsName("Land_Hard")
            || state.IsName("SLand")
            || state.IsName("Land_Roll_Sprint")
            || state.IsName("Land_Roll_Run")
            || state.IsName("Land_Roll_Walk")
            || state.IsName("Jump")
            || state.IsName("Jump_Diagonal")
            || state.IsName("Fall");
    }

    private bool IsInLocomotionState()
    {
        return useWalkMode ? IsInWalkLocomotionState() : IsInRunLocomotionState();
    }

    private bool IsInIdleState()
    {
        if (animator == null)
        {
            return false;
        }

        if (animator.IsInTransition(0))
        {
            var next = animator.GetNextAnimatorStateInfo(0);
            if (next.IsName("Idle"))
            {
                return true;
            }
        }

        var state = animator.GetCurrentAnimatorStateInfo(0);
        return state.IsName("Idle");
    }

    private bool TryStartTurn(int inputSign)
    {
        if (animator == null)
        {
            return false;
        }

        var canTurn = IsInLocomotionState() || IsInIdleState()
            || (isSprinting && IsInSprintLandRollState());
        if (!canTurn)
        {
            return false;
        }

        if (Time.time < turnCooldownUntil)
        {
            return false;
        }

        turnTargetSign = inputSign;

        if (facingSign > 0 && inputSign < 0)
        {
            PrepareTurnSpriteFacing();
            animator.SetTrigger(TurnLeftHash);
        }
        else if (facingSign < 0 && inputSign > 0)
        {
            PrepareTurnSpriteFacing();
            animator.SetTrigger(TurnRightHash);
        }
        else
        {
            return false;
        }

        isTurning = true;
        turnAnimEntered = false;
        turnFacingApplied = false;
        turnNeedsLoopHandoff = false;
        turnFromSprint = !useWalkMode && isSprinting;
        turnStartTime = Time.time;
        turnRequestTime = Time.time;
        turnCooldownUntil = Time.time + turnCooldown;
        return true;
    }

    private void QueueTurnInputDuringTurn()
    {
        if (Mathf.Abs(horizontal) < 0.01f)
        {
            return;
        }

        var inputSign = horizontal < 0f ? -1 : 1;
        if (inputSign != turnTargetSign)
        {
            pendingTurnSign = inputSign;
        }
    }

    private void TryStartPendingTurn()
    {
        if (isTurning || pendingTurnSign == 0)
        {
            return;
        }

        if (TryStartTurn(pendingTurnSign))
        {
            pendingTurnSign = 0;
        }
    }

    private bool IsInWalkLocomotionState()
    {
        if (animator == null)
        {
            return false;
        }

        if (animator.IsInTransition(0))
        {
            var next = animator.GetNextAnimatorStateInfo(0);
            if (next.IsName("Walk_Loop") || next.IsName("Walk_Start"))
            {
                return true;
            }
        }

        var state = animator.GetCurrentAnimatorStateInfo(0);
        return state.IsName("Walk_Loop") || state.IsName("Walk_Start")
            || (state.IsName("Walk_Stop") && HasMoveIntent());
    }

    private bool IsInRunLocomotionState()
    {
        if (animator == null)
        {
            return false;
        }

        if (animator.IsInTransition(0))
        {
            var next = animator.GetNextAnimatorStateInfo(0);
            if (next.IsName("Run_Loop") || next.IsName("Sprint_Loop")
                || next.IsName("Run_Start") || next.IsName("Sprint_Start")
                || next.IsName("Land_Roll_Sprint")
                || (next.IsName("Sprint_Stop") && HasMoveIntent()))
            {
                return true;
            }
        }

        var state = animator.GetCurrentAnimatorStateInfo(0);
        return state.IsName("Run_Loop") || state.IsName("Sprint_Loop")
            || state.IsName("Run_Start") || state.IsName("Sprint_Start")
            || state.IsName("Land_Roll_Sprint")
            || (state.IsName("Sprint_Stop") && HasMoveIntent());
    }

    private float GetTurnLockedHorizontal()
    {
        if (!lockMovementDuringTurn || !isTurning)
        {
            return horizontal;
        }

        if (turnFromSprint)
        {
            return turnTargetSign * GetSprintTurnInputMultiplier();
        }

        return 0f;
    }

    private float GetSprintTurnSpeedMultiplier()
    {
        if (!isTurning || !turnFromSprint)
        {
            return 1f;
        }

        return runSpeed / Mathf.Max(sprintSpeed, 0.01f);
    }

    private float GetSprintTurnInputMultiplier()
    {
        if (!isTurning || !turnFromSprint)
        {
            return 1f;
        }

        var t = Mathf.Clamp01((Time.time - turnStartTime) / 0.16f);
        return Mathf.Lerp(sprintTurnMoveMin, 1f, t);
    }

    private void FinishTurn(bool handoffLoop)
    {
        isTurning = false;
        turnAnimEntered = false;
        turnFacingApplied = false;
        turnFromSprint = false;
        turnNeedsLoopHandoff = handoffLoop && HasMoveInput();

        if (pendingTurnSign != 0)
        {
            turnCooldownUntil = Time.time + turnCooldown * 0.25f;
        }
    }

    private void CompleteTurnIfFinished()
    {
        if (!isTurning || animator == null)
        {
            return;
        }

        var state = animator.GetCurrentAnimatorStateInfo(0);
        var inTurnState = state.IsName("Run_TurnLeft") || state.IsName("Run_TurnRight")
            || state.IsName("Sprint_TurnLeft") || state.IsName("Sprint_TurnRight");

        if (!inTurnState)
        {
            if (turnAnimEntered && !turnFacingApplied)
            {
                ApplyFacing(turnTargetSign);
                turnFacingApplied = true;
            }

            if (turnAnimEntered || turnFacingApplied)
            {
                FinishTurn(true);
            }
            else if (Time.time - turnRequestTime > 0.2f)
            {
                FinishTurn(false);
            }

            return;
        }

        turnAnimEntered = true;

        var facingApplyTime = state.IsName("Sprint_TurnLeft") || state.IsName("Sprint_TurnRight")
            ? 0.72f
            : state.IsName("Run_TurnLeft") ? 0.78f : 0.82f;
        if (!turnFacingApplied && state.normalizedTime >= facingApplyTime)
        {
            ApplyFacing(turnTargetSign);
            turnFacingApplied = true;
        }

        if (state.normalizedTime < 0.98f)
        {
            return;
        }

        FinishTurn(true);
    }

    private void FixedUpdate()
    {
        if (rb == null)
        {
            return;
        }

        UpdateGrounded();

        if (wasOnGround && !isOnGround)
        {
            airbornePeakY = rb.position.y;
            peakFallSpeed = verticalVelocity;
        }

        wasOnGround = isOnGround;

        if (isOnGround && verticalVelocity < 0f)
        {
            verticalVelocity = 0f;
        }

        if (jumpRequested && isGrounded && !isTurning && !IsInStationaryLandState())
        {
            var useImpulse = useImpulseSprintJump && isSprinting && !useWalkMode;
            var diagonalJump = !useImpulse && Mathf.Abs(horizontal) > diagonalJumpInput;
            verticalVelocity = useImpulse ? impulseJumpForce : jumpForce;
            isAirborne = true;
            jumpStartTime = Time.time;
            pendingTurnSign = 0;
            airbornePeakY = rb.position.y;
            peakFallSpeed = 0f;
            landRollHandedOff = false;
            sLandHandedOff = false;
            awaitingImpulseLandRoll = false;
            impulseLandSprintLocked = useImpulse;
            heavyFallCommitted = false;
            impulseJumpActive = useImpulse;
            if (useImpulse)
            {
                doubleTapSprintActive = true;
            }

            if (animator != null)
            {
                animator.SetBool(HardLandHash, false);
                animator.SetBool(QuickLandHash, false);
                animator.SetBool(SLandRecoverHash, false);
                if (useImpulse)
                {
                    animator.SetTrigger(ImpulseJumpHash);
                }
                else
                {
                    animator.SetBool(IsDiagonalJumpHash, diagonalJump);
                    animator.SetTrigger(JumpHash);
                }
            }

            if (diagonalJump)
            {
                ApplyFacing(horizontal < 0f ? -1 : 1);
            }
            else if (useImpulse && Mathf.Abs(horizontal) > 0.01f)
            {
                ApplyFacing(horizontal < 0f ? -1 : 1);
            }
        }

        jumpRequested = false;

        if (!isOnGround || verticalVelocity > 0f)
        {
            if (rb.position.y > airbornePeakY)
            {
                airbornePeakY = rb.position.y;
            }

            if (verticalVelocity < peakFallSpeed)
            {
                peakFallSpeed = verticalVelocity;
            }

            UpdateHeavyFallCommitment();
        }

        if (!isOnGround)
        {
            isAirborne = true;
        }
        else if (isOnGround && verticalVelocity <= 0.05f)
        {
            if (isAirborne && animator != null)
            {
                var hardLand = heavyFallCommitted || IsHardLanding();
                if (impulseJumpActive)
                {
                    awaitingImpulseLandRoll = !hardLand;
                    CommitImpulseLanding(hardLand);
                }
                else
                {
                    animator.SetBool(HardLandHash, hardLand);
                    animator.SetBool(QuickLandHash, HasMoveIntent() && !hardLand);
                    landRollHandedOff = false;
                }

                heavyFallCommitted = false;
            }

            isAirborne = false;
            if (animator != null)
            {
                animator.SetBool(IsDiagonalJumpHash, false);
            }
        }

        if (!isOnGround)
        {
            verticalVelocity -= gravity * Time.fixedDeltaTime;
        }

        var moveSpeed = GetMoveSpeed() * GetLandMoveMultiplier() * GetAirTurnMoveMultiplier() * GetSprintTurnSpeedMultiplier();
        var moveHorizontal = IsInStationaryLandState() ? 0f : GetMovementHorizontal();
        var delta = new Vector2(moveHorizontal * moveSpeed, verticalVelocity) * Time.fixedDeltaTime;
        rb.MovePosition(rb.position + delta);
        Debug.Log($"[Liv] applied={moveSpeed:F2} base={GetMoveSpeed():F2} land={GetLandMoveMultiplier():F2} sprint={isSprinting}");

        if (animator != null)
        {
            animator.SetBool(IsAirborneHash, isAirborne);
            animator.SetBool(IsWalkingHash, useWalkMode);
            animator.SetFloat(YVelocityHash, verticalVelocity);
            ApplySLandRecoveryAnimatorParams();
        }
    }

    private void ApplySLandRecoveryAnimatorParams()
    {
        if (!IsInSLandRecovery())
        {
            return;
        }

        animator.SetBool(SLandRecoverHash, true);
        animator.SetBool(QuickLandHash, true);
        animator.SetBool(HasMoveInputHash, false);
        animator.SetBool(WantsMoveHash, false);
        animator.SetBool(IsAirborneHash, false);
        animator.SetFloat(SpeedHash, 0f);
    }

    private void CommitImpulseLanding(bool hardLand)
    {
        impulseJumpActive = false;
        animator.SetBool(IsImpulseJumpHash, false);

        if (hardLand)
        {
            awaitingImpulseLandRoll = false;
            impulseLandSprintLocked = false;
            animator.SetBool(HardLandHash, true);
            animator.SetBool(QuickLandHash, false);
            animator.SetBool(SLandRecoverHash, false);
            return;
        }

        impulseLandSprintLocked = true;
        doubleTapSprintActive = true;
        animator.SetBool(HardLandHash, false);
        animator.SetBool(QuickLandHash, true);
        landRollHandedOff = false;
        sLandHandedOff = false;
        animator.SetBool(SLandRecoverHash, true);
        animator.SetBool(HasMoveInputHash, false);
        animator.SetBool(WantsMoveHash, false);
        animator.SetBool(IsAirborneHash, false);
        animator.Play(SLandHash, 0, 0f);
    }

    private float GetMovementHorizontal()
    {
        if (impulseJumpActive && !isOnGround)
        {
            if (Mathf.Abs(horizontal) > 0.01f)
            {
                return horizontal;
            }

            return facingSign;
        }

        return GetTurnLockedHorizontal();
    }

    private float GetMoveSpeed()
    {
        if (impulseJumpActive && !isOnGround)
        {
            return impulseJumpSpeed;
        }

        if (useWalkMode)
        {
            return walkSpeed;
        }

        if (isOnGround && IsImpulseSprintLandMovement())
        {
            return sprintSpeed;
        }

        if (isSprinting)
        {
            return sprintSpeed;
        }

        return runSpeed;
    }

    private bool IsHardLanding()
    {
        var dropHeight = airbornePeakY - rb.position.y;
        if (dropHeight >= hardLandDropHeight)
        {
            return true;
        }

        return Mathf.Abs(peakFallSpeed) >= hardLandFallSpeed;
    }

    private void UpdateHeavyFallCommitment()
    {
        if (heavyFallCommitted || isOnGround)
        {
            return;
        }

        var dropFromPeak = airbornePeakY - rb.position.y;
        if (dropFromPeak < hardLandDropHeight && Mathf.Abs(verticalVelocity) < hardLandFallSpeed)
        {
            return;
        }

        heavyFallCommitted = true;
        impulseJumpActive = false;
        if (animator == null)
        {
            return;
        }

        animator.SetBool(HardLandHash, true);
        animator.SetBool(IsDiagonalJumpHash, false);
    }

    private float GetLandMoveMultiplier()
    {
        if (animator == null || !isOnGround)
        {
            return 1f;
        }

        var state = animator.GetCurrentAnimatorStateInfo(0);
        if (state.IsName("Land_Roll_Sprint"))
        {
            return 1f;
        }

        if (state.IsName("SLand"))
        {
            var landProgress = Mathf.Clamp01(state.normalizedTime / sLandHandoff);
            return Mathf.Lerp(sLandMoveMin, 1f, landProgress);
        }

        if (state.IsName("Land_Roll_Run") || state.IsName("Land_Roll_Walk"))
        {
            return Mathf.Lerp(quickLandMoveMin, 1f, state.normalizedTime);
        }

        return 1f;
    }

    private bool IsInStationaryLandState()
    {
        if (animator == null || !isOnGround)
        {
            return false;
        }

        var state = animator.GetCurrentAnimatorStateInfo(0);
        return state.IsName("Land") || state.IsName("Land_Hard");
    }

    private float GetAirTurnMoveMultiplier()
    {
        if (animator == null || isOnGround)
        {
            return 1f;
        }

        var state = animator.GetCurrentAnimatorStateInfo(0);
        if (!state.IsName("Air_Turn"))
        {
            return 1f;
        }

        return Mathf.Lerp(airTurnMoveMin, 1f, state.normalizedTime);
    }

    private bool IsInLandRollState()
    {
        if (animator == null)
        {
            return false;
        }

        return IsAnimatorInState("Land_Roll_Sprint")
            || IsAnimatorInState("Land_Roll_Run")
            || IsAnimatorInState("Land_Roll_Walk");
    }

    private bool IsInSprintLandRollState()
    {
        if (animator == null)
        {
            return false;
        }

        return animator.GetCurrentAnimatorStateInfo(0).IsName("Land_Roll_Sprint");
    }

    private void SyncLocomotionLoopPhaseAfterSLand()
    {
        if (animator == null || sLandHandedOff || isTurning || !IsAnimatorInState("SLand"))
        {
            return;
        }

        var state = animator.GetCurrentAnimatorStateInfo(0);
        if (state.normalizedTime < sLandHandoff)
        {
            return;
        }

        animator.Play(SprintLoopHash, 0, 3f / 8f);
        sLandHandedOff = true;
        awaitingImpulseLandRoll = false;
        impulseLandSprintLocked = false;
        animator.SetBool(QuickLandHash, false);
        animator.SetBool(SLandRecoverHash, false);

        lastMoveInputTime = Time.time;
        if (!useWalkMode)
        {
            doubleTapSprintActive = true;
        }

        var wantsMove = HasMoveIntent();
        var sprinting = !useWalkMode;
        animator.SetBool(WantsMoveHash, wantsMove);
        animator.SetBool(HasMoveInputHash, HasMoveInput());
        animator.SetBool(IsSprintingHash, sprinting);
        animator.SetFloat(SpeedHash, wantsMove ? Mathf.Abs(horizontal) : 0f);
    }

    private bool IsImpulseSprintLandMovement()
    {
        return impulseLandSprintLocked || awaitingImpulseLandRoll || IsAnimatorInState("SLand");
    }

    private void SyncLocomotionLoopPhaseAfterLandRoll()
    {
        if (animator == null || landRollHandedOff || isTurning || IsInSLandRecovery())
        {
            return;
        }

        var state = animator.GetCurrentAnimatorStateInfo(0);
        if (!state.IsName("Land_Roll_Sprint")
            && !state.IsName("Land_Roll_Run")
            && !state.IsName("Land_Roll_Walk"))
        {
            return;
        }

        var handoffThreshold = state.IsName("Land_Roll_Sprint") ? sprintLandRollHandoff : 0.99f;
        if (state.normalizedTime < handoffThreshold)
        {
            return;
        }

        if (state.IsName("Land_Roll_Run"))
        {
            animator.Play("Run_Loop", 0, 2f / 8f);
        }
        else if (state.IsName("Land_Roll_Sprint"))
        {
            animator.Play(SprintLoopHash, 0, 3f / 8f);
            awaitingImpulseLandRoll = false;
        }
        else if (state.IsName("Land_Roll_Walk"))
        {
            animator.Play("Walk_Loop", 0, 2f / 18f);
        }

        landRollHandedOff = true;
        animator.SetBool(QuickLandHash, false);
    }

    private void SyncLocomotionLoopPhaseAfterTurn()
    {
        if (animator == null || !turnNeedsLoopHandoff)
        {
            return;
        }

        var state = animator.GetCurrentAnimatorStateInfo(0);
        if (state.IsName("Run_Loop"))
        {
            animator.Play("Run_Loop", 0, 2f / 8f);
            turnNeedsLoopHandoff = false;
        }
        else if (state.IsName("Sprint_Loop"))
        {
            animator.Play("Sprint_Loop", 0, 3f / 8f);
            turnNeedsLoopHandoff = false;
        }
        else if (state.IsName("Walk_Loop"))
        {
            animator.Play("Walk_Loop", 0, 2f / 18f);
            turnNeedsLoopHandoff = false;
        }
    }

    private bool HasMoveIntent()
    {
        if (Mathf.Abs(horizontal) > 0.01f)
        {
            return true;
        }

        return Time.time - lastMoveInputTime < stopInputGrace;
    }

    private bool HasMoveInput()
    {
        return Mathf.Abs(horizontal) > 0.01f;
    }

    private bool GetAnimHasMoveInput()
    {
        if (IsInSLandRecovery())
        {
            return false;
        }

        if (isTurning && turnFromSprint)
        {
            return true;
        }

        return HasMoveInput();
    }

    private bool GetAnimIsSprinting()
    {
        if (useWalkMode)
        {
            return false;
        }

        if (impulseLandSprintLocked)
        {
            return true;
        }

        if (isTurning)
        {
            return turnFromSprint;
        }

        return isSprinting;
    }

    private void UpdateGrounded()
    {
        isOnGround = groundCheck != null
            && Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);

        if (isOnGround)
        {
            groundedFrames = 3;
        }
        else if (groundedFrames > 0)
        {
            groundedFrames--;
        }

        isGrounded = groundedFrames > 0;
    }

    private static float ReadHorizontalInput()
    {
        float value = 0f;

        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
            {
                value -= 1f;
            }

            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
            {
                value += 1f;
            }
        }

        var gamepad = Gamepad.current;
        if (gamepad != null)
        {
            var stickX = gamepad.leftStick.ReadValue().x;
            if (Mathf.Abs(stickX) > 0.15f)
            {
                value = stickX;
            }
        }

        return Mathf.Clamp(value, -1f, 1f);
    }

    private void UpdateDoubleTapSprint()
    {
        if (useWalkMode)
        {
            doubleTapSprintActive = false;
            return;
        }

        if (impulseLandSprintLocked)
        {
            doubleTapSprintActive = true;
            return;
        }

        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame)
            {
                if (Time.time - lastTapTimeLeft <= doubleTapSprintWindow)
                {
                    doubleTapSprintActive = true;
                }

                lastTapTimeLeft = Time.time;
            }

            if (keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame)
            {
                if (Time.time - lastTapTimeRight <= doubleTapSprintWindow)
                {
                    doubleTapSprintActive = true;
                }

                lastTapTimeRight = Time.time;
            }
        }

        if (!HasMoveIntent())
        {
            doubleTapSprintActive = false;
        }
    }

    private static bool IsSprintHeld()
    {
        var gamepad = Gamepad.current;
        return gamepad != null && gamepad.leftStickButton.isPressed;
    }

    private static bool WasWalkModeToggled()
    {
        var keyboard = Keyboard.current;
        return keyboard != null
            && (keyboard.leftCtrlKey.wasPressedThisFrame || keyboard.rightCtrlKey.wasPressedThisFrame);
    }

    private static bool WasJumpPressed()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame))
        {
            return true;
        }

        var gamepad = Gamepad.current;
        return gamepad != null && gamepad.buttonSouth.wasPressedThisFrame;
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null)
        {
            return;
        }

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
}
