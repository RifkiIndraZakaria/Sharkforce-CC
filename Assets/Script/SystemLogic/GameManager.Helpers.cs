using UnityEngine;

public partial class GameManager
{
    private bool TryGetSceneType(string sceneName, out SceneType sceneType)
    {
        foreach (var config in sceneConfigs)
        {
            if (config.sceneName != sceneName)
                continue;

            sceneType = config.sceneType;
            return true;
        }

        sceneType = SceneType.MainMenu;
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
