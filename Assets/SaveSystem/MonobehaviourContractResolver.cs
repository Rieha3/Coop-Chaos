using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using System;

// Blocks Newtonsoft serializer from trying to serialize scripts derived from MonoBehaviour class
public class MonobehaviourContractResolver : DefaultContractResolver
{
    public new static readonly MonobehaviourContractResolver Instance = new MonobehaviourContractResolver();
    protected override IList<JsonProperty> CreateProperties(Type type, MemberSerialization memberSerialization)
    {
        var properties = base.CreateProperties(type, memberSerialization);
        // Only filter class that is derived from MonoBehaviour
        if (type.IsSubclassOf(typeof(MonoBehaviour)))
        {
            // Keep name property OR properties derived from MonoBehaviour
            properties = properties.Where(x => x.PropertyName.Equals("name") || x.DeclaringType.IsSubclassOf(typeof(MonoBehaviour))).ToList();
        }
        return properties;
    }
}