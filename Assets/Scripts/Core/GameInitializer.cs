using System.Collections.Generic;
using UnityEngine;

public class GameInitializer : MonoBehaviour
{
    [SerializeField] private List<GameObject> prefabList = new();

    private void Start()
    {
        for (int i = 0; i < prefabList.Count; i++)
        {
            if (prefabList[i] != null)
            {
                Instantiate(prefabList[i]);
            }
        }
    }
}
