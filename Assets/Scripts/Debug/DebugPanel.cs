using System;
using TMPro;
using UnityEngine;
public class DebugPanel : MonoBehaviour
{
    private Canvas debugCanvas;
    private CameraControls cameraControls;
    private MainRobotInput mainRobotInput;
    private MainRobotDrivingController player1;
    private CraneController player2;

    [SerializeField] private TextMeshProUGUI gearText;
    [SerializeField] private TextMeshProUGUI zoomText;
    [SerializeField] private TextMeshProUGUI speedText;
    [SerializeField] private TextMeshProUGUI torqueText;

    [SerializeField] private GameObject player1Panel;
    [SerializeField] private GameObject player1EmotePanel;
    [SerializeField] private GameObject player2Panel;


    private void Start()
    {
        debugCanvas = GetComponentInChildren<Canvas>();
        player1 = FindAnyObjectByType<MainRobotDrivingController>();
        player2 = FindAnyObjectByType<CraneController>();
        mainRobotInput = FindAnyObjectByType<MainRobotInput>();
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
        if(mainRobotInput.driverReadyToChange)
        {
            player1Panel.SetActive(true);
        }
        else
            player1Panel.SetActive(false);

        if(mainRobotInput.operatorReadyToChange)
        {
            player2Panel.SetActive(true);
        }
        else
            player2Panel.SetActive(false);

        if(mainRobotInput.showEmoteWheel)
            player1EmotePanel.SetActive(true);
        else
            player1EmotePanel.SetActive(false);


    }

}
