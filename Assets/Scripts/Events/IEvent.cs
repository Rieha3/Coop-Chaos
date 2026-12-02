using UnityEngine;

public interface IEvent<T>
{
    public virtual void RaiseEvent(T parameter)
    {

    }
}
