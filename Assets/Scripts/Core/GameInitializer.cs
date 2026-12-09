using System.Collections.Generic;
using UnityEngine;

public class GameInitializer : MonoBehaviour
{
    [SerializeField] private List<GameObject> prefabList = new();

    [field: SerializeField] private List<MonoBehaviour> monos = new();

    private void Start()
    {
        for (int i = 0; i < prefabList.Count; i++)
        {
            if (prefabList[i] != null)
            {
                prefabList[i] = Instantiate(prefabList[i]);

                MonoBehaviour[] monoArray = prefabList[i].GetComponentsInChildren<MonoBehaviour>();

                for (int j = 0; j < monoArray.Length; j++)
                {
                    if(monoArray[j].TryGetComponent<IInit>(out IInit init))
                    {
                        init.Init();
                        monos.Add(monoArray[j]);
                    }
                }
            }
        }
    }
}
