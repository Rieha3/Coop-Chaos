// =====================================================================
// SupabaseManager.cs – Co-op Chaos
// Hoitaa yhteyden Supabaseen: rekisteröinti, kirjautuminen,
// tuloksen tallennus, tulostaulu ja GDPR-poistot.
// Toimii WebGL:ssä (käyttää UnityWebRequestia ja coroutineja).
//
// KÄYTTÖ:
// 1. Luo sceneen tyhjä GameObject nimeltä "SupabaseManager".
// 2. Lisää siihen tämä skripti.
// 3. Täytä Inspectorissa Supabase Url ja Publishable Key.
// 4. Muista skripteistä kutsu esim.
//    SupabaseManager.Instance.SignIn("tero_88", "Salasana1!", (ok, viesti) => { ... });
// =====================================================================

using System;
using System.Collections;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;

public class SupabaseManager : MonoBehaviour
{
    public static SupabaseManager Instance { get; private set; }

    [Header("Supabase-asetukset (Project Settings → API Keys)")]
    [Tooltip("Esim. https://abcdefgh.supabase.co")]
    public string supabaseUrl = "https://YOUR-PROJECT.supabase.co";

    [Tooltip("Publishable / anon key. ÄLÄ KOSKAAN laita tähän secret- tai service_role-avainta!")]
    public string publishableKey = "YOUR-PUBLISHABLE-KEY";

    [Tooltip("Käyttäjätunnuksesta tehdään taustalla sähköposti: tunnus@tämä")]
    public string fakeEmailDomain = "coopchaos.game";

    // ---- Kirjautuneen pelaajan tiedot ----
    public bool IsLoggedIn => !string.IsNullOrEmpty(accessToken);
    public string Username { get; private set; }
    public string UserId { get; private set; }

    private string accessToken;
    private string refreshToken;

    // ------------------------------------------------------------------
    // Singleton: yksi manager koko pelin ajan, säilyy scenen vaihdossa
    // ------------------------------------------------------------------
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // ==================================================================
    // 1. REKISTERÖINTI
    // ==================================================================
    public void SignUp(string username, string password, Action<bool, string> onDone)
    {
        username = (username ?? "").Trim().ToLower();

        string check = ValidateCredentials(username, password);
        if (check != null) { onDone?.Invoke(false, check); return; }

        var body = new SignUpBody
        {
            email = UsernameToEmail(username),
            password = password,
            data = new SignUpData { username = username }
        };

        StartCoroutine(Send("POST", "/auth/v1/signup", JsonUtility.ToJson(body), false,
            (ok, json) =>
            {
                if (!ok) { onDone?.Invoke(false, FriendlyError(json)); return; }

                var session = JsonUtility.FromJson<SessionResponse>(json);
                if (string.IsNullOrEmpty(session.access_token))
                {
                    onDone?.Invoke(false, "Tunnus luotiin, mutta kirjautuminen ei onnistunut. Onko 'Confirm email' pois päältä?");
                    return;
                }
                SaveSession(session, username);
                onDone?.Invoke(true, "Tunnus luotu ja kirjauduttu sisään!");
            }));
    }

    // ==================================================================
    // 2. KIRJAUTUMINEN
    // ==================================================================
    public void SignIn(string username, string password, Action<bool, string> onDone)
    {
        username = (username ?? "").Trim().ToLower();

        var body = new SignInBody { email = UsernameToEmail(username), password = password };

        StartCoroutine(Send("POST", "/auth/v1/token?grant_type=password", JsonUtility.ToJson(body), false,
            (ok, json) =>
            {
                if (!ok) { onDone?.Invoke(false, FriendlyError(json)); return; }
                SaveSession(JsonUtility.FromJson<SessionResponse>(json), username);
                onDone?.Invoke(true, "Kirjauduttu sisään!");
            }));
    }

    // ==================================================================
    // 3. ULOSKIRJAUTUMINEN
    // ==================================================================
    public void SignOut()
    {
        if (IsLoggedIn)
            StartCoroutine(Send("POST", "/auth/v1/logout", "{}", true, (ok, json) => { }));
        ClearSession();
    }

    // ==================================================================
    // 4. TULOKSEN TALLENNUS (kutsu esim. tason lopussa)
    // ==================================================================
    public void SaveResult(int level, float timeSeconds, int score, int collectables, Action<bool, string> onDone)
    {
        if (!IsLoggedIn) { onDone?.Invoke(false, "Et ole kirjautunut, tulosta ei tallennettu."); return; }

        var body = new ResultBody
        {
            level = level,
            time_seconds = (float)Math.Round(timeSeconds, 2),
            score = score,
            collectables = collectables
        };

        // player_id täyttyy tietokannassa automaattisesti kirjautuneen pelaajan id:llä.
        StartCoroutine(Send("POST", "/rest/v1/results", JsonUtility.ToJson(body), true,
            (ok, json) => onDone?.Invoke(ok, ok ? "Tulos tallennettu!" : FriendlyError(json))));
    }

    // ==================================================================
    // 5. TULOSTAULU: tason nopeimmat ajat
    // ==================================================================
    public void GetLeaderboard(int level, int howMany, Action<bool, LeaderboardEntry[]> onDone)
    {
        // players(username) hakee käyttäjänimen players-taulusta samalla haulla.
        string path = "/rest/v1/results?select=time_seconds,score,collectables,players(username)"
                    + "&level=eq." + level
                    + "&order=time_seconds.asc"
                    + "&limit=" + howMany;

        StartCoroutine(Send("GET", path, null, IsLoggedIn,
            (ok, json) =>
            {
                if (!ok) { onDone?.Invoke(false, new LeaderboardEntry[0]); return; }
                // JsonUtility ei osaa lukea pelkkää listaa, joten kääritään se olioon.
                var wrapper = JsonUtility.FromJson<LeaderboardWrapper>("{\"items\":" + json + "}");
                onDone?.Invoke(true, wrapper.items);
            }));
    }

    // ==================================================================
    // 6. GDPR: POISTA KAIKKI OMAT TULOKSENI (tunnus säilyy)
    // ==================================================================
    public void DeleteMyResults(Action<bool, string> onDone)
    {
        if (!IsLoggedIn) { onDone?.Invoke(false, "Et ole kirjautunut."); return; }

        StartCoroutine(Send("DELETE", "/rest/v1/results?player_id=eq." + UserId, null, true,
            (ok, json) => onDone?.Invoke(ok, ok ? "Kaikki tuloksesi on poistettu." : FriendlyError(json))));
    }

    // ==================================================================
    // 7. GDPR: POISTA KOKO TILINI (tunnus + kaikki tulokset)
    // ==================================================================
    public void DeleteMyAccount(Action<bool, string> onDone)
    {
        if (!IsLoggedIn) { onDone?.Invoke(false, "Et ole kirjautunut."); return; }

        StartCoroutine(Send("POST", "/rest/v1/rpc/delete_my_account", "{}", true,
            (ok, json) =>
            {
                if (ok) ClearSession();
                onDone?.Invoke(ok, ok ? "Tilisi ja kaikki tietosi on poistettu." : FriendlyError(json));
            }));
    }

    // ==================================================================
    // APUFUNKTIOT
    // ==================================================================

    // Yksi yhteinen funktio kaikille pyynnöille.
    private IEnumerator Send(string method, string path, string jsonBody, bool useUserToken,
                             Action<bool, string> onDone)
    {
        using (var req = new UnityWebRequest(supabaseUrl.TrimEnd('/') + path, method))
        {
            if (jsonBody != null)
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(jsonBody));
            req.downloadHandler = new DownloadHandlerBuffer();

            req.SetRequestHeader("apikey", publishableKey);
            req.SetRequestHeader("Content-Type", "application/json");
            // Kirjautuneen pelaajan "kulkulupa". Ilman sitä Supabase kohtelee pyyntöä vierailijana.
            if (useUserToken && IsLoggedIn)
                req.SetRequestHeader("Authorization", "Bearer " + accessToken);
            if (path.StartsWith("/rest/v1/") && method != "GET")
                req.SetRequestHeader("Prefer", "return=minimal");

            yield return req.SendWebRequest();

            bool ok = req.result == UnityWebRequest.Result.Success;
            string text = req.downloadHandler != null ? req.downloadHandler.text : "";
            if (!ok)
                Debug.LogWarning($"[Supabase] {method} {path} epäonnistui ({req.responseCode}): {text}");

            onDone?.Invoke(ok, text);
        }
    }

    private string UsernameToEmail(string username) => username + "@" + fakeEmailDomain;

    // Samat säännöt kuin tietokannan players-taulussa.
    private string ValidateCredentials(string username, string password)
    {
        if (!Regex.IsMatch(username, "^[a-z0-9_]{3,20}$"))
            return "Käyttäjätunnuksessa pitää olla 3–20 merkkiä: vain kirjaimia a–z, numeroita ja alaviiva _.";
        if (string.IsNullOrEmpty(password) || password.Length < 8)
            return "Salasanassa pitää olla vähintään 8 merkkiä.";
        return null;
    }

    private void SaveSession(SessionResponse s, string username)
    {
        accessToken = s.access_token;
        refreshToken = s.refresh_token;
        UserId = s.user != null ? s.user.id : null;
        Username = username;
    }

    private void ClearSession()
    {
        accessToken = refreshToken = UserId = Username = null;
    }

    // Muuttaa Supabasen englanninkieliset virheet selkokielisiksi.
    private string FriendlyError(string json)
    {
        string raw = json ?? "";
        if (raw.Contains("already registered") || raw.Contains("already exists"))
            return "Käyttäjätunnus on jo varattu. Valitse toinen.";
        if (raw.Contains("Invalid login credentials"))
            return "Väärä käyttäjätunnus tai salasana.";
        if (raw.Contains("JWT expired"))
            return "Kirjautuminen vanhentui. Kirjaudu uudelleen.";
        if (raw.Contains("email_address_invalid") || raw.Contains("is invalid"))
            return "Tunnusta ei hyväksytty (sähköpostimuoto). Vaihda fakeEmailDomain Inspectorissa.";
        if (string.IsNullOrEmpty(raw))
            return "Ei yhteyttä palvelimeen. Tarkista nettiyhteys.";
        return "Jokin meni vikaan: " + raw;
    }

    // ==================================================================
    // JSON-LUOKAT (kenttien nimet = Supabasen kenttien nimet)
    // ==================================================================
    [Serializable] private class SignUpData { public string username; }
    [Serializable] private class SignUpBody { public string email; public string password; public SignUpData data; }
    [Serializable] private class SignInBody { public string email; public string password; }
    [Serializable] private class ResultBody { public int level; public float time_seconds; public int score; public int collectables; }

    [Serializable] private class SessionUser { public string id; }
    [Serializable] private class SessionResponse { public string access_token; public string refresh_token; public SessionUser user; }

    [Serializable] public class PlayerName { public string username; }
    [Serializable]
    public class LeaderboardEntry
    {
        public float time_seconds;
        public int score;
        public int collectables;
        public PlayerName players;   // players.username = käyttäjänimi
    }
    [Serializable] private class LeaderboardWrapper { public LeaderboardEntry[] items; }
}
