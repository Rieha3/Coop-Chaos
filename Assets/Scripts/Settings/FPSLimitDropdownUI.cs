using UnityEngine;
using TMPro;

public class FPSLimitDropdownUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TMP_Dropdown dropdown;

    // FPS-arvot samassa järjestyksessä kuin
    // Dropdownin vaihtoehdot.
    // -1 tarkoittaa Unlimited-asetusta.
    private readonly int[] fpsLimits =
    {
        30,
        60,
        120,
        144,
        -1
    };

    /// <summary>
    /// Päivittää käyttöliittymän ja rekisteröi
    /// tapahtumakuuntelijat välilehteä avattaessa.
    /// </summary>
    private void OnEnable()
    {
        if (dropdown == null)
            return;

        RefreshSelection();

        dropdown.onValueChanged.AddListener(OnFPSLimitChanged);

        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.OnSettingsReset += RefreshSelection;
            SettingsManager.Instance.OnVSyncChanged += UpdateInteractability;
        }
    }

    /// <summary>
    /// Poistaa tapahtumakuuntelijat
    /// välilehteä suljettaessa.
    /// </summary>
    private void OnDisable()
    {
        if (dropdown != null)
            dropdown.onValueChanged.RemoveListener(OnFPSLimitChanged);

        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.OnSettingsReset -= RefreshSelection;
            SettingsManager.Instance.OnVSyncChanged -= UpdateInteractability;
        }
    }

    /// <summary>
    /// Päivittää Dropdownin vastaamaan SettingsManagerin
    /// nykyistä arvoa muuttamatta itse asetusta.
    /// </summary>
    private void RefreshSelection()
    {
        if (SettingsManager.Instance == null)
            return;

        // Päivitetään Dropdownin käytettävyys VSyncin mukaan.
        UpdateInteractability(SettingsManager.Instance.GetVSync());

        int currentLimit =
            SettingsManager.Instance.GetFPSLimit();

        for (int i = 0; i < fpsLimits.Length; i++)
        {
            if (fpsLimits[i] == currentLimit)
            {
                dropdown.SetValueWithoutNotify(i);
                dropdown.RefreshShownValue();
                return;
            }
        }
    }

    /// <summary>
    /// Estää FPS-rajoituksen muuttamisen VSyncin
    /// ollessa käytössä.
    /// Säilyttää aikaisemmin valitun FPS-arvon.
    /// </summary>
    private void UpdateInteractability(bool vSyncEnabled)
    {
        if (dropdown == null)
            return;

        dropdown.interactable = !vSyncEnabled;
    }

    /// <summary>
    /// Välittää käyttäjän valitseman FPS-rajoituksen
    /// SettingsManagerille.
    /// </summary>
    private void OnFPSLimitChanged(int index)
    {
        if (SettingsManager.Instance == null)
            return;

        if (index < 0 || index >= fpsLimits.Length)
            return;

        SettingsManager.Instance.SetFPSLimit(
            fpsLimits[index]);
    }
}