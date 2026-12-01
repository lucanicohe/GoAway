
using UnityEngine;

[RequireComponent(typeof(DroidekaRig))]
[DefaultExecutionOrder(100)]
public class DroidekaRolling : MonoBehaviour
{
    [Header("References")]
    public DroidekaRig rig;
    public Transform destination;

    [Header("Rolling Settings")]
    [Min(0.01f)]
    public float rollingRadius = 0.5f;

    [Min(0.01f)]
    public float maxSpeed = 6f;

    [Min(0.01f)]
    public float acceleration = 10f;

    [Min(0.01f)]
    public float deceleration = 12f;

    [Header("Rolling Axis")]
    public Vector3 rollingAxis = Vector3.forward;

    [Header("Deployment")]
    public bool autoDeploy = true;

    [Header("Testing")]
    public bool rollOnStart = true;

    private enum State
    {
        Idle,
        Folding,
        Rolling,
        Deploying,
        Finished
    }

    [SerializeField]
    private State state = State.Idle;

    private Vector3 startPosition;
    private Vector3 targetPosition;
    private Vector3 travelDirection;
    private float totalRollingAngle;
    private Quaternion restingRotation;

    private float totalDistance;
    private float travelledDistance;
    private float currentSpeed;

    public bool IsRolling =>
        state == State.Rolling;

    public bool IsFinished =>
        state == State.Finished;

    private void Awake()
    {
        if (!rig)
            rig = GetComponent<DroidekaRig>();
    }

    private void Start()
    {
        if (rollOnStart)
            BeginRolling();
    }

    public void BeginRolling()
    {
        if (state != State.Idle)
            return;

        if (!rig || !destination)
        {
            Debug.LogWarning(
                "DroidekaRolling: Missing references.",
                this
            );
            return;
        }

        if (!rig.IsReady)
        {
            Debug.LogWarning(
                "Capture both poses first.",
                this
            );
            return;
        }

        if (rollingAxis.sqrMagnitude < 0.0001f)
        {
            Debug.LogWarning(
                "Invalid rolling axis.",
                this
            );
            return;
        }

        currentSpeed = 0f;
        travelledDistance = 0f;

        rig.Fold();

        state = State.Folding;
    }

    private void LateUpdate()
    {
        switch (state)
        {
            case State.Folding:

                if (rig.IsFolded)
                    PrepareRolling();

                break;

            case State.Rolling:

                UpdateRolling();

                break;

            case State.Deploying:

                if (rig.IsDeployed)
                    state = State.Finished;

                break;
        }
    }

    private void PrepareRolling()
    {
        // Ensure the mechanical rig is fully folded.
        rig.ApplyPose(1f);

        startPosition = transform.position;
        targetPosition = destination.position;

        // Preserve the height of the root.
        targetPosition.y = startPosition.y;

        Vector3 offset =
            targetPosition - startPosition;

        totalDistance = offset.magnitude;

        travelledDistance = 0f;
        currentSpeed = 0f;

        restingRotation = transform.rotation;

        if (totalDistance < 0.001f)
        {
            FinishRolling();
            return;
        }

        travelDirection = offset.normalized;

        // Determine the physical rolling axis.
        Vector3 desiredAxis = Vector3.Cross(
            Vector3.up,
            travelDirection
        ).normalized;

        Vector3 currentAxis =
            transform.TransformDirection(
                rollingAxis.normalized
            );

        // Rolling requires a horizontal axis.
        if (Mathf.Abs(
            Vector3.Dot(
                currentAxis.normalized,
                Vector3.up
            )) > 0.01f)
        {
            Debug.LogWarning(
                "Rolling axis must be horizontal.",
                this
            );

            state = State.Idle;
            return;
        }

        currentAxis.y = 0f;
        currentAxis.Normalize();

        // Choose the closest valid rolling axis.
        // Prevent unnecessary 180-degree turns.
        if (Vector3.Dot(currentAxis, desiredAxis) < 0f)
        {
            desiredAxis = -desiredAxis;
        }

        float correction = Vector3.SignedAngle(
            currentAxis,
            desiredAxis,
            Vector3.up
        );

        restingRotation =
            Quaternion.AngleAxis(
                correction,
                Vector3.up
            ) * transform.rotation;

        // Calculate the natural number of revolutions.
        float circumference =
            2f * Mathf.PI * Mathf.Max(0.01f, rollingRadius);

        // Round to the nearest complete revolution.
        int revolutions = Mathf.Max(
            1,
            Mathf.RoundToInt(totalDistance / circumference)
        );

        totalRollingAngle = revolutions * 360f;

        // Start at the original folded orientation.
        transform.rotation = restingRotation;

        state = State.Rolling;
    }

    private void UpdateRolling()
    {
        float dt = Time.deltaTime;

        float remainingDistance = Mathf.Max(
            0f,
            totalDistance - travelledDistance
        );

        // Calculate braking speed.
        float brakingSpeed = Mathf.Sqrt(
            2f *
            Mathf.Max(0.01f, deceleration) *
            remainingDistance
        );

        float targetSpeed = Mathf.Min(
            maxSpeed,
            brakingSpeed
        );

        float speedChange =
            targetSpeed < currentSpeed
                ? deceleration
                : acceleration;

        currentSpeed = Mathf.MoveTowards(
            currentSpeed,
            targetSpeed,
            Mathf.Max(0.01f, speedChange) * dt
        );

        float travel = Mathf.Min(
            currentSpeed * dt,
            remainingDistance
        );

        travelledDistance += travel;

        remainingDistance = Mathf.Max(
            0f,
            totalDistance - travelledDistance
        );

        // Move the entire robot.
        transform.position =
            startPosition +
            travelDirection * travelledDistance;

        // Rotate the entire robot around its center.
        ApplyRollingRotation(remainingDistance);

        if (remainingDistance <= 0.0001f)
            FinishRolling();
    }

    private void ApplyRollingRotation(float remainingDistance)
    {
        Vector3 worldAxis =
            restingRotation * rollingAxis.normalized;

        float direction = Mathf.Sign(
            Vector3.Dot(
                worldAxis,
                Vector3.Cross(Vector3.up, travelDirection)
            )
        );

        // Calculate progress from start to destination.
        float progress = Mathf.Clamp01(
            1f - remainingDistance /
            Mathf.Max(0.0001f, totalDistance)
        );

        // Rotate continuously from the original folded pose.
        float angle =
            direction * totalRollingAngle * progress;

        transform.rotation =
            restingRotation *
            Quaternion.AngleAxis(
                angle,
                rollingAxis.normalized
            );
    }
    

    private void FinishRolling()
    {
        transform.position = targetPosition;

        // Exact final orientation.
        transform.rotation = restingRotation;

        currentSpeed = 0f;

        if (autoDeploy)
        {
            rig.Deploy();
            state = State.Deploying;
        }
        else
        {
            state = State.Finished;
        }
    }

    private void OnDrawGizmosSelected()
    {
        // Rolling circumference.
        Gizmos.color = Color.cyan;

        Gizmos.DrawWireSphere(
            transform.position,
            rollingRadius
        );

        // Rolling axis.
        Gizmos.color = Color.blue;

        Gizmos.DrawRay(
            transform.position,
            transform.TransformDirection(
                rollingAxis.normalized
            ) * rollingRadius
        );

        // Planned movement path.
        if (destination)
        {
            Vector3 target = destination.position;
            target.y = transform.position.y;

            Gizmos.color = Color.yellow;

            Gizmos.DrawLine(
                transform.position,
                target
            );

            Gizmos.DrawWireSphere(
                target,
                0.15f
            );
        }
    }
}
