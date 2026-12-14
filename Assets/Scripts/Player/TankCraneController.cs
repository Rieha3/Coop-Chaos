using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Keyboard-controlled tank crane. A copy of CraneController for the tank prototype, where the whole turret
/// (booms included) is the part that turns, and the magnet hangs from a CraneRope instead of a rigid arm.
/// Goes on the tank's root object (the wrapper with clean Unity axes); "up" for turning is that object's up.
/// A/D turns the turret, W winds the rope in (magnet up), S lets it out (magnet down), Space toggles the magnet.
/// The turret is moved kinematically, relative to this object, so it keeps working while the tank drives.
/// The turret stops when it would move into a solid collider: one without a Rigidbody, or with a kinematic one.
/// Objects with a non-kinematic Rigidbody are pushed instead.
/// </summary>
public class TankCraneController : MonoBehaviour
{
    [Header("Crane parts")]
    [Tooltip("The turret with the booms. Needs a Rigidbody, which is made kinematic. It turns around its own pivot.")]
    [SerializeField] private Rigidbody turret;
    [Tooltip("The rope the magnet hangs from. W/S changes its length; Space toggles the Magnet component on its magnet.")]
    [SerializeField] private CraneRope rope;

    [Header("Turning (A/D)")]
    [Tooltip("Degrees per second.")]
    [SerializeField, Min(0f)] private float turnSpeed = 45f;
    [Tooltip("Off: the turret can turn all the way around. On: it stops at Max Turn Angle to each side.")]
    [SerializeField] private bool limitTurning = false;
    [Tooltip("Only used when Limit Turning is on. How far the turret can turn to EACH side of its starting direction, in degrees.")]
    [SerializeField, Range(0f, 180f)] private float maxTurnAngle = 90f;

    [Header("Winch (W/S)")]
    [Tooltip("How fast the rope is wound in or let out, in units per second.")]
    [SerializeField, Min(0f)] private float winchSpeed = 3f;
    [Tooltip("Swaps W and S.")]
    [SerializeField] private bool invertWinch = false;

    [Header("Blocking")]
    [Tooltip("Layers whose solid colliders stop the turret. The tank's own colliders are always skipped.")]
    [SerializeField] private LayerMask blockingLayers = ~0;
    [Tooltip("How deep, in units, the turret may sink into a solid collider before it counts as blocked.")]
    [SerializeField, Min(0f)] private float blockTolerance = 0.01f;

    [Header("Input")]
    [SerializeField] private bool isControlled = true;
    [Tooltip("X = turn, Y = winch. Filled with WASD if left empty.")]
    [SerializeField] private InputAction craneMove = new InputAction("CraneMove", InputActionType.Value, expectedControlType: "Vector2");
    [Tooltip("Turns the magnet on/off. Filled with Space if left empty.")]
    [SerializeField] private InputAction toggleMagnet = new InputAction("ToggleMagnet", InputActionType.Button);

    private float turnAngle;
    private Magnet magnetComponent;

    private Collider[] turretColliders;
    private readonly Collider[] overlapBuffer = new Collider[32];

    // Starting pose, in this object's local space
    private Vector3 turretStartPosition;
    private Quaternion turretStartRotation;

    // Called by Unity when the component is added in the editor
    private void Reset()
    {
        AddDefaultBindings();
    }

    private void Awake()
    {
        AddDefaultBindings();

        if (turret == null)
        {
            Debug.LogError("TankCraneController: assign the Turret in the Inspector.", this);
            enabled = false;
            return;
        }

        if (rope == null)
            Debug.LogWarning("TankCraneController: no Rope assigned, so W/S and Space do nothing.", this);
        else if (rope.Magnet == null || !rope.Magnet.TryGetComponent(out magnetComponent))
            Debug.LogWarning("TankCraneController: the rope's magnet has no Magnet component, so Space does nothing.", this);

        turret.isKinematic = true;
        turretColliders = turret.GetComponentsInChildren<Collider>();

        IgnoreCollisionsWithOwnBody();

        turretStartPosition = transform.InverseTransformPoint(turret.position);
        turretStartRotation = Quaternion.Inverse(transform.rotation) * turret.rotation;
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

        // Turning
        float newTurn = turnAngle + input.x * turnSpeed * Time.fixedDeltaTime;
        if (limitTurning)
            newTurn = Mathf.Clamp(newTurn, -maxTurnAngle, maxTurnAngle);

        if (!Mathf.Approximately(newTurn, turnAngle) && IsFree(newTurn, GetPenetration(turnAngle)))
        {
            // Without a limit, keep the angle between -180 and 180 so it never grows without end
            turnAngle = limitTurning ? newTurn : Mathf.DeltaAngle(0f, newTurn);
        }

        ApplyPose();

        // Winch: W (positive Y) winds the rope in, so the magnet goes up
        float winchInput = invertWinch ? -input.y : input.y;
        if (rope != null && winchInput != 0f)
            rope.ChangeLength(-winchInput * winchSpeed * Time.fixedDeltaTime);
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

    // The turret overlaps the hull where it sits on it. Once the tank gets a non-kinematic Rigidbody,
    // they would push each other apart, so the turret ignores every other collider of the tank.
    private void IgnoreCollisionsWithOwnBody()
    {
        foreach (Collider ownCollider in GetComponentsInChildren<Collider>())
        {
            if (ownCollider.transform.IsChildOf(turret.transform))
                continue;

            foreach (Collider turretCollider in turretColliders)
                Physics.IgnoreCollision(ownCollider, turretCollider);
        }
    }

    private void ApplyPose()
    {
        GetWorldPose(turnAngle, out Vector3 turretPosition, out Quaternion turretRotation);
        turret.MovePosition(turretPosition);
        turret.MoveRotation(turretRotation);
    }

    private void GetWorldPose(float turnDegrees, out Vector3 turretPosition, out Quaternion turretRotation)
    {
        // The turret turns around its own pivot, so only its rotation changes; its position just follows this object
        Quaternion turn = Quaternion.AngleAxis(turnDegrees, Vector3.up);
        turretPosition = transform.TransformPoint(turretStartPosition);
        turretRotation = transform.rotation * turn * turretStartRotation;
    }

    // A move is allowed if it ends up clear, or at least no deeper in than the turret already is,
    // so the turret can always back out of a wall it started inside.
    private bool IsFree(float turnDegrees, float currentDepth)
    {
        float depth = GetPenetration(turnDegrees);
        return depth <= blockTolerance || depth <= currentDepth;
    }

    // Deepest overlap between the turret, placed at the given angle, and any solid collider
    private float GetPenetration(float turnDegrees)
    {
        GetWorldPose(turnDegrees, out Vector3 turretPosition, out Quaternion turretRotation);
        return GetPenetration(turretColliders, turret.transform, turretPosition, turretRotation);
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
        // The tank's own colliders (hull, treads, turret) never block it.
        // The magnet and whatever it holds are dynamic, so they get pushed rather than block.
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
