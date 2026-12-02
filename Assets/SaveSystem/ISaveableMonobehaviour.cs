using UnityEngine;

// Implement in a MonoBehaviour derived script component to save data from it
// Use [JsonProperty] attribute to specify which datas you want to save
public interface ISaveableMonobehaviour
{
    // You can set the DataKey manually if you know only one instance of saveable exists. 
    // The game will save it as "DataKey.json"
    // You can link the "UniqueID" script to your GameObject which will generate an unique ID for ex. Duplicate prefabs with same scripts

    // Init DataKey in Awake!! IMPORTANT!
    string DataKey { get; set; } 
    public object Save();
    public void Load(string obj);
    public void PrintData();

}