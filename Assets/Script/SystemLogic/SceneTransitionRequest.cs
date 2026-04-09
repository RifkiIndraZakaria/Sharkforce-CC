using UnityEngine;

[System.Serializable]
public class SceneTransitionRequest
{
    public string sceneName;
    public bool useTransition = true;
    public string transitionText;
    public string subTransitionText;
}

public static class SceneTransitionLoader
{
    public static void Load(SceneTransitionRequest request, Object context = null)
    {
        if (request == null)
        {
            Debug.LogWarning("SceneTransitionLoader: request null.", context);
            return;
        }

        if (string.IsNullOrWhiteSpace(request.sceneName))
        {
            Debug.LogWarning("SceneTransitionLoader: sceneName kosong.", context);
            return;
        }

        if (request.useTransition && Transition.Instance != null)
        {
            Transition.Instance.TransitionToScene(
                request.sceneName,
                request.transitionText,
                request.subTransitionText
            );
            return;
        }

        GameManager.Instance?.LoadScene(request.sceneName);
    }
}
