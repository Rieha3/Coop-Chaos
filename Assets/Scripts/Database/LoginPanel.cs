// =====================================================================
// LoginPanel.cs – Co-op Chaos
// Yhdistää yhden pelaajan kirjautumispaneelin SupabaseManageriin.
// Lisää tämä skripti P1Panel-objektiin ja raahaa kentät Inspectorissa.
// Kun kirjautuminen tai tunnuksen luonti onnistuu, siirrytään
// automaattisesti seuraavaan sceneen (oletus: MainMenuScene).
//
// Napit kytketään koodissa (AddListener), joten ÄLÄ lisää näille
// napeille mitään On Click () -listaan, muuten toiminto tapahtuu kahdesti.
// =====================================================================

using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class LoginPanel : MonoBehaviour
{
    [Header("Kentät")]
    public TMP_InputField usernameInput;
    public TMP_InputField passwordInput;

    [Header("Napit")]
    public Button loginButton;
    public Button createAccountButton;

    [Header("Viestiteksti paneelissa")]
    public TMP_Text statusText;

    [Header("Viestien värit")]
    public Color infoColor = new Color(0.80f, 0.72f, 0.94f);   // vaalea laventeli
    public Color okColor = new Color(0.22f, 1.00f, 0.53f);     // neonvihreä
    public Color errorColor = new Color(1.00f, 0.35f, 0.45f);  // punainen

    [Header("Siirtyminen onnistuneen kirjautumisen jälkeen")]
    [Tooltip("Scenen nimi täsmälleen kuten Build Profiles -listassa")]
    public string nextSceneName = "MainMenuScene";
    [Tooltip("Kuinka monta sekuntia onnistumisviesti näkyy ennen siirtymistä")]
    public float delayBeforeNextScene = 1.0f;

    // Muut skriptit voivat tarkistaa tämän.
    public bool IsLoggedIn { get; private set; }

    private void Start()
    {
        loginButton.onClick.AddListener(OnLoginClicked);
        createAccountButton.onClick.AddListener(OnCreateAccountClicked);

        // Enter käyttäjätunnuksessa siirtää salasanaan,
        // Enter salasanassa kirjautuu sisään (sama kuin LOG IN -nappi).
        usernameInput.onSubmit.AddListener(_ => passwordInput.Select());
        passwordInput.onSubmit.AddListener(_ =>
        {
            if (loginButton.interactable) OnLoginClicked();
        });

        ShowMessage("", infoColor);
    }

    // ------------------------------------------------------------------
    // LOG IN -nappi
    // ------------------------------------------------------------------
    private void OnLoginClicked()
    {
        if (!CheckReady()) return;

        SetBusy(true);
        ShowMessage("Kirjaudutaan...", infoColor);
        SupabaseManager.Instance.SignIn(usernameInput.text, passwordInput.text, OnResult);
    }

    // ------------------------------------------------------------------
    // Create account -nappi
    // ------------------------------------------------------------------
    private void OnCreateAccountClicked()
    {
        if (!CheckReady()) return;

        SetBusy(true);
        ShowMessage("Luodaan tunnusta...", infoColor);
        SupabaseManager.Instance.SignUp(usernameInput.text, passwordInput.text, OnResult);
    }

    // ------------------------------------------------------------------
    // Supabasen vastaus (sama kummallekin napille)
    // ------------------------------------------------------------------
    private void OnResult(bool ok, string message)
    {
        SetBusy(false);
        ShowMessage(message, ok ? okColor : errorColor);

        // Salasana tyhjennetään aina, ettei se jää näkyviin kenttään.
        passwordInput.text = "";

        if (ok)
        {
            IsLoggedIn = true;
            // Lukitaan paneeli, kun pelaaja on sisällä.
            usernameInput.interactable = false;
            passwordInput.interactable = false;
            loginButton.interactable = false;
            createAccountButton.interactable = false;

            StartCoroutine(GoToNextScene());
        }
    }

    // ------------------------------------------------------------------
    // Siirtyminen seuraavaan sceneen pienen viiveen jälkeen
    // ------------------------------------------------------------------
    private IEnumerator GoToNextScene()
    {
        yield return new WaitForSeconds(delayBeforeNextScene);

        if (string.IsNullOrEmpty(nextSceneName))
            yield break;

        // Tarkistetaan, että scene on lisätty Build Profiles -listaan.
        if (!Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            ShowMessage("Kirjautuminen onnistui, mutta sceneä '" + nextSceneName +
                        "' ei löydy Build Profiles -listasta.", errorColor);
            yield break;
        }

        SceneManager.LoadScene(nextSceneName);
    }

    // ------------------------------------------------------------------
    // Apufunktiot
    // ------------------------------------------------------------------

    // Tarkistaa, että manageri löytyy ja kentät eivät ole tyhjiä.
    private bool CheckReady()
    {
        if (SupabaseManager.Instance == null)
        {
            ShowMessage("SupabaseManager puuttuu scenestä.", errorColor);
            return false;
        }
        if (string.IsNullOrWhiteSpace(usernameInput.text) || string.IsNullOrEmpty(passwordInput.text))
        {
            ShowMessage("Kirjoita käyttäjätunnus ja salasana.", errorColor);
            return false;
        }
        return true;
    }

    // Estää tuplaklikkaukset, kun odotetaan Supabasen vastausta.
    private void SetBusy(bool busy)
    {
        loginButton.interactable = !busy;
        createAccountButton.interactable = !busy;
    }

    private void ShowMessage(string text, Color color)
    {
        if (statusText == null) return;
        statusText.text = text;
        statusText.color = color;
    }
}