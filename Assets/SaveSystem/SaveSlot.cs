using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SaveSlot : MonoBehaviour
{
    [field: SerializeField] private ESaveSlot ESlot { get; set; }
    [field: SerializeField] public ESlotMode ESlotMode { get; set; } = ESlotMode.None;
    [field: SerializeField] private TextMeshProUGUI DateText {  get; set; }
    [field: SerializeField] private TextMeshProUGUI PlayTimeText { get; set; }
    [field: SerializeField] private GameObject EmptySlotPanel { get; set; }
    [field: SerializeField] private TextMeshProUGUI LupiiniCountText { get; set; }
    [field: SerializeField] public Button Button { get; set; }
    [field: SerializeField] public List<Image> ImageList { get; set; }

    public bool hasData = false;



}
