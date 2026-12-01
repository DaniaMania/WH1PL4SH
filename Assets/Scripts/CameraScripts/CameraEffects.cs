using UnityEngine;
using Unity.Cinemachine;

// World camera only: FOV widens with speed, plus a punch on dash.
// The HUD is handled separately by HUDEffects so the UI camera's FOV never changes.
public class CameraEffects : MonoBehaviour
{
    [SerializeField] private CameraSettings cameraSettings;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private CinemachineCamera playerCamera;

    private float _currentFOV;
    private float _dashPunch;

    void Start()
    {
        _currentFOV = cameraSettings.BaseFOV;
    }

    void Update()
    {
        float speed = cameraSettings.UseTotalSpeed ? playerController.TotalSpeed : playerController.HorizontalSpeed;
        float t = Mathf.InverseLerp(cameraSettings.FovStartSpeed, cameraSettings.FovEndSpeed, speed);

        float speedFOV = Mathf.Lerp(cameraSettings.BaseFOV, cameraSettings.MaxFOV, t * cameraSettings.EffectsScale);
        float target = speedFOV + _dashPunch;

        _currentFOV = Mathf.Lerp(_currentFOV, target, 1 - Mathf.Exp(-cameraSettings.FovSmoothRate * Time.deltaTime));
        _dashPunch = Mathf.MoveTowards(_dashPunch, 0, cameraSettings.DashPunchDecayRate * Time.deltaTime);

        playerCamera.Lens.FieldOfView = _currentFOV;
    }

    void HandleDashed(Vector3 dashDirection)
    {
        _dashPunch = cameraSettings.DashFovPunch * cameraSettings.EffectsScale;
    }

    void OnEnable()  { playerController.Dashed += HandleDashed; }
    void OnDisable() { playerController.Dashed -= HandleDashed; }
}