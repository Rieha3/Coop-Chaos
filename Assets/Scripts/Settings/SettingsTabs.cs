
using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Yleiskäyttöinen välilehtien hallintajärjestelmä.
/// Näyttää yhden sisältöpaneelin kerrallaan.
/// Välilehdet määritellään Inspectorissa.
/// </summary>
public class SettingsTabs : MonoBehaviour
{
    /// <summary>
    /// Yhden välilehden painike ja sisältöpaneeli.
    /// </summary>
    [Serializable]
    public class Tab
    {
        public string tabName;
        public Button button;
        public GameObject content;
    }

    [Header("Tabs")]
    [SerializeField] private Tab[] tabs;

    [Header("Default Tab")]
    [SerializeField, Min(0)] private int defaultTabIndex = 0;

    [Header("Runtime Information")]
    [SerializeField] private int activeTabIndex = -1;

    /// <summary>
    /// Rekisteröi painikkeiden tapahtumat.
    /// </summary>
    private void Awake()
    {
        if (tabs == null)
            return;

        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i;

            if (tabs[i] != null && tabs[i].button != null)
            {
                tabs[i].button.onClick.AddListener(
                    () => SelectTab(index));
            }
        }
    }

    /// <summary>
    /// Avaa oletusvälilehden aina,
    /// kun SettingsPanel aktivoidaan.
    /// </summary>
    private void OnEnable()
    {
        SelectTab(defaultTabIndex);
    }

    /// <summary>
    /// Aktivoi valitun sisältöpaneelin
    /// ja deaktivoi kaikki muut.
    /// </summary>
    public void SelectTab(int index)
    {
        if (tabs == null ||
            index < 0 ||
            index >= tabs.Length)
        {
            return;
        }

        for (int i = 0; i < tabs.Length; i++)
        {
            if (tabs[i] != null)
            {
                bool isSelected = i == index;

                // Näytetään vain aktiivisen välilehden sisältö.
                if (tabs[i].content != null)
                {
                    tabs[i].content.SetActive(isSelected);
                }

                // Päivitetään välilehtipainikkeen ulkoasu.
                UpdateTabStyle(tabs[i], isSelected);
            }
        }

        activeTabIndex = index;
    }

    /// <summary>
    /// Korostaa aktiivisen välilehden hyödyntämällä
    /// olemassa olevaa MenuButtonStyle-järjestelmää.
    /// Aktiivinen välilehti on täytetty,
    /// muut välilehdet ovat reunustettuja.
    /// </summary>
    private void UpdateTabStyle(Tab tab, bool isSelected)
    {
        if (tab.button == null)
            return;

        MenuButtonStyle style =
            tab.button.GetComponent<MenuButtonStyle>();

        if (style == null)
            return;

        // Valitaan välilehden visuaalinen tyyli.
        style.style = isSelected
            ? MenuButtonStyle.Style.Filled
            : MenuButtonStyle.Style.Outline;

        // Päivitetään painikkeen ulkoasu ajon aikana.
        style.Apply(false);
    }
    /// <summary>
    /// Palauttaa aktiivisen välilehden indeksin.
    /// </summary>
    public int ActiveTabIndex => activeTabIndex;
}

