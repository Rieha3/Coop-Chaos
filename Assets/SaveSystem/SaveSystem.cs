using Newtonsoft.Json;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

[ExecuteInEditMode]
public class SaveSystem : MonoBehaviour
{
    public static SaveSystem Instance { get; private set; }
    public Dictionary<ESaveSlot, SaveSlotData> SaveSlotDataDict { get; set; } = new();
    [field: SerializeField] public ESaveSlot CurrentSaveSlot { get; set; } = ESaveSlot.Slot1;

    private List<ISaveableMonobehaviour> ISaveableMonobehaviours = new List<ISaveableMonobehaviour>();
    private IEnumerable<ISaveableMonobehaviour> saveableMonobehaviours;

    private const string SlotDataString = "/SlotData.json";
    private string mainSavePath = string.Empty;
    public bool IsSaving { get; private set; } = false;
    public bool IsLoading { get; private set; } = false;

    public event Action<SaveSlotData> OnSave;
    public event Action<SaveSlotData> OnLoad;

    private bool hasInitialized = false;

    [Header("DEBUG STUFF")]

    [Header("Click in Play Mode to save all Files\n")]
    [SerializeField] private bool DEBUG_SAVE_DATA = false;

    [Header("Click in Edit & Play Mode to delete all Save Files\n")]
    [SerializeField] private bool DEBUG_DELETE_DATA = false;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(this.gameObject);
            return;
        }
        if (!hasInitialized)
            Initialize();
    }
    private void Update()
    {
        ToggleDeleteSaveData();
        ToggleSaveData();
    }
    private void Initialize()
    {
        DEBUG_DELETE_DATA = false;
        DEBUG_SAVE_DATA = false;

        mainSavePath = Application.persistentDataPath + "/SaveGames/";

        if (!Directory.Exists(mainSavePath))
            Directory.CreateDirectory(mainSavePath);

        if (mainSavePath == string.Empty)
            Debug.LogWarning("Save System mainSavePath is Empty!");

        List<ESaveSlot> countList = GetAllValues<ESaveSlot>();
        for (int i = 0; i < countList.Count; i++)
        {
            SaveSlotDataDict.Add(countList[i], null);
            if (TryGetSaveSlotData(countList[i], out SaveSlotData saveSlotData))
            {
                SaveSlotDataDict[countList[i]] = saveSlotData;
            }
        }
        hasInitialized = true;
        Debug.Log("Init Save System");
    }
    private bool TryGetSaveSlotData(ESaveSlot eSaveSlot, out SaveSlotData saveSlotData)
    {
        saveSlotData = null;
        string slotString = Enum.GetName(typeof(ESaveSlot), eSaveSlot);
        if (File.Exists(mainSavePath + slotString + SlotDataString))
        {
            string jsonData = File.ReadAllText(mainSavePath + slotString + SlotDataString);
            saveSlotData = JsonConvert.DeserializeObject<SaveSlotData>(jsonData);

            if(saveSlotData != null)
                return true;
        }
        return false;
    }
    public static List<T> GetAllValues<T>()
    {
        List<T> list = new List<T>();
        foreach (T cur in System.Enum.GetValues(typeof(T)))
        {
            list.Add(cur);
        }
        return list;
    }
    public void DeleteSaveSlot(ESaveSlot saveSlot)
    {
        DeleteSaveSlotData(saveSlot);
    }
    public void DeleteAllData()
    {
        DeleteSaveData();
        PlayerPrefs.DeleteAll();
        //DeleteSaveSlotData(ESaveSlot.Slot1);
        //DeleteSaveSlotData(ESaveSlot.Slot2);
        //DeleteSaveSlotData(ESaveSlot.Slot3);
    }
    private void ToggleDeleteSaveData()
    {
        if (DEBUG_DELETE_DATA)
        {
            DeleteAllData();
            Debugger.Log("DEBUG: Save Data Deleted!");
            DEBUG_DELETE_DATA = false;
        }
    }
    private void ToggleSaveData()
    {
        if (DEBUG_SAVE_DATA)
        {
            SaveAll();
            Debugger.Log("DEBUG: Data Saved!");
            DEBUG_SAVE_DATA = false;
        }
    }
    public void SaveAll()
    {
        IsSaving = true;
        SaveMonobehaviourData();
        IsSaving = false;
    }
    public void LoadAll()
    {
        IsLoading = true;
        LoadMonobehaviourData();
        IsLoading = false;
    }
    public IEnumerable<ISaveableMonobehaviour> GetSaveAbleMonobehaviouromponents()
    {
        saveableMonobehaviours = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include).OfType<ISaveableMonobehaviour>();
        return saveableMonobehaviours;
    }
    public void SaveMonobehaviourData()
    {
        OnSave?.Invoke(SaveSlotDataDict[CurrentSaveSlot]);

        string monoSlotString = Enum.GetName(typeof(ESaveSlot), CurrentSaveSlot) + "/Mono/";

        if (!Directory.Exists(mainSavePath + monoSlotString))
            Directory.CreateDirectory(mainSavePath + monoSlotString);
        //DeleteOldMonobehaviourData();
        GetSaveAbleMonobehaviouromponents();
        Debugger.Log("Saved MonoBehaviour components: " + saveableMonobehaviours.Count());

        foreach (var item in saveableMonobehaviours)
        {
            string fileName = item.DataKey + ".json";

            ISaveableMonobehaviours.Add(item);
            item.PrintData();
            ISaveableMonobehaviour saveable = item as ISaveableMonobehaviour;
            string json2 =
                JsonConvert.SerializeObject(
                    saveable,
                    Formatting.Indented,
                    new JsonSerializerSettings { ContractResolver = new MonobehaviourContractResolver() }
                    );

            if(File.Exists(mainSavePath + monoSlotString + fileName))
                File.Delete(mainSavePath + monoSlotString + fileName);

            File.WriteAllText(mainSavePath + monoSlotString + fileName, json2);
        }
        ISaveableMonobehaviours.Clear();
    }
    public void LoadMonobehaviourData()
    {
        string monoSlotString = Enum.GetName(typeof(ESaveSlot), CurrentSaveSlot) + "/Mono/";
        GetSaveAbleMonobehaviouromponents();
        foreach (var item in saveableMonobehaviours)
        {
            ISaveableMonobehaviours.Add(item);
            item.PrintData();
        }
        foreach (var item in saveableMonobehaviours)
        {
            string fileName = item.DataKey + ".json";
            string jsonData;

            if(File.Exists(mainSavePath + monoSlotString + fileName))
            {
                jsonData = File.ReadAllText(mainSavePath + monoSlotString + fileName);
                item.Load(jsonData);
            }
        }
        Debugger.Log("Saved MonoBehaviour components: " + saveableMonobehaviours.Count());
        ISaveableMonobehaviours.Clear();
    }
    public string GetGameData()
    {
        string slotString = Enum.GetName(typeof(ESaveSlot), CurrentSaveSlot);
        if (File.Exists(mainSavePath + slotString + "/GameData.json"))
        {
            string jsonData = File.ReadAllText(mainSavePath + slotString + "/GameData.json");
            return jsonData;
        }
        else
            return string.Empty;
    }
    public static void DeleteDirectory(string target_dir)
    {
        string[] files = Directory.GetFiles(target_dir);
        string[] dirs = Directory.GetDirectories(target_dir);

        foreach (string file in files)
        {
            File.SetAttributes(file, FileAttributes.Normal);
            File.Delete(file);
        }
        foreach (string dir in dirs)
        {
            DeleteDirectory(dir);
        }
        Directory.Delete(target_dir, false);
    }
    private void DeleteSaveData()
    {
        if (Directory.Exists(mainSavePath))
            DeleteDirectory(mainSavePath);

        Directory.CreateDirectory(mainSavePath);
    }
    //private void DeleteOldMonobehaviourData()
    //{
    //    if (Directory.Exists(monoSavePath))
    //        DeleteDirectory(monoSavePath);

    //    Directory.CreateDirectory(monoSavePath);

    //}
    public void DeleteSaveSlotData(ESaveSlot eSaveSlot)
    {
        string slotString = Enum.GetName(typeof(ESaveSlot), eSaveSlot);

        if(Directory.Exists(mainSavePath + slotString))
        {
            DeleteDirectory(mainSavePath + slotString);
        }
    }
}