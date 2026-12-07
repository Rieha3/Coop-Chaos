using UnityEngine;
using UnityEngine.EventSystems;

public class MenuSelectionKeeper : MonoBehaviour
{
    private GameObject lastSelected;

    private void Update()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return;

        GameObject current = eventSystem.currentSelectedGameObject;

        if (current != null)
        {
            // Jokin nappi on valittuna: muistetaan se
            lastSelected = current;
        }
        else if (lastSelected != null && lastSelected.activeInHierarchy)
        {
            // Valinta katosi: palautetaan viimeksi valittu nappi
            eventSystem.SetSelectedGameObject(lastSelected);
        }
    }
}
