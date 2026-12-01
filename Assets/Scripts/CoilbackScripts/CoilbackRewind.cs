using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using DG.Tweening;

public class CoilbackRewind : MonoBehaviour
{
    private enum CoilbackState
    {
        Ready,      // Can start a rewind (if there's enough charge)
        Rewinding,  // Key held, player pulled back through recorded positions
        Aiming,     // Slow-mo window after release: player frozen, aiming with the camera
        Cooldown    // Launched, waiting to be usable again
    }

    private CoilbackState _state = CoilbackState.Ready;
    private float _coilbackCharge;

    // Rewind tracking
    private int _newPlayerSequence;
    private int _rewindedSequenceCount;
    private Vector3 _lastRewindPosition;
    private float _rewindSpeed;

    // Aim / launch tracking
    private float _launchSpeed;
    private float _aimTimeRemaining;
    private float _cooldownTimeRemaining;
    private float _defaultFixedDeltaTime;

    [Header("Player References")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private Rigidbody playerRb;
    [SerializeField] private PlayerStateRecorder playerStateRecorder;

    [Header("UI References")]
    [SerializeField] private Image rewindOverlay;

    [Header("Rewind Input")]
    [SerializeField] private InputActionReference rewindAction;

    [Header("Coilback Settings")]
    [SerializeField] private CoilbackSettings coilback;

    private void Awake()
    {
        // Set Coilback charge to max on awake
        _coilbackCharge = coilback.CoilBackMaxCharge;

        // Cache the project's physics step so slow-mo can scale it and restore it
        _defaultFixedDeltaTime = Time.fixedDeltaTime;

        // started = key went down, performed = press/hold registered, canceled = key released
        rewindAction.action.started += OnRewindInput;
        rewindAction.action.performed += OnRewindInput;
        rewindAction.action.canceled += OnRewindInput;
    }

    private void OnDestroy()
    {
        // Input action assets outlive scenes, so unsubscribe to avoid callbacks into a destroyed object
        rewindAction.action.started -= OnRewindInput;
        rewindAction.action.performed -= OnRewindInput;
        rewindAction.action.canceled -= OnRewindInput;
    }

    // OnEnable/Disable so that Unity doesn't check for keyboard inputs when Coilback isn't relevant
    private void OnEnable()
    {
        rewindAction.action.Enable();
    }

    private void OnDisable()
    {
        rewindAction.action.Disable();

        // Never leave the game stuck in slow-mo or the player stuck kinematic
        if (IsActive)
        {
            SetTimeScale(1f);
            playerRb.isKinematic = false;
            playerStateRecorder.IsRecording = true;
            _state = CoilbackState.Ready;
        }
    }

    private void Update()
    {
        switch (_state)
        {
            case CoilbackState.Aiming:
                // Real time, so the aim window lasts the same no matter how slow the world is
                _aimTimeRemaining -= Time.unscaledDeltaTime;
                if (_aimTimeRemaining <= 0f)
                    Launch();
                break;

            case CoilbackState.Cooldown:
                _cooldownTimeRemaining -= Time.deltaTime;
                if (_cooldownTimeRemaining <= 0f)
                {
                    _cooldownTimeRemaining = 0f;
                    _state = CoilbackState.Ready;
                }
                break;
        }
    }

    private void FixedUpdate()
    {
        switch (_state)
        {
            case CoilbackState.Rewinding:
                RewindStep();
                break;

            case CoilbackState.Aiming:
                // Player is frozen and no charge is gained while aiming
                break;

            default:
                ChargeCoilback();
                break;
        }
    }

    // Rewind key input
    private void OnRewindInput(InputAction.CallbackContext context)
    {
        switch (_state)
        {
            case CoilbackState.Ready:
                // Key held down with at least 25% charge -> start rewinding
                if (context.performed && _coilbackCharge >= coilback.CoilBackMaxCharge * 0.25f)
                    StartRewind();
                break;

            case CoilbackState.Rewinding:
                // Key released -> go into slow-mo aim
                if (context.canceled)
                    EnterAim();
                break;

            case CoilbackState.Aiming:
                // Key pressed again -> launch early. Uses "started" so it fires on the press
                // even if the action has a Hold interaction on it.
                if (context.started)
                    Launch();
                break;
        }
    }

    private void StartRewind()
    {
        _newPlayerSequence = playerStateRecorder.CurrentPlayerSequence();
        if (_newPlayerSequence <= 1)
            return;

        _rewindedSequenceCount = 0;
        _rewindSpeed = 0f;
        _lastRewindPosition = playerRb.position;

        // Don't record the rewind itself into the history
        playerStateRecorder.IsRecording = false;

        // Set player to isKinematic so physics doesn't apply during rewind
        playerRb.isKinematic = true;
        _state = CoilbackState.Rewinding;

        // Fades in the rewinding overlay (temporary). SetUpdate(true) = unaffected by timeScale
        rewindOverlay.DOKill();
        rewindOverlay.DOFade(0.1f, 1.0f).SetUpdate(true);
    }

    private void RewindStep()
    {
        // Same accelerating step as before: skips more recorded frames per tick the longer the rewind runs
        int step = _rewindedSequenceCount / coilback.CoilbackSpeedScale;
        _newPlayerSequence = Mathf.Max(1, _newPlayerSequence - step);

        Vector3 target = playerStateRecorder.PlayerPosition(_newPlayerSequence);

        // How fast the rewind is actually moving the player this tick. This becomes the launch speed.
        _rewindSpeed = Vector3.Distance(_lastRewindPosition, target) / Time.fixedDeltaTime;
        _lastRewindPosition = target;

        playerRb.MovePosition(target);

        // Increment how many sequences the player has rewound in one instance
        _rewindedSequenceCount++;

        // Reduce Coilback charge by decreaseAmount per FixedUpdate
        _coilbackCharge -= coilback.CoilbackDecreaseAmount;

        // Out of history or out of charge -> go into aim automatically
        if (_newPlayerSequence <= 1 || _coilbackCharge <= 0f)
        {
            _coilbackCharge = Mathf.Max(0f, _coilbackCharge);
            EnterAim();
        }
    }

    private void EnterAim()
    {
        // The rewound-past part of the history no longer happened, so drop it
        playerStateRecorder.TruncateTo(_newPlayerSequence);

        _launchSpeed = Mathf.Min(_rewindSpeed * coilback.LaunchSpeedMultiplier, coilback.MaxLaunchSpeed);

        // Barely rewound -> skip aiming, just release the player
        if (_launchSpeed < coilback.MinLaunchSpeed)
        {
            EndCoilback();
            playerRb.linearVelocity = Vector3.zero;
            return;
        }

        // Player stays kinematic (frozen in place) while the world goes slow
        _state = CoilbackState.Aiming;
        _aimTimeRemaining = coilback.AimDuration;
        SetTimeScale(coilback.AimTimeScale);
    }

    private void Launch()
    {
        Vector3 direction = playerController.LookDirection;
        EndCoilback();
        playerController.ApplyLaunch(direction * _launchSpeed);
    }

    // Everything that happens when the Coilback finishes for any reason
    private void EndCoilback()
    {
        SetTimeScale(1f);
        playerRb.isKinematic = false;
        playerStateRecorder.IsRecording = true;
        _rewindedSequenceCount = 0;

        _state = CoilbackState.Cooldown;
        _cooldownTimeRemaining = coilback.CoilbackCooldownDuration;

        // Fades out the rewinding overlay (temporary)
        rewindOverlay.DOKill();
        rewindOverlay.DOFade(0f, 1.0f).SetUpdate(true);
    }

    private void SetTimeScale(float scale)
    {
        Time.timeScale = scale;
        // Scale the physics step too, otherwise physics only ticks a few times per real second in slow-mo and looks choppy
        Time.fixedDeltaTime = _defaultFixedDeltaTime * scale;
    }

    // Coilback charges on FixedUpdate while not using it
    private void ChargeCoilback()
    {
        float max = coilback.CoilBackMaxCharge;
        if (_coilbackCharge < max)
            _coilbackCharge = Mathf.Min(max, _coilbackCharge + max / coilback.CoilbackRechargeTime * Time.fixedDeltaTime);
    }

    // Public getters for PlayerController / UI / DevTools
    public bool IsRewinding => _state == CoilbackState.Rewinding;
    public bool IsAiming => _state == CoilbackState.Aiming;
    public bool IsActive => _state == CoilbackState.Rewinding || _state == CoilbackState.Aiming; // PlayerController hands off control while true
    public bool RewindOnCooldown => _state == CoilbackState.Cooldown;
    public float RewindCoolDownTime => _cooldownTimeRemaining;
    public float AimTimeRemaining => _aimTimeRemaining;
    public float LaunchSpeed => _launchSpeed;
    public float CoilBackCharge => _coilbackCharge;
}