using UnityEngine;
using UnityEngine.Events;

public class VoidEventChannelListener : MonoBehaviour
{

    public UnityEvent RaiseEvents;

    [SerializeField]
    private VoidEventChannelSO m_EventChannel;

    private void OnEnable()
    {
        m_EventChannel.OnEventRaised += HandleEvent;
    }

    private void OnDisable()
    {
        m_EventChannel.OnEventRaised -= HandleEvent;
    }

    private void HandleEvent()
    {
        RaiseEvents?.Invoke();

        Debug.Log("Event received");
    }
}