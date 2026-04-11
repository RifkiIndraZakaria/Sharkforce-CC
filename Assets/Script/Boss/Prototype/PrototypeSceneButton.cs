using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class PrototypeSceneButton : MonoBehaviour
{
    [SerializeField] private string targetSceneName;
    [SerializeField] private bool useCurrentSceneIfEmpty = false;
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
            targetButton.onClick.RemoveListener(LoadTargetScene);
            targetButton.onClick.AddListener(LoadTargetScene);
        }
    }

    private void OnDisable()
    {
        if (targetButton != null)
            targetButton.onClick.RemoveListener(LoadTargetScene);
    }

    public void LoadTargetScene()
    {
        string sceneName = targetSceneName;

        if (string.IsNullOrWhiteSpace(sceneName) && useCurrentSceneIfEmpty)
            sceneName = SceneManager.GetActiveScene().name;

        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogWarning("PrototypeSceneButton: targetSceneName belum diisi.", this);
            return;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    public void SetTargetScene(string sceneName)
    {
        targetSceneName = sceneName;
    }
}
