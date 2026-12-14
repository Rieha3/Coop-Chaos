using UnityEngine;

public class Gravity : MonoBehaviour
{
    [SerializeField] private Rigidbody targetRb;
    [SerializeField] private float force;
    [SerializeField] private Vector3 forcePoint;

    void FixedUpdate()
    {
        if(targetRb != null)
        {
            targetRb.AddForceAtPosition(Vector3.down * force, transform.position - forcePoint, ForceMode.Force);
        }
    }
}
