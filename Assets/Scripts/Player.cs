using Assets.Scripts.Debug;
using UnityEngine;
using UnityEngine.InputSystem;
using Assets.Scripts.Events;

public class Player : MonoBehaviour
{
    private void OnEnable()
    {
        Debugger.Log("Test 1 enable");
    }

    private void Awake()
    {
        Debugger.Log("Test 0 awake");
    }
    void Start()
    {
        Debugger.Log("Test 2 start");

        EventHandler.RegisterToEvent();
    }


    private void Update()
    {
        if (Keyboard.current.enterKey.wasPressedThisFrame)
        {
            Debugger.Log("kaka1");
            Debugger.Log("kaka2", DebugType.Normal);

            Debugger.Log("kakaC", DebugType.Collision);
            Debugger.Log("kakaA", DebugType.Animation);
        }
    }
}
