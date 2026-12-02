using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

[JsonObject]
public class SaveSlotData
{
    [JsonProperty]
    public ESaveSlot ESaveSlot { get; private set; }
    [JsonProperty]
    public string Date { get; private set; }
    [JsonProperty]
    public (int, int, float) PlayTime { get; private set; }
    [JsonProperty]
    public string SceneToLoad { get; private set; }
    [JsonProperty]
    public int LupiiniCount { get; private set; }

    public SaveSlotData(ESaveSlot saveSlot, string date, (int, int, float) playTime, string sceneToLoad, int lupiiniCount)
    {
        ESaveSlot = saveSlot;
        Date = date;
        PlayTime = playTime;
        SceneToLoad = sceneToLoad;
        LupiiniCount = lupiiniCount;
    }
}
