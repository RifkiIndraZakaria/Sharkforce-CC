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
    [SerializeField] private string firstTransitionText = "";
    [SerializeField] private string firstSubTransitionText = "";
    [SerializeField] private string repeatTransitionText = "";
    [SerializeField] private string repeatSubTransitionText = "";

    private void Awake()
    {
        if (!string.IsNullOrWhiteSpace(flagKey))
            SaveSystem.GetBoolFlag(flagKey, defaultFlagValue);
    }

    public void Route()
    {
        SceneTransitionRequest route = GetTargetRoute();

        if (!string.IsNullOrWhiteSpace(flagKey) &&
            markFlagAsSeenOnFirstRoute &&
            !SaveSystem.GetBoolFlag(flagKey, defaultFlagValue))
        {
            SaveSystem.SetBoolFlag(flagKey, true);
        }

        LoadScene(route);
    }

    public string GetTargetScene()
    {
        return GetTargetRoute().sceneName;
    }

    public SceneTransitionRequest GetTargetRoute()
    {
        bool hasSeen = string.IsNullOrWhiteSpace(flagKey)
            ? defaultFlagValue
            : SaveSystem.GetBoolFlag(flagKey, defaultFlagValue);

        return hasSeen
            ? new SceneTransitionRequest
            {
                sceneName = repeatScene,
                useTransition = useTransition,
                transitionText = repeatTransitionText,
                subTransitionText = repeatSubTransitionText
            }
            : new SceneTransitionRequest
            {
                sceneName = firstScene,
                useTransition = useTransition,
                transitionText = firstTransitionText,
                subTransitionText = firstSubTransitionText
            };
    }

    public void ResetFlag()
    {
        if (string.IsNullOrWhiteSpace(flagKey)) return;

        SaveSystem.DeleteFlag(flagKey);
        Debug.Log($"SceneRouteByFlag: flag '{flagKey}' direset.", this);
    }

    private void LoadScene(SceneTransitionRequest request)
    {
        SceneTransitionLoader.Load(request, this);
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
