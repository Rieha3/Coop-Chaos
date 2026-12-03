using UnityEngine;

/// <summary>
/// Put this on an object the crane magnet can pick up, on the same object as its collider or a parent of it.
/// The object needs a Rigidbody (add it manually) and must be on the "Pickup" layer.
/// It is pulled towards the magnet while in range and sticks once it touches the magnet.
/// </summary>
public class MagnetizableObject : MonoBehaviour, IMagnetizable
{
    private Rigidbody body;
    private Magnet currentMagnet;
    private FixedJoint holdJoint;

    public bool IsHeld => holdJoint != null;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        if (body == null)
            Debug.LogWarning($"MagnetizableObject on '{name}' has no Rigidbody, so the magnet can't move it. Add one.", this);
    }

    private void OnDisable()
    {
        Release();
    }

    public void PullToMagnet(Magnet magnet)
    {
        if (body == null || body.isKinematic || IsHeld)
            return;

        currentMagnet = magnet;

        // Acceleration, so heavy and light objects are pulled equally fast
        Vector3 toMagnet = magnet.transform.position - body.worldCenterOfMass;
        body.AddForce(toMagnet.normalized * magnet.magnetPullStrength, ForceMode.Acceleration);
    }

    public void ReleaseFromMagnet(Magnet magnet)
    {
        if (magnet == currentMagnet)
            Release();
    }

    private void OnCollisionEnter(Collision collision)
    {
        TryStick(collision);
    }

    private void OnCollisionStay(Collision collision)
    {
        TryStick(collision);
    }

    private void TryStick(Collision collision)
    {
        if (IsHeld || body == null || currentMagnet == null || !currentMagnet.IsOn)
            return;
        if (collision.rigidbody == null || collision.rigidbody != currentMagnet.Body)
            return;

        holdJoint = gameObject.AddComponent<FixedJoint>();
        holdJoint.connectedBody = currentMagnet.Body;
    }

    private void Release()
    {
        if (holdJoint != null)
            Destroy(holdJoint);

        holdJoint = null;
        currentMagnet = null;
    }
}
