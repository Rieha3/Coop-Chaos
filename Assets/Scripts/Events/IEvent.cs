using System;
using UnityEngine;
public interface IEvent
{
    public virtual void RaiseEvent<T>(T parameter)
    {

    }
    
}
