using System.Collections.Generic;
using UnityEngine;

public class Magnet : MonoBehaviour
{
    public ContactFilter2D contactFilter;
    public float magnetPullStrength = 20f;
    public float magnetPullRadius = 20f;
    public bool shouldDeactivatePulledObj = false;
    public bool lockXAxis = false;
    public bool lockYAxis = false;

    private void Update()
    {
        Collider[] cols = Physics.OverlapSphere(transform.position, magnetPullRadius, LayerMask.GetMask("Pickup"));
        if (cols.Length > 0)
        {
            foreach (Collider col in cols)
            {
                if (col == null)
                    continue;
                if (col.TryGetComponent<IMagnetizable>(out IMagnetizable magnetizable))
                {
                    magnetizable.PullToMagnet(this);
                }
            }
        }
    }
    public void OnDrawGizmos()
    {
        Gizmos.color = Color.purple;
        Gizmos.DrawWireSphere(transform.position, magnetPullRadius);
    }

}
