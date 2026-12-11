using System.Collections;
using System.Collections.Generic;
using System.Linq.Expressions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

public class MainRobotInput : MonoBehaviour
{
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private InputActionMap driverMap;
    [SerializeField] private InputActionMap operatorMap;

    [SerializeField] private Magnet magnet;

    public bool driverReadyToChange = false;
    public bool operatorReadyToChange = false;
    public bool showEmoteWheel = false;



    private void Start()
    {
        driverMap = inputActions.FindActionMap("RobotDriver");
        operatorMap = inputActions.FindActionMap("RobotOperator");

        //magnet = FindAnyObjectByType<Magnet>();

        driverMap.Enable();
        operatorMap.Enable();

    }

    public void SetPlayerControlMaps(EPlayer player)
    {
        switch (player)
        {
            case EPlayer.Player1:
                driverMap.Enable();
                operatorMap.Disable();
                break;
            case EPlayer.Player2:
                driverMap.Disable();
                operatorMap.Enable();
                break;
        }
    }
    public void OperatorInteract(InputAction.CallbackContext ctx)
    {
        if (ctx.performed)
        {

        }
    }

    public void ReadyDroneChange_Driver(InputAction.CallbackContext ctx)
    {
        if(ctx.canceled && !showEmoteWheel)
        {
            driverReadyToChange = !driverReadyToChange;
        }
    }
    public void ReadyDroneChange_Operator(InputAction.CallbackContext ctx)
    {
        if (ctx.performed)
        {
            operatorReadyToChange = !operatorReadyToChange;
        }
    }
    public void DriverEmote(InputAction.CallbackContext ctx)
    {
        if(ctx.started)
        {
            StartCoroutine(ShowEmoteWheelRoutine());
        }
        if(ctx.canceled && showEmoteWheel)
        {
            Debugger.Log("Emote Wheel Close", DebugType.Input);
            showEmoteWheel = false;
        }
        else if(ctx.canceled && !showEmoteWheel)
            StopAllCoroutines();
    }
    public IEnumerator ShowEmoteWheelRoutine()
    {
        yield return new WaitForSeconds(0.4f);
        Debugger.Log("Emote Wheel Open", DebugType.Input);
        showEmoteWheel = true;
    }
}
