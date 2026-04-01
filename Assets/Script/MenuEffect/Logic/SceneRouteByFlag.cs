using UnityEngine;

public class SceneRouteByFlag : MonoBehaviour
{
    [Header("Route Flag")]
    [SerializeField] private string flagKey = "HasSeenStoryPrologue";
    [SerializeField] private bool defaultFlagValue = false;
    [SerializeField] private bool markFlagAsSeenOnFirstRoute = true;

    [Header("Scene Target")]
    [SerializeField] private string firstScene = "StoryPrologue";
    [SerializeField] private string repeatScene = "Maps";
    [SerializeField] private bool useTransition = true;

    private void Awake()
    {
        if (!string.IsNullOrWhiteSpace(flagKey))
            SaveSystem.GetBoolFlag(flagKey, defaultFlagValue);
    }

    public void Route()
    {
        string targetScene = GetTargetScene();

        if (!string.IsNullOrWhiteSpace(flagKey) &&
            markFlagAsSeenOnFirstRoute &&
            !SaveSystem.GetBoolFlag(flagKey, defaultFlagValue))
        {
            SaveSystem.SetBoolFlag(flagKey, true);
        }

        LoadScene(targetScene);
    }

    public string GetTargetScene()
    {
        bool hasSeen = string.IsNullOrWhiteSpace(flagKey)
            ? defaultFlagValue
            : SaveSystem.GetBoolFlag(flagKey, defaultFlagValue);

        return hasSeen ? repeatScene : firstScene;
    }

    public void ResetFlag()
    {
        if (string.IsNullOrWhiteSpace(flagKey)) return;

        SaveSystem.DeleteFlag(flagKey);
        Debug.Log($"SceneRouteByFlag: flag '{flagKey}' direset.", this);
    }

    private void LoadScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogWarning("SceneRouteByFlag: sceneName kosong.", this);
            return;
        }

        if (useTransition && Transition.Instance != null)
        {
            Transition.Instance.TransitionToScene(sceneName);
            return;
        }

        GameManager.Instance?.LoadScene(sceneName);
    }

    [ContextMenu("Route Now")]
    private void RouteNowContextMenu()
    {
        Route();
    }

    [ContextMenu("Reset Route Flag")]
    private void ResetFlagContextMenu()
    {
        ResetFlag();
    }
}
