// =====================================================================
// TabNavigation.cs – Co-op Chaos
// Tab siirtää seuraavaan kenttään tai nappiin, Shift + Tab edelliseen.
// Lisää tämä skripti EventSystem-objektiin (yksi per scene).
// Toimii kaikissa sceneissä, myös päävalikossa.
// Käyttää Unityn uutta Input Systemiä (sama kuin projektin asetus).
// =====================================================================

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class TabNavigation : MonoBehaviour
{
    [Tooltip("Mihin hypätään, jos mitään ei ole valittuna (esim. käyttäjätunnuksen kenttä)")]
    public Selectable firstSelected;

    private void Start()
    {
        // Valitaan ensimmäinen kenttä heti, niin pelaaja voi alkaa kirjoittaa suoraan.
        if (firstSelected != null)
            EventSystem.current.SetSelectedGameObject(firstSelected.gameObject);
    }

    private void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || !kb.tabKey.wasPressedThisFrame) return;

        var current = EventSystem.current.currentSelectedGameObject;

        // Mitään ei ole valittuna: hypätään ensimmäiseen.
        if (current == null)
        {
            if (firstSelected != null)
                EventSystem.current.SetSelectedGameObject(firstSelected.gameObject);
            return;
        }

        var selectable = current.GetComponent<Selectable>();
        if (selectable == null) return;

        // Shift pohjassa = taaksepäin (ylös), muuten eteenpäin (alas).
        bool backwards = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
        Selectable next = backwards ? selectable.FindSelectableOnUp()
                                    : selectable.FindSelectableOnDown();

        // Jos alaspäin ei löydy mitään, kokeillaan oikealle (esim. vierekkäiset napit).
        if (next == null)
            next = backwards ? selectable.FindSelectableOnLeft()
                             : selectable.FindSelectableOnRight();

        if (next != null)
            EventSystem.current.SetSelectedGameObject(next.gameObject);
    }
}