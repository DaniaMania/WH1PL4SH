using UnityEngine;

[CreateAssetMenu(fileName = "CoilbackSettings", menuName = "Scriptable Objects/CoilbackSettings")]
public class CoilbackSettings : ScriptableObject
{
    [Header("Coilback")]
    [Min(0), Tooltip("Time it takes to fully refill the Coilback meter from min to max. (s)")]
    [SerializeField] private float coilbackRechargeTime = 10f;
    public float CoilbackRechargeTime => coilbackRechargeTime;
    
    [Min(0), Tooltip("Max amount of charge that the coilback can hold.")]
    [SerializeField] private float coilBackMaxCharge = 100f;
    public float CoilBackMaxCharge => coilBackMaxCharge;
    
    [Min(0), Tooltip("How much the Coilback charge decreases per fixed updated tick.")]
    [SerializeField] private float coilbackDecreaseAmount = 1f;
    public float CoilbackDecreaseAmount => coilbackDecreaseAmount;
    
    [Min(0), Tooltip("How long the cooldown for the Coilback is. (s)")]
    [SerializeField] private float coilbackCooldownDuration = 3f;
    public float CoilbackCooldownDuration => coilbackCooldownDuration;
    
    [Range(1, 20), Tooltip("Speed scale for the Coilback. (Lower = higher multiplier. Default 10)")]
    [SerializeField] private int coilbackSpeedScale = 10;
    public int CoilbackSpeedScale => coilbackSpeedScale;

    [Header("Aim & Launch")]
    [Range(0.01f, 1f), Tooltip("Time scale while aiming after releasing the Coilback. (0.15 = 15% speed)")]
    [SerializeField] private float aimTimeScale = 0.15f;
    public float AimTimeScale => aimTimeScale;

    [Min(0), Tooltip("How long the slow-mo aim window lasts before auto-launching. Real-time seconds. (s)")]
    [SerializeField] private float aimDuration = 2f;
    public float AimDuration => aimDuration;

    [Min(0), Tooltip("Multiplier on the rewind speed at release to get the launch speed.")]
    [SerializeField] private float launchSpeedMultiplier = 1f;
    public float LaunchSpeedMultiplier => launchSpeedMultiplier;

    [Min(0), Tooltip("Cap on launch speed, since rewind speed keeps accelerating the longer it's held. (m/s)")]
    [SerializeField] private float maxLaunchSpeed = 60f;
    public float MaxLaunchSpeed => maxLaunchSpeed;

    [Min(0), Tooltip("Below this launch speed the aim state is skipped and the player is just released. (m/s)")]
    [SerializeField] private float minLaunchSpeed = 2f;
    public float MinLaunchSpeed => minLaunchSpeed;
}