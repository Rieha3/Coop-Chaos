using Assets.Scripts.Debug;
using TMPro;
using UnityEngine;
public class DebugPanel : MonoBehaviour
{
    [SerializeField] private Canvas debugCanvas;
    [SerializeField] private TextMeshProUGUI gearText;
    [SerializeField] private MainRobotDrivingController player1;





    private void Start()
    {
        debugCanvas = GetComponentInChildren<Canvas>();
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
    }

}
