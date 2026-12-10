using System;
using System.Collections.Generic;
using UnityEngine;

public enum DebugType
{
    Normal,
    Animation,
    Collision,
    Input
}

[Serializable]
public struct DebugStruct
{
    public DebugType type;
    public bool enabled;
    public Color color;
}


// You have to create this ScriptableObject to "Resources" folder
[CreateAssetMenu(fileName = "Debug", menuName = "Debug/New Debug")]
public class DebugSO : ScriptableObject
{
    [field: SerializeField] public bool IsDebugging {  get; private set; }
    [field: SerializeField] public List<DebugStruct> DebugStructs { get; private set; } = new();

    public DebugStruct FindDebugStruct(DebugType type)
    {
        for (int i = 0; i < DebugStructs.Count; i++)
        {
            if(type == DebugStructs[i].type)
                return DebugStructs[i];
        }
        return DebugStructs[0];
    }

}
