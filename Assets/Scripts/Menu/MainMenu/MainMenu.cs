// =====================================================================
// MainMenu.cs – Co-op Chaos
// Päävalikon toiminta. Lisää tämä skripti MainMenuCanvas-objektiin
// ja raahaa kentät Inspectorissa.
//
// Nyt: näyttää oikeassa yläkulmassa kirjautuneen pelaajan nimen
// ("Logged in as HAPSU"). Myöhemmin tähän lisätään valikkonapit
// ja Log out -varmistusikkuna.
// =====================================================================

using UnityEngine;
using TMPro;

public class MainMenu : MonoBehaviour
{
    [Header("Logged in as -teksti")]
    public TMP_Text loggedInText;

    [Tooltip("Käyttäjänimen väri (oranssi = P1)")]
    public Color nameColor = new Color(1.00f, 0.69f, 0.00f);   // #FFB000

    [Tooltip("Näytetäänkö nimi isoilla kirjaimilla (HAPSU eikä hapsu)")]
    public bool nameInUpperCase = true;

    private void Start()
    {
        ShowLoggedInName();
    }

    // ------------------------------------------------------------------
    // Hakee nimen SupabaseManagerista ja kirjoittaa sen tekstiin
    // ------------------------------------------------------------------
    private void ShowLoggedInName()
    {
        if (loggedInText == null) return;

        var manager = SupabaseManager.Instance;

        // Jos sceneä testataan suoraan ilman kirjautumista, nimeä ei ole.
        if (manager == null || !manager.IsLoggedIn || string.IsNullOrEmpty(manager.Username))
        {
            loggedInText.text = "Not logged in";
            Debug.LogWarning("[MainMenu] Kukaan ei ole kirjautunut. Käynnistä peli LoginScenestä.");
            return;
        }

        string name = nameInUpperCase ? manager.Username.ToUpper() : manager.Username;
        string hex = ColorUtility.ToHtmlStringRGB(nameColor);

        loggedInText.text = "Logged in as <color=#" + hex + ">" + name + "</color>";
    }
}
