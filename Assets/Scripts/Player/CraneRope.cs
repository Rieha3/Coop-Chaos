using UnityEngine;

/// <summary>
/// Hangs a magnet (or any Rigidbody) from a crane on a rope that can go slack but never stretches.
/// Physics: on Awake a ConfigurableJoint is added to the magnet, tied to the Anchor point on the crane's body.
/// Its movement is limited to a sphere whose radius is the rope length, so the magnet swings freely inside it
/// and is held at the rope's full length. Changing the length (the winch) changes that sphere.
/// Look: the LineRenderer on this object draws the rope as a chain of points that sag under gravity when the rope
/// is slack and line up straight when it is taut. The drawn rope does not collide with anything.
/// Put this on its own object, not under the tank: the magnet must not be a child of anything that moves.
/// </summary>
[RequireComponent(typeof(LineRenderer))]
public class CraneRope : MonoBehaviour
{
    [Header("Ends")]
    [Tooltip("The Rigidbody the rope hangs from: the crane's turret.")]
    [SerializeField] private Rigidbody craneBody;
    [Tooltip("The point the rope hangs from. Make it a child of the Crane Body object so it turns with it.")]
    [SerializeField] private Transform anchor;
    [Tooltip("The Rigidbody hanging from the rope. The rope is tied to its pivot.")]
    [SerializeField] private Rigidbody magnet;

    [Header("Length")]
    [Tooltip("Shortest the winch can make the rope, in units. Keeps the magnet from being pulled into the crane.")]
    [SerializeField, Min(0.01f)] private float minLength = 1.5f;
    [Tooltip("Longest the winch can make the rope, in units.")]
    [SerializeField, Min(0.01f)] private float maxLength = 12f;
    [Tooltip("Rope length when the scene starts. 0 = the distance between the Anchor and the magnet as they are placed in the scene.")]
    [SerializeField, Min(0f)] private float startLength = 0f;

    [Header("Look")]
    [Tooltip("How many points the drawn rope has. More = a smoother curve when it sags.")]
    [SerializeField, Range(2, 64)] private int points = 16;
    [Tooltip("How many times per frame the drawn rope's points are pulled back to the right spacing. More = the rope looks less stretchy.")]
    [SerializeField, Range(1, 50)] private int stiffness = 20;
    [Tooltip("How quickly the drawn rope stops wobbling. 0 = it keeps swinging, 1 = it doesn't swing at all.")]
    [SerializeField, Range(0f, 1f)] private float wobbleDamping = 0.05f;

    private ConfigurableJoint joint;
    private LineRenderer line;
    private float length;
    private Vector3[] ropePoints;
    private Vector3[] previousPoints;

    /// <summary>Current rope length, in units.</summary>
    public float Length => length;
    public float MinLength => minLength;
    public float MaxLength => maxLength;
    /// <summary>The Rigidbody hanging from the rope.</summary>
    public Rigidbody Magnet => magnet;

    // Called by Unity when the component is added in the editor
    private void Reset()
    {
        LineRenderer lineRenderer = GetComponent<LineRenderer>();
        lineRenderer.useWorldSpace = true;
        lineRenderer.widthMultiplier = 0.08f;
        lineRenderer.positionCount = 0;
    }

    private void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.useWorldSpace = true;

        if (craneBody == null || anchor == null || magnet == null)
        {
            Debug.LogError("CraneRope: assign Crane Body, Anchor and Magnet in the Inspector.", this);
            enabled = false;
            return;
        }

        if (minLength > maxLength)
        {
            Debug.LogWarning("CraneRope: Min Length is longer than Max Length, so they were swapped.", this);
            (minLength, maxLength) = (maxLength, minLength);
        }

        float placedDistance = Vector3.Distance(anchor.position, magnet.position);
        length = Mathf.Clamp(startLength > 0f ? startLength : placedDistance, minLength, maxLength);

        CreateJoint();
        ResetDrawnRope();
    }

    /// <summary>Makes the rope longer (positive) or shorter (negative), within Min and Max Length.</summary>
    public void ChangeLength(float amount)
    {
        SetLength(length + amount);
    }

    /// <summary>Sets the rope length, within Min and Max Length.</summary>
    public void SetLength(float newLength)
    {
        newLength = Mathf.Clamp(newLength, minLength, maxLength);
        if (Mathf.Approximately(newLength, length))
            return;

        length = newLength;
        if (joint == null)
            return;

        joint.linearLimit = new SoftJointLimit { limit = length };

        // A magnet lying still may be asleep, and a sleeping body ignores the new limit until something wakes it
        magnet.WakeUp();
    }

    private void CreateJoint()
    {
        joint = magnet.gameObject.AddComponent<ConfigurableJoint>();
        joint.connectedBody = craneBody;

        // Tie the rope to the magnet's pivot and to the Anchor point, in the crane body's own space
        joint.autoConfigureConnectedAnchor = false;
        joint.anchor = Vector3.zero;
        joint.connectedAnchor = craneBody.transform.InverseTransformPoint(anchor.position);

        // Limited on all three axes = the magnet stays inside a sphere around the anchor (a rope that can't stretch)
        joint.xMotion = ConfigurableJointMotion.Limited;
        joint.yMotion = ConfigurableJointMotion.Limited;
        joint.zMotion = ConfigurableJointMotion.Limited;
        joint.angularXMotion = ConfigurableJointMotion.Free;
        joint.angularYMotion = ConfigurableJointMotion.Free;
        joint.angularZMotion = ConfigurableJointMotion.Free;
        joint.linearLimit = new SoftJointLimit { limit = length };

        // The magnet doesn't collide with the crane it hangs from; Min Length keeps it away from the booms
        joint.enableCollision = false;
    }

    private void LateUpdate()
    {
        if (ropePoints == null || ropePoints.Length != points)
            ResetDrawnRope();

        float deltaTime = Time.deltaTime;
        if (deltaTime > 0f)
            SimulateDrawnRope(deltaTime);

        line.positionCount = ropePoints.Length;
        line.SetPositions(ropePoints);
    }

    // Starts the drawn rope as a straight line from the anchor to the magnet
    private void ResetDrawnRope()
    {
        ropePoints = new Vector3[points];
        previousPoints = new Vector3[points];

        Vector3 start = anchor.position;
        Vector3 end = magnet.transform.position;
        for (int i = 0; i < points; i++)
        {
            ropePoints[i] = Vector3.Lerp(start, end, i / (points - 1f));
            previousPoints[i] = ropePoints[i];
        }
    }

    // Verlet rope: each inner point keeps moving the way it moved last frame and falls under gravity,
    // then all points are pulled back to their spacing. The two ends are pinned to the anchor and the magnet.
    private void SimulateDrawnRope(float deltaTime)
    {
        int last = ropePoints.Length - 1;
        Vector3 start = anchor.position;
        Vector3 end = magnet.transform.position;
        Vector3 fall = Physics.gravity * (deltaTime * deltaTime);

        for (int i = 1; i < last; i++)
        {
            Vector3 velocity = (ropePoints[i] - previousPoints[i]) * (1f - wobbleDamping);
            previousPoints[i] = ropePoints[i];
            ropePoints[i] += velocity + fall;
        }

        ropePoints[0] = start;
        ropePoints[last] = end;
        previousPoints[0] = start;
        previousPoints[last] = end;

        // When the magnet is at (or, for a moment, past) the full rope length the rope must be a straight line,
        // so the spacing is never shorter than the straight distance allows
        float spacing = Mathf.Max(length, Vector3.Distance(start, end)) / last;

        for (int round = 0; round < stiffness; round++)
        {
            for (int i = 0; i < last; i++)
            {
                bool firstPinned = i == 0;
                bool secondPinned = i + 1 == last;
                if (firstPinned && secondPinned)
                    continue;

                Vector3 between = ropePoints[i + 1] - ropePoints[i];
                float distance = between.magnitude;
                if (distance < 0.0001f)
                    continue;

                Vector3 correction = between * ((distance - spacing) / distance);
                if (firstPinned)
                {
                    ropePoints[i + 1] -= correction;
                }
                else if (secondPinned)
                {
                    ropePoints[i] += correction;
                }
                else
                {
                    ropePoints[i] += correction * 0.5f;
                    ropePoints[i + 1] -= correction * 0.5f;
                }
            }
        }
    }

    // Shows the shortest and longest rope around the anchor when this object is selected
    private void OnDrawGizmosSelected()
    {
        if (anchor == null)
            return;

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(anchor.position, minLength);
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(anchor.position, maxLength);
    }
}
