using Assets.Scripts.Debug;
using System;
using TMPro;
using UnityEngine;
public class DebugPanel : MonoBehaviour
{
    private Canvas debugCanvas;
    private CameraControls cameraControls;
    private MainRobotDrivingController player1;

    [SerializeField] private TextMeshProUGUI gearText;
    [SerializeField] private TextMeshProUGUI zoomText;

    private void Start()
    {
        debugCanvas = GetComponentInChildren<Canvas>();
        player1 = FindAnyObjectByType<MainRobotDrivingController>();
        cameraControls = FindAnyObjectByType<CameraControls>();
    }
    private void FixedUpdate()
    {
        if (debugCanvas == null)
            return;

        if (!Debugger.DebugObject.IsDebugging && debugCanvas.gameObject.activeSelf)
        {
            debugCanvas.gameObject.SetActive(false);
            return;
        }
        else if (Debugger.DebugObject.IsDebugging && !debugCanvas.gameObject.activeSelf)
        {
            debugCanvas.gameObject.SetActive(true);
        }

        if (player1 != null && debugCanvas != null)
        {
            if(player1.gear > 0)
                gearText.text = $"Gear: {player1.gear}";
            else
                gearText.text = $"Gear: R";

            
        }
        if(cameraControls != null)
        {
            zoomText.text = $"Zoom: {Enum.GetName(typeof(ZoomLevel), cameraControls.zoomLevel)}";
        }
    }

}
