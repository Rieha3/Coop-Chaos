using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Wheel : MonoBehaviour
{
    public bool powered = false;
    public float maxAngle = 90f;
    public float offset = 0f;

    private float turnAngle;
    private WheelCollider wcol;
    private Transform wmesh;

    [SerializeField] private List<Transform> wheelMeshList = new List<Transform>();

    private void Awake()
    {
        wcol = GetComponentInChildren<WheelCollider>();

        wmesh = transform.Find("mesh_Wheel");
    }
    private void Start()
    {
        wcol.ConfigureVehicleSubsteps(5f, 12, 15);
    }
    public void Steer(float steerInput)
    {
        turnAngle = steerInput * maxAngle + offset;
        wcol.steerAngle = turnAngle;
    }

    public void Accelerate(float powerInput)
    {
        if (!wcol.isGrounded)
        {
            wcol.motorTorque = 0;
            wcol.brakeTorque = 40000000;
        }
        else
            wcol.brakeTorque = 0;

        if (powered)
        {
            wcol.motorTorque = powerInput;
            if(powerInput != 0)
            {
                wcol.brakeTorque = 0;
            }
        }
    }

    public bool IsGrounded()
    {
        return wcol.isGrounded;
    }

    public void Brake()
    {
        wcol.brakeTorque = 1000000;
        wcol.motorTorque = 0;
    }
    public void UpdatePosition(bool updateRotation)
    {
        if (wheelMeshList.Count == 0)
            return;

        Vector3 pos = transform.position;
        Quaternion rot = transform.rotation;

        wcol.GetWorldPose(out pos, out rot);

        for (int i = 0; i < wheelMeshList.Count; i++)
        {
            if(wheelMeshList[i] != null)
            {
                Quaternion r = Quaternion.Euler(rot.eulerAngles.x, 0, 0);
                //Vector3 p = new Vector3(wheelMeshList[i].transform.position.x, transform.position.y, wheelMeshList[i].transform.position.z);

                //wheelMeshList[i].transform.position = p;
                wheelMeshList[i].transform.localRotation = r;


            }
        }
    }
}
