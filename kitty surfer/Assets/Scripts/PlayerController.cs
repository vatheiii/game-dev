using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    private const float FullSpeedDistance = 1350f;
    private const float MaxSpeed = 12f;
    private const float ResumeSpeedFraction = 0.75f;
    private const float SpeedRecoveryDuration = 2f;

    [Header("Movement")]
    [SerializeField] private float forwardSpeed = 5f;
    [SerializeField] private float laneSpacing = 3.075f;
    [SerializeField] private float laneChangeSpeed = 10f;
    [SerializeField] private float jumpSpeed = 5.5f;
    [SerializeField] private float fallGravityMultiplier = 1f;
    [SerializeField] private LayerMask groundLayers;

    [Header("Camera")]
    [SerializeField] private Transform followCamera;

    private Rigidbody body;
    private Animator catAnimator;
    private bool isJumping;
    private float centerLaneX;
    private float startZ;
    private int lane;
    private bool jumpPressed;
    private float resumeStartSpeed;
    private float recoveryElapsed = SpeedRecoveryDuration;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        centerLaneX = transform.position.x;
        startZ = body.position.z;
    }

    public void SetAnimator(Animator animator)
    {
        catAnimator = animator;
        catAnimator.SetBool("IsJumping", isJumping);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame)
            lane = Mathf.Max(lane - 1, -1);
        else if (keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame)
            lane = Mathf.Min(lane + 1, 1);

        if (keyboard.spaceKey.wasPressedThisFrame)
        {
            // Keep the input until the next physics step.
            jumpPressed = true;
        }
    }

    private void FixedUpdate()
    {
        Vector3 velocity = body.linearVelocity;
        float targetX = GetLaneX(lane);
        float speedToTarget = (targetX - body.position.x) / Time.fixedDeltaTime;
        velocity.x = Mathf.Clamp(speedToTarget, -laneChangeSpeed, laneChangeSpeed);

        velocity.z = CalculateForwardSpeed();
        velocity.y = CalculateVerticalSpeed(velocity.y);
        body.linearVelocity = velocity;
        if (catAnimator != null)
            catAnimator.SetBool("IsJumping", isJumping);
    }

    private void LateUpdate()
    {
        if (followCamera == null)
            return;

        Vector3 cameraPosition = followCamera.position;
        cameraPosition.z = transform.position.z - 8f;
        followCamera.position = cameraPosition;
    }

    private float CalculateForwardSpeed()
    {
        float distanceTravelled = body.position.z - startZ;
        float speedProgress = Mathf.Clamp01(distanceTravelled / FullSpeedDistance);
        // Interpolating squared speeds gives steady acceleration over time.
        float speedSquared = Mathf.Lerp(forwardSpeed * forwardSpeed, MaxSpeed * MaxSpeed, speedProgress);
        float speed = Mathf.Sqrt(speedSquared);
        if (recoveryElapsed < SpeedRecoveryDuration)
        {
            // Blend into the usual speed curve without a jump when recovery ends.
            speed = Mathf.SmoothStep(resumeStartSpeed, speed, recoveryElapsed / SpeedRecoveryDuration);
            recoveryElapsed += Time.fixedDeltaTime;
        }

        return speed;
    }

    private float CalculateVerticalSpeed(float verticalSpeed)
    {
        bool grounded = Physics.Raycast(body.position + Vector3.up * 0.15f, Vector3.down,
            0.21f, groundLayers, QueryTriggerInteraction.Ignore);
        // The ray can still reach the road during the first step of takeoff.
        if (isJumping && verticalSpeed <= 0f && grounded)
            isJumping = false;

        if (jumpPressed && verticalSpeed <= 0f && grounded)
        {
            verticalSpeed = jumpSpeed;
            isJumping = true;
        }
        else if (verticalSpeed < 0f)
        {
            // The Rigidbody already applies normal gravity.
            verticalSpeed += Physics.gravity.y * (fallGravityMultiplier - 1f) * Time.fixedDeltaTime;
        }

        jumpPressed = false;
        return verticalSpeed;
    }

    internal float GetLaneX(int lane) => centerLaneX + lane * laneSpacing;

    internal float GetTwoLaneChangeDistance()
    {
        // Allow a quarter second for input/reaction, plus a physics step per lane.
        const float reactionSeconds = 0.25f;
        if (laneChangeSpeed <= 0f)
            return float.PositiveInfinity;

        float crossingTime = 2f * laneSpacing / laneChangeSpeed;
        float totalTime = crossingTime + reactionSeconds + 2f * Time.fixedDeltaTime;
        return Mathf.Max(MaxSpeed, forwardSpeed) * totalTime;
    }

    internal void BeginSpeedRecovery()
    {
        resumeStartSpeed = Mathf.Max(0f, body.linearVelocity.z) * ResumeSpeedFraction;
        recoveryElapsed = 0f;
    }

    private void OnDisable() => jumpPressed = false;

    internal void PlayHit()
    {
        if (catAnimator != null)
            catAnimator.SetTrigger("Hit");
    }
}
