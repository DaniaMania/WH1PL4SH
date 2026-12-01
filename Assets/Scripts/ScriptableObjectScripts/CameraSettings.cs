using UnityEngine;

[CreateAssetMenu(fileName = "CameraSettings", menuName = "Scriptable Objects/CameraSettings")]
public class CameraSettings : ScriptableObject
{
    [Min(0), Tooltip("FOV at low speed.")]
    [SerializeField] private float baseFOV = 60;
    public float BaseFOV => baseFOV;
    
    [Min(0), Tooltip("Max FOV at high speed.")]
    [SerializeField] private float maxFOV = 120;
    public float MaxFOV => maxFOV;
    
    [Min(0), Tooltip("Speed that FOV starts widening.")]
    [SerializeField] private float fovStartSpeed = 10;
    public float FovStartSpeed => fovStartSpeed;
    
    [Min(0), Tooltip("Speed that FOV ends widening.")]
    [SerializeField] private float fovEndSpeed = 50;
    public float FovEndSpeed => fovEndSpeed;
    
    [Min(0), Tooltip("How fast FOV follows its target.")]
    [SerializeField] private float fovSmoothRate = 10;
    public float FovSmoothRate => fovSmoothRate;
    
    [Tooltip("If you are adding falling to the speed for FOV.")]
    [SerializeField] private bool useTotalSpeed = true;
    public bool UseTotalSpeed => useTotalSpeed;
    
    [Min(0), Tooltip("Extra degrees added on a dash.")]
    [SerializeField] private float dashFovPunch = 10;
    public float DashFovPunch => dashFovPunch;
    
    [Min(0), Tooltip("How fast the punch fades.")]
    [SerializeField] private float dashPunchDecayRate = 10;
    public float DashPunchDecayRate => dashPunchDecayRate;
    
    [Range(0, 1), Tooltip("0–1 accessibility multiplier. Scales world FOV and all HUD effects.")]
    [SerializeField] private float effectsScale = 0;
    public float EffectsScale => effectsScale;



    [Header("HUD Speed Zoom")]
    [Range(0.5f, 1.5f), Tooltip("HUD scale at FovEndSpeed. Below 1 = HUD pushes away at speed, above 1 = pushes toward you.")]
    [SerializeField] private float hudScaleAtMaxSpeed = 0.95f;
    public float HudScaleAtMaxSpeed => hudScaleAtMaxSpeed;

    [Min(0.1f), Tooltip("How quickly the HUD zoom catches up (Hz). Lower = more delay.")]
    [SerializeField] private float hudZoomFrequency = 1.5f;
    public float HudZoomFrequency => hudZoomFrequency;

    [Range(0, 2), Tooltip("Zoom spring damping. Below 1 overshoots, 1 = smooth settle.")]
    [SerializeField] private float hudZoomDamping = 0.6f;
    public float HudZoomDamping => hudZoomDamping;



    [Header("HUD Sway")]
    [Min(0), Tooltip("Pixels of HUD lag per degree/second of camera turn. 0 = off.")]
    [SerializeField] private float hudSwayStrength = 0.02f;
    public float HudSwayStrength => hudSwayStrength;

    [Min(0), Tooltip("Max HUD sway offset (px).")]
    [SerializeField] private float hudSwayMax = 20f;
    public float HudSwayMax => hudSwayMax;

    [Min(0.1f), Tooltip("How quickly the HUD catches up to the camera (Hz). Lower = more delay.")]
    [SerializeField] private float hudSwayFrequency = 3f;
    public float HudSwayFrequency => hudSwayFrequency;

    [Range(0, 2), Tooltip("Sway spring damping. Below 1 overshoots, 1 = smooth settle.")]
    [SerializeField] private float hudSwayDamping = 0.7f;
    public float HudSwayDamping => hudSwayDamping;



    [Header("HUD Landing Bounce")]
    [Min(0), Tooltip("Landings slower than this (m/s downward) don't bounce.")]
    [SerializeField] private float landingMinImpactSpeed = 4f;
    public float LandingMinImpactSpeed => landingMinImpactSpeed;

    [Min(0), Tooltip("Landings at or above this speed (m/s downward) get the max bounce.")]
    [SerializeField] private float landingMaxImpactSpeed = 25f;
    public float LandingMaxImpactSpeed => landingMaxImpactSpeed;

    [Min(0), Tooltip("Approx HUD dip at min impact speed (px).")]
    [SerializeField] private float landingBounceMin = 6f;
    public float LandingBounceMin => landingBounceMin;

    [Min(0), Tooltip("Approx HUD dip at max impact speed (px).")]
    [SerializeField] private float landingBounceMax = 30f;
    public float LandingBounceMax => landingBounceMax;

    [Min(0.1f), Tooltip("Bounce speed (Hz). Higher = snappier.")]
    [SerializeField] private float landingBounceFrequency = 4f;
    public float LandingBounceFrequency => landingBounceFrequency;

    [Range(0, 2), Tooltip("Bounce damping. Lower = more wobble after landing.")]
    [SerializeField] private float landingBounceDamping = 0.3f;
    public float LandingBounceDamping => landingBounceDamping;
}