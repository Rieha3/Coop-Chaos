using Assets.Scripts.Debug;
using Assets.Scripts.Events;
using UnityEngine;
using UnityEngine.InputSystem;

public class Player : MonoBehaviour
{

    public InputAction move;
    public InputAction jump;
    private Rigidbody rigidbody;
    private Camera camera;

    public float moveSpeed = 3;
    public float jumpForce = 3;
    public float gravityForce = 3;

    public bool isGrounded = true;

    private float gravity = 0;


    private void OnEnable()
    {
        Debugger.Log("Test 1 enable");

        jump.performed += Jump;
    }
    private void OnDisable()
    {
        jump.performed -= Jump;
    }

    private void Awake()
    {
        camera = Camera.main;
        rigidbody = GetComponent<Rigidbody>();
        move.Enable();
        jump.Enable();
        Debugger.Log("Test 0 awake");
    }
    void Start()
    {
        Debugger.Log("Test 2 start");
        EventHandler.RegisterToEvent();
    }

    private void FixedUpdate()
    {
        if (Keyboard.current.enterKey.wasPressedThisFrame)
        {
            Debugger.Log("kaka1");
            Debugger.Log("kaka2", DebugType.Normal);

            Debugger.Log("kakaC", DebugType.Collision);
            Debugger.Log("kakaA", DebugType.Animation);
        }

        transform.rotation = Quaternion.Euler(0, camera.transform.eulerAngles.y, 0);

        Vector2 moveInput = move.ReadValue<Vector2>();


        if (moveInput != Vector2.zero)
        {
            rigidbody.AddForce((transform.forward * moveInput.y + transform.right * moveInput.x) * moveSpeed, ForceMode.VelocityChange);
            Debug.Log(moveInput);
        }

        if(!isGrounded)
        {
            rigidbody.AddForce(-transform.up * gravityForce * Time.deltaTime, ForceMode.Acceleration);
        }
        else
        {
            gravity = 0;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        isGrounded = true;
    }
    private void OnCollisionExit(Collision collision)
    {
        isGrounded = false;
        gravity = 0;
    }

    private void Jump(InputAction.CallbackContext ctx)
    {
        if(ctx.performed && isGrounded)
        {
            rigidbody.AddForce(transform.up * jumpForce, ForceMode.Impulse);
            isGrounded = false;
        }
    }
}
