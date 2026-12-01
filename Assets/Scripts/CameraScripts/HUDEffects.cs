using UnityEngine;

// Moves the HUD root (UIPanel) instead of changing the UI camera's FOV, so nothing stretches.
// Three springs, summed:
//   Zoom   - HUD scales with speed, lagging behind the world FOV
//   Sway   - HUD trails behind camera turns
//   Bounce - HUD dips and springs back on landing, scaled by impact speed
public class HUDEffects : MonoBehaviour
{
    [SerializeField] private CameraSettings cameraSettings;
    [SerializeField] private PlayerController playerController;
    [Tooltip("The UI root to move (UIPanel).")]
    [SerializeField] private RectTransform hudRoot;
    [Tooltip("The camera whose turning the HUD trails behind (Main Camera).")]
    [SerializeField] private Transform cameraTransform;

    // Substep so springs stay stable at low frame rates
    private const float MaxStep = 1f / 120f;
    private const float MaxFrameDelta = 0.1f;

    private Vector3 _restPosition;
    private Vector3 _restScale;

    private float _zoom = 1f, _zoomVelocity;
    private Vector2 _sway, _swayVelocity;
    private float _bounce, _bounceVelocity;

    private float _lastYaw, _lastPitch;

    void Start()
    {
        _restPosition = hudRoot.localPosition;
        _restScale = hudRoot.localScale;

        _lastYaw = cameraTransform.eulerAngles.y;
        _lastPitch = cameraTransform.eulerAngles.x;
    }

    void OnEnable()  { playerController.Landed += HandleLanded; }
    void OnDisable() { playerController.Landed -= HandleLanded; }

    // LateUpdate so the camera has already been moved this frame
    void LateUpdate()
    {
        float dt = Mathf.Min(Time.deltaTime, MaxFrameDelta);
        if (dt <= 0f) return;

        float fx = cameraSettings.EffectsScale;

        // Zoom target from speed (same speed range as the world FOV)
        float speed = cameraSettings.UseTotalSpeed ? playerController.TotalSpeed : playerController.HorizontalSpeed;
        float t = Mathf.InverseLerp(cameraSettings.FovStartSpeed, cameraSettings.FovEndSpeed, speed);
        float zoomTarget = Mathf.Lerp(1f, cameraSettings.HudScaleAtMaxSpeed, t * fx);

        // Sway target from how fast the camera is turning (deg/s)
        float yaw = cameraTransform.eulerAngles.y;
        float pitch = cameraTransform.eulerAngles.x;
        float yawRate = Mathf.DeltaAngle(_lastYaw, yaw) / dt;
        float pitchRate = Mathf.DeltaAngle(_lastPitch, pitch) / dt;
        _lastYaw = yaw;
        _lastPitch = pitch;

        // Turn right -> HUD lags left. Look down (pitch increases) -> HUD lags up.
        Vector2 swayTarget = new Vector2(-yawRate, pitchRate) * (cameraSettings.HudSwayStrength * fx);
        swayTarget = Vector2.ClampMagnitude(swayTarget, cameraSettings.HudSwayMax);

        int steps = Mathf.CeilToInt(dt / MaxStep);
        float h = dt / steps;
        for (int i = 0; i < steps; i++)
        {
            StepSpring(ref _zoom, ref _zoomVelocity, zoomTarget, cameraSettings.HudZoomFrequency, cameraSettings.HudZoomDamping, h);
            StepSpring(ref _sway.x, ref _swayVelocity.x, swayTarget.x, cameraSettings.HudSwayFrequency, cameraSettings.HudSwayDamping, h);
            StepSpring(ref _sway.y, ref _swayVelocity.y, swayTarget.y, cameraSettings.HudSwayFrequency, cameraSettings.HudSwayDamping, h);
            StepSpring(ref _bounce, ref _bounceVelocity, 0f, cameraSettings.LandingBounceFrequency, cameraSettings.LandingBounceDamping, h);
        }

        hudRoot.localPosition = _restPosition + new Vector3(_sway.x, _sway.y + _bounce, 0f);
        hudRoot.localScale = _restScale * _zoom;
    }

    private void HandleLanded(float impactSpeed)
    {
        if (impactSpeed < cameraSettings.LandingMinImpactSpeed) return;

        float t = Mathf.InverseLerp(cameraSettings.LandingMinImpactSpeed, cameraSettings.LandingMaxImpactSpeed, impactSpeed);
        float dip = Mathf.Lerp(cameraSettings.LandingBounceMin, cameraSettings.LandingBounceMax, t) * cameraSettings.EffectsScale;

        // A velocity kick of dip * omega peaks at roughly dip pixels (a bit less with damping)
        float omega = 2f * Mathf.PI * cameraSettings.LandingBounceFrequency;
        _bounceVelocity -= dip * omega;
        
        Debug.Log($"[HUDEffects] Landed at {impactSpeed:0.00} m/s on {hudRoot.name}", hudRoot);
    }

    // Damped spring: frequency in Hz, dampingRatio < 1 overshoots (bouncy), 1 = no overshoot
    private static void StepSpring(ref float x, ref float v, float target, float frequency, float dampingRatio, float h)
    {
        float omega = 2f * Mathf.PI * frequency;
        float accel = omega * omega * (target - x) - 2f * dampingRatio * omega * v;
        v += accel * h;
        x += v * h;
    }
}
