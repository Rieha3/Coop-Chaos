
using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class VoidEventRaiser : MonoBehaviour
{
    [SerializeField] private VoidEventChannelSO m_EventChannel;

    [SerializeField] private List<IEvent> events;

    [SerializeField] private UnityEvent OnDeath;

    public void TriggerEvent()
    {
        m_EventChannel.RaiseEvent();
    }
    public void TriggerOnDeath()
    {
        OnDeath?.Invoke();
    }
}