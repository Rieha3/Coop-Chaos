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

    [Tooltip("Whether the magnet is on when the scene starts.")]
    [SerializeField] private bool isOn = false;

    private Rigidbody body;
    private readonly HashSet<IMagnetizable> pulledThisStep = new HashSet<IMagnetizable>();
    private readonly HashSet<IMagnetizable> pulledSinceOn = new HashSet<IMagnetizable>();

    public bool IsOn => isOn;
    public Rigidbody Body => body;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
    }

    private void FixedUpdate()
    {
        if (!isOn)
            return;

        pulledThisStep.Clear();
        Collider[] cols = Physics.OverlapSphere(transform.position, magnetPullRadius, LayerMask.GetMask("Pickup"));
        foreach (Collider col in cols)
        {
            if (col == null)
                continue;

            // GetComponentInParent also finds the component when the collider sits on a child object.
            // The HashSet makes sure an object with several colliders is only pulled once per step.
            IMagnetizable magnetizable = col.GetComponentInParent<IMagnetizable>();
            if (magnetizable != null && pulledThisStep.Add(magnetizable))
            {
                magnetizable.PullToMagnet(this);
                pulledSinceOn.Add(magnetizable);
            }
        }
    }

    public void Toggle()
    {
        SetMagnetOn(!isOn);
    }

    public void SetMagnetOn(bool on)
    {
        if (isOn == on)
            return;

        isOn = on;
        if (!isOn)
            ReleaseAll();
    }

    private void OnDisable()
    {
        ReleaseAll();
    }

    private void ReleaseAll()
    {
        foreach (IMagnetizable magnetizable in pulledSinceOn)
        {
            // Skip objects that were destroyed while held
            if (magnetizable is Object unityObject && unityObject == null)
                continue;
            magnetizable.ReleaseFromMagnet(this);
        }
        pulledSinceOn.Clear();
    }

    public void OnDrawGizmos()
    {
        Gizmos.color = isOn ? Color.purple : Color.gray;
        Gizmos.DrawWireSphere(transform.position, magnetPullRadius);
    }
}
