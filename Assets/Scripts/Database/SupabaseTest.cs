// =====================================================================
// SupabaseTest.cs – Co-op Chaos
// Testiskripti: kokeile kaikki toiminnot ilman valmista käyttöliittymää.
// Lisää samaan GameObjectiin kuin SupabaseManager, paina Play ja
// käytä näppäimiä. Tulokset näkyvät Console-ikkunassa.
//
//   1 = Luo tunnus            2 = Kirjaudu
//   3 = Tallenna testitulos   4 = Hae tulostaulu (taso 1)
//   5 = Poista omat tulokset  6 = Poista koko tili
//
// Käyttää Unityn uutta Input Systemiä (sama kuin projektin asetus).
// Poista tämä skripti, kun oikea käyttöliittymä on valmis.
// =====================================================================

using UnityEngine;
using UnityEngine.InputSystem;

public class SupabaseTest : MonoBehaviour
{
    public string testUsername = "testi_pelaaja";
    public string testPassword = "Testi1234!";

    private void Update()
    {
        var db = SupabaseManager.Instance;
        var kb = Keyboard.current;
        if (db == null || kb == null) return;

        if (kb.digit1Key.wasPressedThisFrame)
            db.SignUp(testUsername, testPassword, Log);

        if (kb.digit2Key.wasPressedThisFrame)
            db.SignIn(testUsername, testPassword, Log);

        if (kb.digit3Key.wasPressedThisFrame)
            db.SaveResult(1, Random.Range(60f, 200f), Random.Range(100, 1000), Random.Range(0, 5), Log);

        if (kb.digit4Key.wasPressedThisFrame)
            db.GetLeaderboard(1, 10, (ok, rivit) =>
            {
                if (!ok) { Debug.Log("Tulostaulun haku epäonnistui."); return; }
                Debug.Log($"Tulostaulu, taso 1 ({rivit.Length} tulosta):");
                for (int i = 0; i < rivit.Length; i++)
                    Debug.Log($"{i + 1}. {rivit[i].players.username} – {rivit[i].time_seconds:0.00} s, {rivit[i].score} p");
            });

        if (kb.digit5Key.wasPressedThisFrame)
            db.DeleteMyResults(Log);

        if (kb.digit6Key.wasPressedThisFrame)
            db.DeleteMyAccount(Log);
    }

    private void Log(bool ok, string viesti)
    {
        if (ok) Debug.Log("✅ " + viesti);
        else Debug.LogWarning("❌ " + viesti);
    }
}