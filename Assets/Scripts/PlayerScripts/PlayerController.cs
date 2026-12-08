using System;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.VectorGraphics;

// Snapshot of the dash gate, so Coilback can record and restore it
public struct DashState
{
    public bool Spent;              // dashed since last touching the ground
    public float CooldownRemaining; // seconds until another dash is allowed
}

public class PlayerController : MonoBehaviour
{
    private Vector2 _moveInput;
    private bool _isGrounded;
    private Vector3 _groundNormal;
    private float _lastLeaveGroundTime;
    private float _bufferTimer;

    // Dash state
    private bool _dashQueued;
    private bool _dashSpent;        // dashed since last touching the ground
    private float _dashCooldown;    // seconds left before another dash is allowed
    private float _dashEndTime;

    // Landing detection
    private bool _wasGrounded = true;
    private float _lastAirVerticalVelocity;

    public event Action<Vector3> Dashed;

    // Fires on the tick the player touches ground after being airborne. Passes downward impact speed (m/s, positive)
    public event Action<float> Landed;

    [Header("Player References")]
    [SerializeField] private CinemachineCamera playerCamera;
    [SerializeField] private Rigidbody rb;
    [SerializeField] private MovementSettings movement;
    [SerializeField] private CapsuleCollider playerCapsuleCollider;
    [SerializeField] private CoilbackRewind coilback;

    [Header("Movement Inputs")]
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private InputActionReference jumpAction;
    [SerializeField] private InputActionReference dashAction;

    void Start()
    {
        // lock cursor to the middle of the screen (lock mode = locked caused cursor to not be visible as well)
        Cursor.lockState = CursorLockMode.Locked;
    }
    void Update()
    {
        _moveInput = moveAction.action.ReadValue<Vector2>();

        if (jumpAction.action.IsPressed() && !coilback.IsRewinding)
        {
            _bufferTimer = movement.JumpBufferTime;
        }

        if (dashAction.action.WasPressedThisFrame() && !coilback.IsRewinding)
        {
            _dashQueued = true;
        }
    }

    void FixedUpdate()
    {
        // If the Coilback rewind is happening, input actions in FixedUpdate don't happen
        if (coilback.IsRewinding)
        {
            // Don't treat the end of a rewind as a landing
            _wasGrounded = true;
            _lastAirVerticalVelocity = 0f;
            return;
        }

        CheckGround();
        CheckLanding();
        UpdateDashAvailability();

        Vector3 wishDirection = GetWishDirection(_moveInput);
        Vector3 currentVelocity = rb.linearVelocity;
        Vector3 currentHorizontal = new Vector3(currentVelocity.x, 0f, currentVelocity.z);
        Vector3 targetHorizontal = wishDirection * movement.WalkGroundSpeed;

        // Jumping
        bool jumped = TryJump();
        if (jumped)
        {
            _lastLeaveGroundTime = Time.time;
            // Jumping ends any active dash (gravity comes back immediately)
            _dashEndTime = Time.time;
        }

        // Dashing
        bool dashed = TryConsumeDash();
        if (dashed)
            _dashEndTime = Time.time + movement.DashDuration;

        bool dashing = Time.time < _dashEndTime;

        // While dashing (and DashLocksMovement is on), keep the dash velocity instead of steering toward walk speed
        bool skipHorizontal = dashed || (dashing && movement.DashLocksMovement);

        // Calculate horizontal and vertical velocity with the methods
        Vector3 newHorizontal = skipHorizontal
            ? currentHorizontal
            : CalculateHorizontalVelocity(wishDirection, currentHorizontal, targetHorizontal);
        float newVertical = CalculateVerticalVelocity(currentVelocity.y, currentHorizontal, jumped, dashing);

        if (dashed)
        {
            Vector3 full = new Vector3(newHorizontal.x, newVertical, newHorizontal.z);

            if (movement.DashCancelsFall && full.y < 0)
                full.y = 0;

            Vector3 dashDirection = GetDashDirection(_moveInput);

            Dashed?.Invoke(dashDirection);

            full = ApplyDash(full, dashDirection);

            newHorizontal = new Vector3(full.x, 0f, full.z);
            newVertical = full.y;

            // An upward dash leaves the ground, so ignore ground briefly like a jump
            if (newVertical > 0)
                _lastLeaveGroundTime = Time.time;
        }

        // Remember the last airborne vertical velocity we applied (the solver zeroes it on contact, so rb can't be trusted on landing)
        if (!_isGrounded)
            _lastAirVerticalVelocity = newVertical;

        // Apply velocities to player
        rb.linearVelocity = new Vector3(newHorizontal.x, newVertical, newHorizontal.z);
    }

    private void CheckLanding()
    {
        if (_isGrounded && !_wasGrounded)
            Landed?.Invoke(Mathf.Max(0f, -_lastAirVerticalVelocity));

        _wasGrounded = _isGrounded;
    }

    private Vector3 CalculateHorizontalVelocity(Vector3 wishDirection, Vector3 currentHorizontal, Vector3 targetHorizontal)
    {
        float dt = Time.fixedDeltaTime;

        // No input: brake (air brake in the air, friction on the ground)
        if (wishDirection == Vector3.zero)
        {
            float brake = _isGrounded ? movement.WalkFriction : movement.AirBrake;
            return Vector3.MoveTowards(currentHorizontal, Vector3.zero, brake * dt);
        }

        // Steer toward walk speed in the input direction
        float acceleration = _isGrounded ? movement.WalkGroundAcceleration : movement.WalkAirAcceleration;
        Vector3 steered = Vector3.MoveTowards(currentHorizontal, targetHorizontal, acceleration * dt);

        // Above walk speed and still pushing along your motion: keep the extra speed, letting it decay by half-life
        // (pushing against your motion, e.g. holding back, still brakes normally through steering)
        float speed = currentHorizontal.magnitude;
        if (speed > movement.WalkGroundSpeed && Vector3.Dot(wishDirection, currentHorizontal) > 0f)
        {
            float keptSpeed = DecayOverspeed(speed, dt);
            return steered.normalized * Mathf.Max(keptSpeed, steered.magnitude);
        }

        return steered;
    }

    // Speed above walk speed fades in proportion to how far over you are (half-life), so chaining boosts
    // builds toward a natural ceiling. Anything above MaxSpeed drains back to MaxSpeed much faster.
    private float DecayOverspeed(float speed, float dt)
    {
        float walk = movement.WalkGroundSpeed;
        float max = Mathf.Max(movement.MaxSpeed, walk);

        float halfLife = _isGrounded ? movement.GroundOverspeedHalfLife : movement.AirOverspeedHalfLife;

        float belowCap = Mathf.Min(speed, max) - walk;      // overspeed between walk and max
        float aboveCap = Mathf.Max(speed - max, 0f);         // overspeed above max

        return walk
               + belowCap * HalfLifeFactor(halfLife, dt)
               + aboveCap * HalfLifeFactor(movement.AboveMaxHalfLife, dt);
    }

    // Fraction remaining after dt for a given half-life (0 half-life = gone instantly)
    private static float HalfLifeFactor(float halfLife, float dt)
    {
        return halfLife <= 0f ? 0f : Mathf.Pow(0.5f, dt / halfLife);
    }

    private float CalculateVerticalVelocity(float currentVertical, Vector3 currentHorizontal, bool jumped, bool dashing)
    {
        if (jumped)
            // v^2 = u^2 + 2as, with u = 0 at the peak
            return Mathf.Sqrt(2f * movement.Gravity * movement.JumpHeight);

        if (_isGrounded)
            // Match the slope so the player sticks to the ground instead of launching off it
            return -(currentHorizontal.x * _groundNormal.x + currentHorizontal.z * _groundNormal.z) / _groundNormal.y;

        // Gravity is suspended for DashDuration after a dash
        if (dashing)
            return currentVertical;

        return currentVertical - movement.Gravity * Time.fixedDeltaTime;
    }

    // One dash per airtime: touching the ground re-arms it, but it stays locked until the cooldown from the last dash runs out.
    // Touching ground during the cooldown still counts; the dash becomes usable the moment the cooldown ends.
    private void UpdateDashAvailability()
    {
        if (_isGrounded)
            _dashSpent = false;

        if (_dashCooldown > 0f)
            _dashCooldown = Mathf.Max(0f, _dashCooldown - Time.fixedDeltaTime);
    }

    private bool TryConsumeDash()
    {
        if (_dashQueued && CanDash)
        {
            _dashQueued = false;
            _dashSpent = true;
            _dashCooldown = movement.DashCooldown;
            return true;
        }
        _dashQueued = false;
        return false;
    }

    private Vector3 ApplyDash(Vector3 full, Vector3 direction)
    {
        if (movement.DashRedirect)
        {
            float fullHorizontalSpeed = new Vector3(full.x, 0, full.z).magnitude;

            return direction * (fullHorizontalSpeed + movement.DashSpeed);
        }

        return full + direction * movement.DashSpeed;
    }

    private Vector3 GetDashDirection(Vector2 moveInput)
    {
        // Make 2 different forward, one flat and one not
        Vector3 forward = playerCamera.transform.forward;

        Vector3 forwardFlat = forward;
        forwardFlat.y = 0;
        forwardFlat.Normalize();

        Vector3 right = playerCamera.transform.right;
        Vector3 dashForward = forward;

        // Switch case for different dash direction modes
        switch (movement.DashDirectionMode)
        {
            case DashDirectionMode.FlatKeys:
                if (moveInput == Vector2.zero)
                    return forwardFlat;
                return GetWishDirection(moveInput);

            case DashDirectionMode.CameraLook:
                return forward;

            case DashDirectionMode.CameraRelativeKeys:
                if (moveInput == Vector2.zero)
                    return forward;
                if (moveInput.y < 0 && movement.FlattenBackDash)
                    dashForward = forwardFlat;

                return (dashForward * moveInput.y + right * moveInput.x).normalized;

            default:
                return forward;
        }
    }

    /* Changes 2D input into 3D world direction relative to camera*/
    private Vector3 GetWishDirection(Vector2 moveInput)
    {
        // ignore camera pitch then normalize so looking down or up doesn't slow movement
        Vector3 forward = playerCamera.transform.forward;
        forward.y = 0;
        forward.Normalize();

        Vector3 right = playerCamera.transform.right;
        right.y = 0;
        right.Normalize();

        // Unit length so diagonals are not faster (only input)
        return ((forward * moveInput.y) + (right * moveInput.x)).normalized;
    }

    private bool TryJump()
    {
        // check if player is grounded
        if (_bufferTimer > 0 && _isGrounded)
        {
            _bufferTimer = 0;
            return true;
        }
        _bufferTimer -= Time.fixedDeltaTime;
        return false;
    }

    // Ground check based on sphere cast
    private void CheckGround()
    {
        if ((Time.time - _lastLeaveGroundTime) < movement.GroundIgnoreAfterJump)
        {
            _isGrounded = false;
            _groundNormal = Vector3.up;
            return;
        }

        var (origin, radius, distance) = GetGroundCastGeometry();

        if (Physics.SphereCast(origin, radius, Vector3.down, out RaycastHit hit, distance, movement.GroundLayers,
                QueryTriggerInteraction.Ignore) && Vector3.Angle(hit.normal, Vector3.up) <= movement.MaxSlopeAngle)
        {
            _isGrounded = true;
            _groundNormal = hit.normal;
        }
        else
        {
            _isGrounded = false;
            _groundNormal = Vector3.up;
        }
    }

    // Gizmos for sphere cast
    private void OnDrawGizmos()
    {
        if (movement == null || playerCapsuleCollider == null)
            return;

        var (origin, radius, distance) = GetGroundCastGeometry();
        if (Application.isPlaying == false)
            Gizmos.color = Color.grey;
        else if (_isGrounded)
            Gizmos.color = Color.green;
        else
            Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(origin, radius);
        Gizmos.DrawWireSphere(origin + Vector3.down * distance, radius);
        Gizmos.DrawLine(origin, origin + Vector3.down * distance);
    }

    // Sphere ground cast for the player
    private (Vector3 origin, float radius, float distance) GetGroundCastGeometry()
    {
        Vector3 localBottomCenter = playerCapsuleCollider.center - Vector3.up * (playerCapsuleCollider.height / 2 - playerCapsuleCollider.radius);
        Vector3 bottomCenter = transform.TransformPoint(localBottomCenter);
        Vector3 origin = bottomCenter + Vector3.up * movement.GroundCheckStartOffset;
        float radius = playerCapsuleCollider.radius * movement.GroundCheckRadiusScale;
        float distance = movement.GroundCheckStartOffset + playerCapsuleCollider.radius * (1 - movement.GroundCheckRadiusScale) + movement.GroundCheckDistance;

        return (origin, radius, distance);
    }

    // Reveal values so it can be used in DevTools / UI / Coilback
    public bool IsGrounded => _isGrounded;

    public bool CanDash => !_dashSpent && _dashCooldown <= 0f;

    // 0 right after a dash, 1 once the cooldown is over
    public float DashCooldownProgress =>
        movement.DashCooldown <= 0f ? 1f : 1f - _dashCooldown / movement.DashCooldown;

    public DashState Dash
    {
        get => new DashState { Spent = _dashSpent, CooldownRemaining = _dashCooldown };
        set
        {
            _dashSpent = value.Spent;
            _dashCooldown = value.CooldownRemaining;
        }
    }

    public float HorizontalSpeed => new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z).magnitude;
    public float TotalSpeed => rb.linearVelocity.magnitude;
}