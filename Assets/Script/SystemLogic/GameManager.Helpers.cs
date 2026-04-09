using UnityEngine;

public partial class GameManager
{
    private bool TryGetSceneType(string sceneName, out SceneType sceneType)
    {
        sceneType = SceneType.MainMenu;

        if (sceneConfigs == null) return false;

        foreach (var config in sceneConfigs)
        {
            if (config == null || config.sceneName != sceneName) continue;
            sceneType = config.sceneType;
            return true;
        }

        return false;
    }

    private void ApplySceneTracking(SceneType sceneType)
    {
        switch (sceneType)
        {
            case SceneType.LevelTutorial:
            case SceneType.Level1:
            case SceneType.Level2:
                StartSession();
                return;
            default:
                isTracking = false;
                return;
        }
    }
}