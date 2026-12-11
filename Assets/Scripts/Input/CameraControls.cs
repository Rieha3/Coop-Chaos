using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public enum ZoomLevel
{
    Low,
    Med,
    High
}

public class CameraControls : MonoBehaviour
{
    [SerializeField] private CinemachineFollowZoom followZoom;
    [SerializeField] private CinemachineCamera cinemachineCamera;
    [SerializeField] private InputActionAsset inputActions;

    public InputActionMap robotDriverActionMap;

    private InputAction zoomLowInput;
    private InputAction zoomMedInput;
    private InputAction zoomHighInput;

    public float zoomLow;
    public float zoomMed;
    public float zoomHigh;

    public ZoomLevel zoomLevel;

    private void OnEnable()
    {
        zoomLowInput.performed  += SetZoomLow;
        zoomMedInput.performed  += SetZoomMed;
        zoomHighInput.performed += SetZoomHigh;
    }
    private void OnDisable()
    {
        zoomLowInput.performed  -= SetZoomLow;
        zoomMedInput.performed  -= SetZoomMed;
        zoomHighInput.performed -= SetZoomHigh;
    }
    private void Awake()
    {
        robotDriverActionMap = inputActions.FindActionMap("RobotDriver");

        zoomLowInput  = robotDriverActionMap.FindAction("ZoomLow");
        zoomMedInput  = robotDriverActionMap.FindAction("ZoomMid");
        zoomHighInput = robotDriverActionMap.FindAction("ZoomHigh");
    }
    private void Start()
    {
        cinemachineCamera.Follow = FindAnyObjectByType<MainRobotInput>().transform;
        followZoom.FovRange = new Vector2(zoomMed, zoomMed);
        zoomLevel = ZoomLevel.Med;
    }


    public void SetZoomLow(InputAction.CallbackContext ctx)
    {
        followZoom.FovRange = new Vector2(zoomLow, zoomLow);
        zoomLevel = ZoomLevel.Low;
    }
    public void SetZoomMed(InputAction.CallbackContext ctx)
    {
        followZoom.FovRange = new Vector2(zoomMed, zoomMed);
        zoomLevel = ZoomLevel.Med;
    }
    public void SetZoomHigh(InputAction.CallbackContext ctx)
    {
        followZoom.FovRange = new Vector2(zoomHigh, zoomHigh);
        zoomLevel = ZoomLevel.High;
    }
}
