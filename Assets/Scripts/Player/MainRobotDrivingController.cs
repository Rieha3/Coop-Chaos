using Assets.Scripts.Debug;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class MainRobotDrivingController : MonoBehaviour
{
    public Transform gravityTarget;
    private Rigidbody rb;

    public InputAction leftClick;
    public InputAction rightClick;
    public InputAction mouseScroll;

    public float gear = 1;
    public float power = 15000f;
    public float torque = 500f;
    public float gravity = 9.81f;

    public bool autoOrient = false;
    public float autoOrientSpeed = 1f;

    public Wheel[] leftWheels;
    public Wheel[] rightWheels;

    public Wheel leftFrontWheel;
    public Wheel rightFrontWheel;
    public Wheel leftRearWheel;
    public Wheel rightRearWheel;

    public bool leftTurn = false;
    public bool rightTurn = false;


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
        rb = GetComponent<Rigidbody>();
        leftClick.Enable();
        rightClick.Enable();
        mouseScroll.Enable();
    }

    void Update() 
    {
        Vector3 diff = transform.position - gravityTarget.position;
        if(autoOrient)
            AutoOrient(-diff);
    }

    void FixedUpdate()
    {
        ProcessForces();
        ProcessGravity();
    }
    void ProcessForces()
    {
        if (leftTurn && rightTurn)
        {
            Vector3 force = new Vector3(0f, 0f, (1 * gear) * power);
            rb.AddRelativeForce(force);
            foreach (Wheel w in leftWheels)
            {
                w.Steer(0);
                w.Accelerate((1 * gear) * power);
                w.UpdatePosition();
            }
            foreach (Wheel w in rightWheels)
            {
                w.Steer(0);
                w.Accelerate((1 * gear) * power);
                w.UpdatePosition();
            }
            return;
        }
        if(leftTurn && !rightTurn)
        {
            Vector3 rforce = new Vector3(0f, (1 * gear) * torque, 0f);
            rb.AddRelativeTorque(rforce);
            WheelForce(leftFrontWheel, 1, 1);
            WheelForce(rightFrontWheel, -1, -1);
            WheelForce(leftRearWheel, -1, 1);
            WheelForce(rightRearWheel, 1, -1);
        }
        if(rightTurn && !leftTurn)
        {
            Vector3 rforce = new Vector3(0f, (-1 * gear) * torque, 0f);
            rb.AddRelativeTorque(rforce);
            WheelForce(leftFrontWheel, 1, -1);
            WheelForce(rightFrontWheel, -1, 1);
            WheelForce(leftRearWheel, -1, -1);
            WheelForce(rightRearWheel, 1, 1);
        }

        if(!leftTurn && !rightTurn)
        {
            foreach (Wheel w in leftWheels)
            {
                w.Steer(0);
                w.Accelerate(0);
                w.UpdatePosition();
            }
            foreach (Wheel w in rightWheels)
            {
                w.Steer(0);
                w.Accelerate(0);
                w.UpdatePosition();
            }
        }
    }

    private void WheelForce(Wheel w, float steer, float dir)
    {
        w.Steer(steer);
        w.Accelerate((dir * gear) * power);
        w.UpdatePosition();
    }

    void ProcessGravity()
    {
        Vector3 diff = transform.position - gravityTarget.position;
        rb.AddForce(-diff.normalized * gravity * (rb.mass));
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
    void ProcessGearInput(InputAction.CallbackContext ctx)
    {
        if(ctx.performed)
        {
            float input = ctx.ReadValue<float>();

            if (input < 0 && gear == 1)
                gear = -1;
            else if (input > 0 && gear == -1)
                gear = 1;
            else
                gear = Mathf.Clamp(gear += input, -1, 2);
        }
    }
}