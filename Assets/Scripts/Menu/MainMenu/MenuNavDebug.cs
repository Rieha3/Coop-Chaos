using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// TILAPÄINEN debug-skripti valikon näppäimistönavigoinnin vianetsintään.
/// Liitä PauseManager-objektiin, paina Play, avaa pause menu ja paina nuoli alas / ylös / W / S.
/// Console kertoo, missä navigointi katkeaa. Poista skripti, kun vika on löytynyt.
/// </summary>
public class MenuNavDebug : MonoBehaviour
{
    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        bool pressed =
            kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame ||
            kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame;

        if (!pressed) return;

        EventSystem es = EventSystem.current;
        if (es == null)
        {
            Debug.Log("[NavDebug] EventSystem.current = NULL (scenessä ei ole EventSystemiä)");
            return;
        }

        int systemCount = FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length;
        GameObject selected = es.currentSelectedGameObject;

        Debug.Log(
            "[NavDebug] EventSystemejä: " + systemCount +
            " | sendNavigationEvents: " + es.sendNavigationEvents +
            " | valittu: " + (selected != null ? selected.name : "EI MITÄÄN") +
            " | timeScale: " + Time.timeScale);

        // Input module ja Move-action
        InputSystemUIInputModule module = es.currentInputModule as InputSystemUIInputModule;
        if (module == null)
        {
            Debug.Log("[NavDebug] Input module: " +
                      (es.currentInputModule != null ? es.currentInputModule.GetType().Name : "NULL") +
                      " (ei InputSystemUIInputModule)");
        }
        else
        {
            InputAction move = module.move != null ? module.move.action : null;
            Debug.Log("[NavDebug] Move action: " +
                      (move != null ? move.name : "NULL") +
                      " | käytössä (enabled): " + (move != null && move.enabled));
        }

        // Valitun napin navigointi
        if (selected != null)
        {
            Selectable s = selected.GetComponent<Selectable>();

            if (s == null)
            {
                Debug.Log("[NavDebug] Valitulla objektilla ei ole Selectable-komponenttia: " + selected.name);
            }
            else
            {
                Selectable down = s.FindSelectableOnDown();
                Selectable up = s.FindSelectableOnUp();

                Debug.Log(
                    "[NavDebug] " + s.name +
                    " | interactable: " + s.interactable +
                    " | navigation: " + s.navigation.mode +
                    " | alas: " + (down != null ? down.name : "EI LÖYDY") +
                    " | ylös: " + (up != null ? up.name : "EI LÖYDY"));
            }
        }
    }
}