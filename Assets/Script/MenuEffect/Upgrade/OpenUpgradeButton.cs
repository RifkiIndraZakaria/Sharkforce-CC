using UnityEngine;

public class OpenUpgradeButton : MonoBehaviour
{
    [SerializeField] private string upgradeSceneName = "Upgrade";
    [SerializeField] private string transitionTitle = "Garage";
    [SerializeField] private string transitionSubtitle = "Upgrade Robot";

    public void OpenUpgrade()
    {
        Transition.Instance?.TransitionToScene(
            upgradeSceneName,
            transitionTitle,
            transitionSubtitle
        );
    }
}
