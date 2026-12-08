using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class DashMeterUI : MonoBehaviour
{
    [SerializeField] private PlayerController playerController;
    [SerializeField] private Image dashIndicator;

    private float _fullOpacity = 1f;
    private float _unavailableOpacity = 0.5f;
    private Color _storedColor;
    private bool? _lastCanDash;

    void Start()
    {
        // Store the color of the dash indicator immediately
        _storedColor = dashIndicator.color;
    }

    void Update()
    {
        // Fill shows cooldown progress: empty right after a dash, full once the cooldown is over.
        // Full but red = cooldown done, still need to touch the ground.
        dashIndicator.fillAmount = playerController.DashCooldownProgress;

        // Only start a color tween when availability changes (a new tween every frame stacks them)
        bool canDash = playerController.CanDash;
        if (canDash == _lastCanDash) return;
        _lastCanDash = canDash;

        Color targetColor;
        if (canDash)
        {
            // Dash ready: stored color at full opacity
            targetColor = _storedColor;
            targetColor.a = _fullOpacity;
        }
        else
        {
            // Dash spent or on cooldown: red at lower opacity
            targetColor = Color.lightCoral;
            targetColor.a = _unavailableOpacity;
        }

        dashIndicator.DOKill();
        dashIndicator.DOColor(targetColor, .5f);
    }
}