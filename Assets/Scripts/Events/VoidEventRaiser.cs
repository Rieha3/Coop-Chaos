
using UnityEngine;

public class VoidEventRaiser : MonoBehaviour
{
    [SerializeField]
    private VoidEventChannelSO m_EventChannel;

    public void TriggerEvent()
    {
        m_EventChannel.RaiseEvent();
    }
}