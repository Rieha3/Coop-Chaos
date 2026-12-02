using System.Collections;
using TMPro;
using UnityEngine;

public class SaveTextShower : MonoBehaviour
{
    public Canvas GameSavedCanvas { get; private set; }
    private TextMeshProUGUI savedGameText;

    [SerializeField] private float fadeSpeed = 0.33f;
    [SerializeField] private float startDelay = 1f;
    [SerializeField] private float waitTime = 0.33f;

    [SerializeField] private Color startColor;
    [SerializeField] private Color endColor;
    void Start()
    {
        GameSavedCanvas = GetComponentInChildren<Canvas>();
        savedGameText = GameSavedCanvas.GetComponentInChildren<TextMeshProUGUI>();

        if (savedGameText == null)
        {
            gameObject.SetActive(false);
            return;
        }

        if(GameSavedCanvas == null)
        {
            gameObject.SetActive(false);
            return;
        }
    }

    private void OnEnable()
    {
        SaveSystem.Instance.OnSave += ShowSavedGameText;
    }
    private void OnDisable()
    {
        SaveSystem.Instance.OnSave -= ShowSavedGameText;
    }

    public void ShowSavedGameText(SaveSlotData saveSlotData)
    {
        StartCoroutine(ShowGameSavedText(fadeSpeed, waitTime));
    }
    public IEnumerator ShowGameSavedText(float speed, float waitTime)
    {
        yield return new WaitForSeconds(startDelay);

        float timer = 0;
        while (savedGameText.color != endColor)
        {
            timer += Time.deltaTime;
            savedGameText.color = Color.Lerp(startColor, endColor, timer * speed);
            yield return null;
        }

        yield return new WaitForSeconds(waitTime);

        timer = 0;
        while (savedGameText.color != startColor)
        {
            timer += Time.deltaTime;
            savedGameText.color = Color.Lerp(endColor, startColor, timer * speed);
            yield return null;
        }
    }
}
