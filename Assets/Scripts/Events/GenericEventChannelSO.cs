using System;
using UnityEngine.Events;
[Serializable]
public abstract class GenericEventChannelSO<T> : DescriptionSO, IEvent
{
    public UnityAction<T> OnEventRaised;

    public virtual void RaiseEvent(T parameter)
    {
        if (OnEventRaised == null)
            return;

        OnEventRaised.Invoke(parameter);
    }
}
