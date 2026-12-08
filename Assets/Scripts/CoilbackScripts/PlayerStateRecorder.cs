using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerStateRecorder : MonoBehaviour
{
    private Vector3 _playerPosition;
    private Vector3 _playerVelocity;
    private DashState _dashState;
    private List<(Vector3 playerPosition, Vector3 playerVelocity, DashState dashState, float time)> _playerStates = new List<(Vector3 playerPosition, Vector3 playerVelocity, DashState dashState, float time)>();
    private int _currentPlayerSequence;

    [Header("Player References")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private Rigidbody playerRb;

    private void FixedUpdate()
    {
        RecordPosition();
    }

    /* Records player position, velocity, dash state, and current time in a tuple in a list */
    private void RecordPosition()
    {
        // Find player position, velocity, and dash state
        _playerPosition = playerController.transform.position;
        _playerVelocity = playerRb.linearVelocity;
        _dashState = playerController.Dash;

        // Add the relevant player state elements as a tuple to the list
        _playerStates.Add((_playerPosition, _playerVelocity, _dashState, Time.fixedTime));

        // Increment the position sequence by 1
        _currentPlayerSequence++;
    }

    public int CurrentPlayerSequence()
    {
        return _currentPlayerSequence;
    }

    public Vector3 PlayerPosition(int currentPlayerSequence)
    {
        return _playerStates[currentPlayerSequence - 1].playerPosition;
    }

    public float PlayerVelocity(int currentPlayerSequence)
    {
        return _playerStates[currentPlayerSequence - 1].playerVelocity.magnitude;
    }

    public DashState GetDashState(int currentPlayerSequence)
    {
        return _playerStates[currentPlayerSequence - 1].dashState;
    }

    public float CurrentTimeElapsed()
    {
        return _playerStates[_currentPlayerSequence - 1].time;
    }
}