using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Keyboard-controlled crane. Goes on the Crane root object.
/// A/D turns the whole arm left/right, W/S raises/lowers the magnet end of the extender, Space toggles the magnet.
/// The rotator and extender are moved kinematically; the magnet stays dynamic and hangs from its own HingeJoint.
/// All angles are relative to the pose the crane has when the scene starts, and to the Crane root,
/// so the root can be mounted on something that moves.
/// The arm stops when it would move into a solid collider: one without a Rigidbody, or with a kinematic one.
/// Objects with a non-kinematic Rigidbody are pushed instead.
/// </summary>
public class CraneController : MonoBehaviour
{
    [Header("Crane parts")]
    [Tooltip("Needs a HingeJoint. Its anchor is the point the arm turns around.")]
    [SerializeField] private Rigidbody craneRotator;
    [Tooltip("Needs a HingeJoint. Its anchor is the elbow, which stays attached to the rotator.")]
    [SerializeField] private Rigidbody craneExtender;
    [Tooltip("Needs a Magnet component for Space to work.")]
    [SerializeField] private Rigidbody magnet;

    [Header("Turning (A/D)")]
    [Tooltip("Degrees per second.")]
    [SerializeField, Min(0f)] private float turnSpeed = 45f;
    [Tooltip("How far the crane can turn to EACH side of its starting direction, in degrees.")]
    [SerializeField, Range(0f, 180f)] private float maxTurnAngle = 90f;

    [Header("Raising and lowering (W/S)")]
    [Tooltip("Degrees per second.")]
    [SerializeField, Min(0f)] private float tiltSpeed = 25f;
    [Tooltip("How far the extender can rise above its starting angle, in degrees.")]
    [SerializeField, Range(0f, 120f)] private float maxRaiseAngle = 40f;
    [Tooltip("How far the extender can drop below its starting angle, in degrees.")]
    [SerializeField, Range(0f, 120f)] private float maxLowerAngle = 30f;
    [Tooltip("Swaps W and S.")]
    [SerializeField] private bool invertTilt = false;

    [Header("Blocking")]
    [Tooltip("Layers whose solid colliders stop the arm. The crane's own colliders are always skipped.")]
    [SerializeField] private LayerMask blockingLayers = ~0;
    [Tooltip("How deep, in units, the arm may sink into a solid collider before it counts as blocked.")]
    [SerializeField, Min(0f)] private float blockTolerance = 0.01f;

    [Header("Input")]
    [SerializeField] private bool isControlled = true;
    [Tooltip("X = turn, Y = raise/lower. Filled with WASD if left empty.")]
    [SerializeField] private InputAction craneMove = new InputAction("CraneMove", InputActionType.Value, expectedControlType: "Vector2");
    [Tooltip("Turns the magnet on/off. Filled with Space if left empty.")]
    [SerializeField] private InputAction toggleMagnet = new InputAction("ToggleMagnet", InputActionType.Button);

    private float turnAngle;
    private float raiseAngle;
    private Magnet magnetComponent;

    private Collider[] rotatorColliders;
    private Collider[] extenderColliders;
    private readonly Collider[] overlapBuffer = new Collider[32];

    // Starting pose, in the Crane root's local space
    private Vector3 basePivot;
    private Vector3 elbowPivot;
    private Vector3 raiseAxis;
    private Vector3 rotatorStartPosition;
    private Vector3 extenderStartPosition;
    private Quaternion rotatorStartRotation;
    private Quaternion extenderStartRotation;

    // Called by Unity when the component is added in the editor
    private void Reset()
    {
        AddDefaultBindings();
    }

    private void Awake()
    {
        AddDefaultBindings();

        if (craneRotator == null || craneExtender == null || magnet == null)
        {
            Debug.LogError("CraneController: assign Crane Rotator, Crane Extender and Magnet in the Inspector.", this);
            enabled = false;
            return;
        }

        if (!craneRotator.TryGetComponent(out HingeJoint baseHinge) || !craneExtender.TryGetComponent(out HingeJoint elbowHinge))
        {
            Debug.LogError("CraneController: Crane Rotator and Crane Extender both need a HingeJoint.", this);
            enabled = false;
            return;
        }

        if (!magnet.TryGetComponent(out magnetComponent))
            Debug.LogWarning("CraneController: the Magnet object has no Magnet component, so Space does nothing.", this);

        craneRotator.isKinematic = true;
        craneExtender.isKinematic = true;

        rotatorColliders = craneRotator.GetComponentsInChildren<Collider>();
        extenderColliders = craneExtender.GetComponentsInChildren<Collider>();

        StoreStartingPose(baseHinge, elbowHinge);
    }

    private void OnEnable()
    {
        craneMove.Enable();
        toggleMagnet.Enable();
        toggleMagnet.performed += OnToggleMagnet;
    }

    private void OnDisable()
    {
        toggleMagnet.performed -= OnToggleMagnet;
        toggleMagnet.Disable();
        craneMove.Disable();
    }

    private void FixedUpdate()
    {
        Vector2 input = isControlled ? craneMove.ReadValue<Vector2>() : Vector2.zero;
        float raiseInput = invertTilt ? -input.y : input.y;

        float newTurn = Mathf.Clamp(turnAngle + input.x * turnSpeed * Time.fixedDeltaTime, -maxTurnAngle, maxTurnAngle);
        float newRaise = Mathf.Clamp(raiseAngle + raiseInput * tiltSpeed * Time.fixedDeltaTime, -maxLowerAngle, maxRaiseAngle);

        bool turning = !Mathf.Approximately(newTurn, turnAngle);
        bool raising = !Mathf.Approximately(newRaise, raiseAngle);
        if (turning || raising)
        {
            float currentDepth = GetPenetration(turnAngle, raiseAngle);

            // Try the full move first, then each axis alone, so the arm can slide along a wall
            if (IsFree(newTurn, newRaise, currentDepth))
            {
                turnAngle = newTurn;
                raiseAngle = newRaise;
            }
            else if (turning && IsFree(newTurn, raiseAngle, currentDepth))
            {
                turnAngle = newTurn;
            }
            else if (raising && IsFree(turnAngle, newRaise, currentDepth))
            {
                raiseAngle = newRaise;
            }
        }

        ApplyPose();
    }

    /// <summary>Lets other scripts give or take away control of the crane. It holds its pose while not controlled.</summary>
    public void SetControlled(bool controlled)
    {
        isControlled = controlled;
    }

    private void OnToggleMagnet(InputAction.CallbackContext context)
    {
        if (isControlled && magnetComponent != null)
            magnetComponent.Toggle();
    }

    private void StoreStartingPose(HingeJoint baseHinge, HingeJoint elbowHinge)
    {
        Transform rotator = craneRotator.transform;
        Transform extender = craneExtender.transform;
        Quaternion toLocal = Quaternion.Inverse(transform.rotation);

        rotatorStartPosition = transform.InverseTransformPoint(rotator.position);
        rotatorStartRotation = toLocal * rotator.rotation;
        extenderStartPosition = transform.InverseTransformPoint(extender.position);
        extenderStartRotation = toLocal * extender.rotation;

        basePivot = transform.InverseTransformPoint(rotator.TransformPoint(baseHinge.anchor));
        elbowPivot = transform.InverseTransformPoint(extender.TransformPoint(elbowHinge.anchor));

        // Use the elbow's hinge axis, flipped if needed so that a positive angle always raises the magnet end
        raiseAxis = (toLocal * extender.TransformDirection(elbowHinge.axis)).normalized;
        Vector3 elbowToMagnet = transform.InverseTransformPoint(magnet.position) - elbowPivot;
        if (Vector3.Dot(raiseAxis, Vector3.Cross(elbowToMagnet, Vector3.up)) < 0f)
            raiseAxis = -raiseAxis;
    }

    private void ApplyPose()
    {
        GetWorldPose(turnAngle, raiseAngle, out Vector3 rotatorPosition, out Quaternion rotatorRotation,
            out Vector3 extenderPosition, out Quaternion extenderRotation);

        craneRotator.MovePosition(rotatorPosition);
        craneRotator.MoveRotation(rotatorRotation);
        craneExtender.MovePosition(extenderPosition);
        craneExtender.MoveRotation(extenderRotation);
    }

    private void GetWorldPose(float turnDegrees, float raiseDegrees,
        out Vector3 rotatorPosition, out Quaternion rotatorRotation,
        out Vector3 extenderPosition, out Quaternion extenderRotation)
    {
        Quaternion turn = Quaternion.AngleAxis(turnDegrees, Vector3.up);
        Quaternion raise = Quaternion.AngleAxis(raiseDegrees, raiseAxis);

        // Rotator: turn around the base
        rotatorPosition = transform.TransformPoint(basePivot + turn * (rotatorStartPosition - basePivot));
        rotatorRotation = transform.rotation * turn * rotatorStartRotation;

        // Extender: raise/lower around the elbow first, then turn around the base together with the rotator
        Vector3 raisedPosition = elbowPivot + raise * (extenderStartPosition - elbowPivot);
        extenderPosition = transform.TransformPoint(basePivot + turn * (raisedPosition - basePivot));
        extenderRotation = transform.rotation * turn * raise * extenderStartRotation;
    }

    // A move is allowed if it ends up clear, or at least no deeper in than the arm already is,
    // so the arm can always back out of a wall it started inside.
    private bool IsFree(float turnDegrees, float raiseDegrees, float currentDepth)
    {
        float depth = GetPenetration(turnDegrees, raiseDegrees);
        return depth <= blockTolerance || depth <= currentDepth;
    }

    // Deepest overlap between the arm, placed at the given angles, and any solid collider
    private float GetPenetration(float turnDegrees, float raiseDegrees)
    {
        GetWorldPose(turnDegrees, raiseDegrees, out Vector3 rotatorPosition, out Quaternion rotatorRotation,
            out Vector3 extenderPosition, out Quaternion extenderRotation);

        return Mathf.Max(
            GetPenetration(rotatorColliders, craneRotator.transform, rotatorPosition, rotatorRotation),
            GetPenetration(extenderColliders, craneExtender.transform, extenderPosition, extenderRotation));
    }

    private float GetPenetration(Collider[] partColliders, Transform part, Vector3 partPosition, Quaternion partRotation)
    {
        float deepest = 0f;
        Quaternion toPartLocal = Quaternion.Inverse(part.rotation);

        foreach (Collider partCollider in partColliders)
        {
            if (!partCollider.enabled || partCollider.isTrigger)
                continue;

            // Where this collider would be if its part were at the given pose
            Transform colliderTransform = partCollider.transform;
            Vector3 position = partPosition + partRotation * (toPartLocal * (colliderTransform.position - part.position));
            Quaternion rotation = partRotation * (toPartLocal * colliderTransform.rotation);

            // A sphere around the collider's bounds, moved to the new pose, finds everything it could touch
            Bounds bounds = partCollider.bounds;
            Vector3 boundsOffset = Quaternion.Inverse(colliderTransform.rotation) * (bounds.center - colliderTransform.position);
            Vector3 searchCenter = position + rotation * boundsOffset;

            int count = Physics.OverlapSphereNonAlloc(searchCenter, bounds.extents.magnitude, overlapBuffer,
                blockingLayers, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                Collider other = overlapBuffer[i];
                if (!IsSolid(other))
                    continue;

                if (Physics.ComputePenetration(partCollider, position, rotation,
                        other, other.transform.position, other.transform.rotation,
                        out _, out float distance))
                {
                    deepest = Mathf.Max(deepest, distance);
                }
            }
        }

        return deepest;
    }

    private bool IsSolid(Collider other)
    {
        // The crane's own colliders (root, rotator, extender, magnet) never block it
        if (other.transform.IsChildOf(transform))
            return false;

        Rigidbody otherBody = other.attachedRigidbody;
        return otherBody == null || otherBody.isKinematic;
    }

    private void AddDefaultBindings()
    {
        if (craneMove.bindings.Count == 0)
        {
            // mode=1 (Digital) keeps full speed on both axes when two keys are held
            craneMove.AddCompositeBinding("2DVector(mode=1)")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
        }

        if (toggleMagnet.bindings.Count == 0)
            toggleMagnet.AddBinding("<Keyboard>/space");
    }
}
