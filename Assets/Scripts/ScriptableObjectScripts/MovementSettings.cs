using UnityEngine;
public enum DashDirectionMode {FlatKeys, CameraLook, CameraRelativeKeys}

[CreateAssetMenu(fileName = "MovementSettings", menuName = "Scriptable Objects/MovementSettings")]
public class MovementSettings : ScriptableObject
{
    [Header("Walking")] 
    [Min(0), Tooltip("Speed that the player aims for (max speed) when in walking mode and grounded.")]
    [SerializeField] private float walkGroundSpeed = 10;
    public float WalkGroundSpeed => walkGroundSpeed; 
    
    [Min(0), Tooltip("Player acceleration when in walking mode and grounded.")]
    [SerializeField] private float walkGroundAcceleration = 5;
    public float WalkGroundAcceleration => walkGroundAcceleration;
    
    [Min(0), Tooltip("Player acceleration when in walking mode and not grounded.")]
    [SerializeField] private float walkAirAcceleration = 2;
    public float WalkAirAcceleration => walkAirAcceleration;
    
    [Min(0), Tooltip("Player friction when in walking mode.")]
    [SerializeField] private float walkFriction = 7;
    public float WalkFriction => walkFriction;

    [Min(0), Tooltip("How fast you slow down in the air when not pressing any movement keys (m/s²).")]
    [SerializeField] private float airBrake = 6f;
    public float AirBrake => airBrake;
    
    
    
    [Header("Momentum")]
    [Min(0), Tooltip("Seconds for speed above walk speed to halve while in the air (and holding a direction). Higher = boosts last longer.")]
    [SerializeField] private float airOverspeedHalfLife = 1f;
    public float AirOverspeedHalfLife => airOverspeedHalfLife;
    
    [Min(0), Tooltip("Seconds for speed above walk speed to halve while on the ground (and holding a direction). Lower than air = well-timed hops keep more speed.")]
    [SerializeField] private float groundOverspeedHalfLife = 0.3f;
    public float GroundOverspeedHalfLife => groundOverspeedHalfLife;
    
    [Min(0), Tooltip("Soft speed cap (m/s). Dashes can push past it, but anything above drains back down quickly.")]
    [SerializeField] private float maxSpeed = 30f;
    public float MaxSpeed => maxSpeed;
    
    [Min(0), Tooltip("Seconds for speed above Max Speed to halve. Low = snaps back to the cap quickly.")]
    [SerializeField] private float aboveMaxHalfLife = 0.1f;
    public float AboveMaxHalfLife => aboveMaxHalfLife;
    
    
    [Header("Running")] 
    
    
    
    
    [Header("Jump and Gravity")]
    [Min(0), Tooltip("How high you can jump. Jump is calculated from this and gravity.")]
    [SerializeField] private float jumpHeight = 1.15f;
    public float JumpHeight => jumpHeight;
    
    [Min(0), Tooltip("How much buffer time the player has for jumping.")]
    [SerializeField] private float jumpBufferTime = 0.1f;
    public float JumpBufferTime => jumpBufferTime;
    
    [Min(0), Tooltip("Downward acceleration to keep the player going downwards. Higher = stronger downwards force.")]
    [SerializeField] private float gravity = 20;
    public float Gravity => gravity;
    
    
    
    [Header("Ground Check")]
    [Range(0.5f, 1), Tooltip("Ground check sphere size.")]
    [SerializeField] private float groundCheckRadiusScale = 0.9f;
    public float GroundCheckRadiusScale => groundCheckRadiusScale;
    
    [Min(0), Tooltip("How far below the feet still counts as grounded (m).")]
    [SerializeField] private float groundCheckDistance = 0.1f;
    public float GroundCheckDistance => groundCheckDistance;
    
    [Min(0), Tooltip("How far above the capsule's bottom the cast starts (m).")]
    [SerializeField] private float groundCheckStartOffset = 0.05f;
    public float GroundCheckStartOffset => groundCheckStartOffset;
    
    [Range(0, 90), Tooltip("Steepest walkable surface (degrees).")]
    [SerializeField] private float maxSlopeAngle = 45;
    public float MaxSlopeAngle => maxSlopeAngle;
    
    [Min(0), Tooltip("Seconds after a jump during which ground is ignored.")]
    [SerializeField] private float groundIgnoreAfterJump = 0.1f;
    public float GroundIgnoreAfterJump => groundIgnoreAfterJump;
    
    [Tooltip("Layers that count as ground.")]
    [SerializeField] private LayerMask groundLayers;
    public LayerMask GroundLayers => groundLayers;



    [Header("Dash")]
    [Min(1), Tooltip("Number of dash charges.")]
    [SerializeField] private int maxDashCharges = 3;
    public int MaxDashCharges => maxDashCharges;

    [Min(0.01f), Tooltip("Seconds to refill one charge normally.")]
    [SerializeField] private float dashRechargeTime = 1.5f;
    public float DashRechargeTime => dashRechargeTime;

    [Min(0.01f), Tooltip("Seconds to refill one charge when penalized (in the air too long).")]
    [SerializeField] private float dashRechargeTimeSlow = 3f;
    public float DashRechargeTimeSlow => dashRechargeTimeSlow;

    [Min(0), Tooltip("Seconds the player can stay in the air before the dash recharges at dashRechargeTimeSlow. (s)")]
    [SerializeField] private float durationUntilSlowRecharge = 5f;
    public float DurationUntilSlowRecharge => durationUntilSlowRecharge;

    [Min(0), Tooltip("Speed the dash adds. (m/s)")]
    [SerializeField] private float dashSpeed = 10f;
    public float DashSpeed => dashSpeed;

    [Tooltip("Off: the dash adds to your velocity (a back dash brakes). On: all your speed turns to the dash direction, plus dash speed")]
    [SerializeField] private bool dashRedirect;
    public bool DashRedirect => dashRedirect;

    [Tooltip("Where the dash points")]
    [SerializeField] private DashDirectionMode dashDirectionMode = DashDirectionMode.CameraRelativeKeys;
    public DashDirectionMode DashDirectionMode => dashDirectionMode;

    [Tooltip("Backward dashes ignore camera pitch.")]
    [SerializeField] private bool flattenBackDash;
    public bool FlattenBackDash => flattenBackDash;

    [Min(0), Tooltip("Seconds gravity is suspended after a dash. (s)")]
    [SerializeField] private float dashDuration = .2f;
    public float DashDuration => dashDuration;

    [Tooltip("Dashing stops any downward velocity.")]
    [SerializeField] private bool dashCancelsFall;
    public bool DashCancelsFall => dashCancelsFall;

    [Tooltip("No walk steering or friction while dashing.")]
    [SerializeField] private bool dashLocksMovement = true;
    public bool DashLocksMovement => dashLocksMovement;
}