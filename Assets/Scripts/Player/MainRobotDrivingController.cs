using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class MainRobotDrivingController : MonoBehaviour, IInit
{
    //public Transform gravityTarget;
    [HideInInspector] public Rigidbody rb;

    public InputAction leftClick;
    public InputAction rightClick;
    public InputAction mouseScroll;

    public int gearIndex = 1;
    public int maxGear = 3;
    public float power = 15000f;
    public float torque = 500f;
    public float stopForce = 0.5f;
    public float fullTurnSpeedThreshold = 15f;
    public float gravity = 9.81f;

    public float angularVelocityGearMod = 1.5f;
    public float linearVelocityGearMod = 1.25f;

    public float minAngularVelocity = 2f;
    public float maxAngularVelocity = 3.5f;
    public float maxLinearVelocity = 45f;

    public bool autoOrient = false;
    public float autoOrientSpeed = 1f;

    [SerializeField] private List<Gear> gears = new();

    public Wheel[] leftWheels;
    public Wheel[] rightWheels;

    public Wheel leftFrontWheel;
    public Wheel rightFrontWheel;
    public Wheel leftRearWheel;
    public Wheel rightRearWheel;


    [SerializeField] private TrackAnimation leftTrackAnim;
    [SerializeField] private TrackAnimation rightTrackAnim;


    public bool readyToChange = false;
    public bool leftTurn = false;
    public bool rightTurn = false;

    public bool isGrounded;


    private void OnEnable()
    {
        leftClick.started += ProcessLeftClickInput;
        leftClick.canceled += ProcessLeftClickInput;

        rightClick.started += ProcessRightClickInput;
        rightClick.canceled += ProcessRightClickInput;

        mouseScroll.performed += ProcessGearInput;
    }
    private void OnDisable()
    {
        leftClick.started -= ProcessLeftClickInput;
        leftClick.canceled -= ProcessLeftClickInput;

        rightClick.started -= ProcessRightClickInput;
        rightClick.canceled -= ProcessRightClickInput;

        mouseScroll.performed -= ProcessGearInput;
    }

    void Start()
    {
        maxGear = gears.Count - 1;
        rb = GetComponent<Rigidbody>();
        leftClick.Enable();
        rightClick.Enable();
        mouseScroll.Enable();
    }
    void Update() 
    {
        //Vector3 diff = transform.position - gravityTarget.position;
        //if(autoOrient)
        //    AutoOrient(-diff);
    }
    void FixedUpdate()
    {
        ProcessForces();
        ProcessGravity();
    }
    private bool IsGrounded()
    {
        foreach (var wheel in leftWheels)
        {
            if (wheel.IsGrounded())
            {
                isGrounded = true;
                return true;
            }
        }
        foreach (var wheel in rightWheels)
        {
            if (wheel.IsGrounded())
            {
                isGrounded = true;
                return true;
            }
        }
        isGrounded = false;
        return false;
    }
    void ProcessForces()
    {
        if (IsGrounded())
            rb.maxLinearVelocity = gears[gearIndex].maxLinearVelocity;
        else
            rb.maxLinearVelocity = 9999999;

        rb.maxAngularVelocity = gears[gearIndex].maxAngularVelocity;

        float speed = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z).magnitude;

        if (leftTurn && rightTurn)
        {
            AnimateTracks(1, 1, gears[gearIndex].gear);
            if (speed < gears[gearIndex].maxLinearVelocity)
            {
                WheelForce(leftFrontWheel, 0, 1);
                WheelForce(rightFrontWheel, 0, 1);
                WheelForce(leftRearWheel, 0, 1);
                WheelForce(rightRearWheel, 0, 1);
            }
            return;
        }

        if(leftTurn && !rightTurn)
        {
            AnimateTracks(1, -1, gears[gearIndex].gear);

            if (speed > fullTurnSpeedThreshold)
            {
                //rb.AddRelativeTorque(rforce);
                WheelForce(leftFrontWheel, 1, 1);
                WheelForce(rightFrontWheel, 1, 1);
                WheelForce(leftRearWheel, 0, 0);
                WheelForce(rightRearWheel, 0, 0);
            }
            else
            {
                //rb.AddRelativeTorque(rforce);
                rb.maxAngularVelocity = gears[gearIndex].maxAngularVelocity / 1.5f;
                WheelForce(leftFrontWheel, 1, 0.5f);
                WheelForce(rightFrontWheel, -1, -0.5f);
                WheelForce(leftRearWheel, -1, 0.5f);
                WheelForce(rightRearWheel, 1, -0.5f);
            }

        }
        else if(rightTurn && !leftTurn)
        {
            AnimateTracks(-1, 1, gears[gearIndex].gear);
            if (speed > fullTurnSpeedThreshold)
            {
                //rb.AddRelativeTorque(rforce);
                WheelForce(leftFrontWheel, -1, 1);
                WheelForce(rightFrontWheel, -1, 1);
                WheelForce(leftRearWheel, 0, 0);
                WheelForce(rightRearWheel, 0, 0);
            }
            else
            {
                //rb.AddRelativeTorque(rforce);
                rb.maxAngularVelocity = gears[gearIndex].maxAngularVelocity / 1.5f;
                WheelForce(leftFrontWheel, 1, -0.5f);
                WheelForce(rightFrontWheel, -1, 0.5f);
                WheelForce(leftRearWheel, -1, -0.5f);
                WheelForce(rightRearWheel, 1, 0.5f);
            }
        }
        else if(speed > 1 && !leftTurn && !rightTurn)
        {
            rb.AddForce(-transform.forward * 5000);
            AnimateTracks(1, 1, gears[gearIndex].gear);
            foreach (Wheel w in leftWheels)
            {
                w.Steer(0);
                w.Brake();
                w.UpdatePosition(false);
            }
            foreach (Wheel w in rightWheels)
            {
                w.Steer(0);
                w.Brake();
                w.UpdatePosition(false);
            }
        }
        else
        {
            AnimateTracks(0, 0, 0);
            foreach (Wheel w in leftWheels)
            {
                w.Steer(0);
                w.Brake();
                w.UpdatePosition(false);
            }
            foreach (Wheel w in rightWheels)
            {
                w.Steer(0);
                w.Brake();
                w.UpdatePosition(false);
            }
        }
        //if(!leftTurn && !rightTurn)
        //{
        //    if(speed > 0)
        //    {
        //        foreach (Wheel w in leftWheels)
        //        {
        //            w.Steer(0);
        //            w.Brake();
        //            w.UpdatePosition();
        //        }
        //        foreach (Wheel w in rightWheels)
        //        {
        //            w.Steer(0);
        //            w.Brake();
        //            w.UpdatePosition();
        //        }
        //    }
        //    else
        //    {
        //        foreach (Wheel w in leftWheels)
        //        {
        //            w.Steer(0);
        //            w.Brake();
        //            w.UpdatePosition();
        //        }
        //        foreach (Wheel w in rightWheels)
        //        {
        //            w.Steer(0);
        //            w.Brake();
        //            w.UpdatePosition();
        //        }
        //    }
        //}
    }
    private void WheelForce(Wheel w, float dir, float force)
    {
        w.Steer(dir);
        w.Accelerate((force * gears[gearIndex].powerModifier) * power);
        w.UpdatePosition(false);
    }
    void ProcessGravity()
    {
        //Vector3 diff = transform.position - gravityTarget.position;
        rb.AddForce(Vector3.down * gravity * (rb.mass));
    }
    void AutoOrient(Vector3 down)
    {
        Quaternion orientationDirection = Quaternion.FromToRotation(-transform.up, down) * transform.rotation;
        transform.rotation = Quaternion.Slerp(transform.rotation, orientationDirection, autoOrientSpeed * Time.deltaTime);
    }
    void ProcessLeftClickInput(InputAction.CallbackContext ctx)
    {
        if (ctx.started)
        {
            leftTurn = true;
        }
        else if(ctx.canceled)
        {
            leftTurn = false;
        }
    }
    void ProcessRightClickInput(InputAction.CallbackContext ctx)
    {
        if (ctx.started)
        {
            rightTurn = true;
        }
        else if (ctx.canceled)
        {
            rightTurn = false;
        }
    }
    private void AnimateTracks(float leftDir,  float rightDir, float gearMod)
    {
        leftTrackAnim.direction = leftDir * gearMod;
        rightTrackAnim.direction = rightDir * gearMod;
    }
    void ProcessGearInput(InputAction.CallbackContext ctx)
    {
        if(ctx.performed)
        {
            float input = ctx.ReadValue<float>();
            gearIndex = Mathf.Clamp(gearIndex += Mathf.RoundToInt(input), 0, maxGear);
        }
    }
    public void ReadyDrone(InputAction.CallbackContext ctx)
    {
        if (ctx.performed)
            readyToChange = !readyToChange;
    }
    public void Init()
    {
        Debugger.Log(this.name + " initialized");
    }
}
