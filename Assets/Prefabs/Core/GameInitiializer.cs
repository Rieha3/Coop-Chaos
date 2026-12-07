using System.Collections.Generic;
using UnityEngine;

public class GameInitialize : MonoBehaviour
{
    [SerializeField] private List<GameObject> prafabList = new();

    private void Start()
    {
        for (int i = 0; i < prafabList.Count; i++)
        {
            if (prafabList[i] != null)
            {
                Instantiate(prafabList[i]);
            }
        }
    }
}
