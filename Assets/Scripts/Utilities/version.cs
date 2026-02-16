using UnityEngine;
using TMPro;

public class version : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI versionText;
    private string cachedVersionDisplay;

    void Awake()
    {
        // Cache the component reference
        if (versionText == null)
            versionText = GetComponent<TextMeshProUGUI>();
    }

    void Start()
    {
        UpdateVersionDisplay();
    }

    private void UpdateVersionDisplay()
    {
        if (versionText == null)
            return;

        cachedVersionDisplay = $"v{Application.version}";
        versionText.text = cachedVersionDisplay;
    }
}
