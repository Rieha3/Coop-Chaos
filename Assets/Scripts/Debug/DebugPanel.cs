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
    [SerializeField] private TextMeshProUGUI speedText;
    [SerializeField] private TextMeshProUGUI torqueText;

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
            int gear = player1.gearIndex - 1;

            if(gear >= 0)
                gearText.text = $"Gear: {gear + 1}";
            else
                gearText.text = $"Gear: R";

            Vector3 speed = new Vector3(player1.rb.linearVelocity.x, 0, player1.rb.linearVelocity.z);
            speedText.text = $"Speed: {Math.Round(speed.magnitude, 1, MidpointRounding.AwayFromZero)}";
            torqueText.text = $"Torque: {Math.Round(player1.rb.angularVelocity.magnitude, 1, MidpointRounding.AwayFromZero)}";
            
        }
        if(cameraControls != null)
        {
            zoomText.text = $"Zoom: {Enum.GetName(typeof(ZoomLevel), cameraControls.zoomLevel)}";
        }
    }

}
