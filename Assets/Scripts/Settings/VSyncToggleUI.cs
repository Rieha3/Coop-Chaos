using UnityEngine;
using UnityEngine.UI;

public class VSyncToggleUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Toggle toggle;

    /// <summary>
    /// Päivittää käyttöliittymän ja rekisteröi
    /// tapahtumakuuntelijat välilehteä avattaessa.
    /// </summary>
    private void OnEnable()
    {
        if (toggle == null)
            return;

        RefreshSelection();

        toggle.onValueChanged.AddListener(OnVSyncChanged);

        if (SettingsManager.Instance != null)
            SettingsManager.Instance.OnSettingsReset += RefreshSelection;
    }

    /// <summary>
    /// Poistaa tapahtumakuuntelijat
    /// välilehteä suljettaessa.
    /// </summary>
    private void OnDisable()
    {
        if (toggle != null)
            toggle.onValueChanged.RemoveListener(OnVSyncChanged);

        if (SettingsManager.Instance != null)
            SettingsManager.Instance.OnSettingsReset -= RefreshSelection;
    }

    /// <summary>
    /// Päivittää Togglesta näkyvän arvon
    /// muuttamatta itse asetusta.
    /// </summary>
    private void RefreshSelection()
    {
        if (SettingsManager.Instance == null)
            return;

        toggle.SetIsOnWithoutNotify(
            SettingsManager.Instance.GetVSync());
    }

    /// <summary>
    /// Välittää käyttäjän valitseman VSync-asetuksen
    /// SettingsManagerille.
    /// </summary>
    private void OnVSyncChanged(bool enabled)
    {
        if (SettingsManager.Instance == null)
            return;

        SettingsManager.Instance.SetVSync(enabled);
    }
}