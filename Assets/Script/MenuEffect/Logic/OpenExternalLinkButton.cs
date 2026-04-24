using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class OpenExternalLinkButton : MonoBehaviour
{
    [Header("Link")]
    [SerializeField] private string targetUrl = "https://forms.gle/f78ddhebMsUygvYc6";

    [Header("Button")]
    [SerializeField] private Button targetButton;

    private void Reset()
    {
        targetButton = GetComponent<Button>();
    }

    private void Awake()
    {
        if (targetButton == null)
            targetButton = GetComponent<Button>();
    }

    private void OnEnable()
    {
        if (targetButton != null)
        {
            targetButton.onClick.RemoveListener(OpenLink);
            targetButton.onClick.AddListener(OpenLink);
        }
    }

    private void OnDisable()
    {
        if (targetButton != null)
            targetButton.onClick.RemoveListener(OpenLink);
    }

    public void OpenLink()
    {
        if (string.IsNullOrWhiteSpace(targetUrl))
        {
            Debug.LogWarning("OpenExternalLinkButton: targetUrl belum diisi.", this);
            return;
        }

        Application.OpenURL(targetUrl);
    }

    public void SetTargetUrl(string url)
    {
        targetUrl = url;
    }
}
