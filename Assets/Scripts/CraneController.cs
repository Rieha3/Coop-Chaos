using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Keyboard-controlled crane. Goes on the Crane root object.
/// A/D turns the whole arm left/right, W/S raises/lowers the magnet end of the extender.
/// The rotator and extender are moved kinematically; the magnet stays dynamic and hangs from its own HingeJoint.
/// All angles are relative to the pose the crane has when the scene starts, and to the Crane root,
/// so the root can be mounted on something that moves.
/// </summary>
public class CraneController : MonoBehaviour
{
    [Header("Crane parts")]
    [Tooltip("Needs a HingeJoint. Its anchor is the point the arm turns around.")]
    [SerializeField] private Rigidbody craneRotator;
    [Tooltip("Needs a HingeJoint. Its anchor is the elbow, which stays attached to the rotator.")]
    [SerializeField] private Rigidbody craneExtender;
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

    [Header("Input")]
    [SerializeField] private bool isControlled = true;
    [Tooltip("X = turn, Y = raise/lower. Filled with WASD if left empty.")]
    [SerializeField] private InputAction craneMove = new InputAction("CraneMove", InputActionType.Value, expectedControlType: "Vector2");

    [Header("Collisions")]
    [Tooltip("Colliders the crane should pass through, e.g. the robot it is mounted on.")]
    [SerializeField] private Collider[] ignoredColliders;

    private float turnAngle;
    private float raiseAngle;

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

        craneRotator.isKinematic = true;
        craneExtender.isKinematic = true;

        StoreStartingPose(baseHinge, elbowHinge);
        IgnoreCollisions();
    }

    private void OnEnable()
    {
        craneMove.Enable();
    }

    private void OnDisable()
    {
        craneMove.Disable();
    }

    private void FixedUpdate()
    {
        Vector2 input = isControlled ? craneMove.ReadValue<Vector2>() : Vector2.zero;
        float raiseInput = invertTilt ? -input.y : input.y;

        turnAngle = Mathf.Clamp(turnAngle + input.x * turnSpeed * Time.fixedDeltaTime, -maxTurnAngle, maxTurnAngle);
        raiseAngle = Mathf.Clamp(raiseAngle + raiseInput * tiltSpeed * Time.fixedDeltaTime, -maxLowerAngle, maxRaiseAngle);

        ApplyPose();
    }

    /// <summary>Lets other scripts give or take away control of the crane. It holds its pose while not controlled.</summary>
    public void SetControlled(bool controlled)
    {
        isControlled = controlled;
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
        Quaternion turn = Quaternion.AngleAxis(turnAngle, Vector3.up);
        Quaternion raise = Quaternion.AngleAxis(raiseAngle, raiseAxis);

        // Rotator: turn around the base
        Vector3 rotatorPosition = basePivot + turn * (rotatorStartPosition - basePivot);
        MovePart(craneRotator, rotatorPosition, turn * rotatorStartRotation);

        // Extender: raise/lower around the elbow first, then turn around the base together with the rotator
        Vector3 raisedPosition = elbowPivot + raise * (extenderStartPosition - elbowPivot);
        Vector3 extenderPosition = basePivot + turn * (raisedPosition - basePivot);
        MovePart(craneExtender, extenderPosition, turn * raise * extenderStartRotation);
    }

    private void MovePart(Rigidbody part, Vector3 localPosition, Quaternion localRotation)
    {
        part.MovePosition(transform.TransformPoint(localPosition));
        part.MoveRotation(transform.rotation * localRotation);
    }

    private void IgnoreCollisions()
    {
        if (ignoredColliders == null)
            return;

        foreach (Collider craneCollider in GetComponentsInChildren<Collider>())
        {
            foreach (Collider ignored in ignoredColliders)
            {
                if (ignored != null && ignored != craneCollider)
                    Physics.IgnoreCollision(craneCollider, ignored);
            }
        }
    }

    private void AddDefaultBindings()
    {
        if (craneMove.bindings.Count > 0)
            return;

        // mode=1 (Digital) keeps full speed on both axes when two keys are held
        craneMove.AddCompositeBinding("2DVector(mode=1)")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");
    }
}
