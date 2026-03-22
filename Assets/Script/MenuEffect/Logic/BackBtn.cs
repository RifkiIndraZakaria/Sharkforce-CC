using UnityEngine;

public class BackButton : MonoBehaviour
{
    [SerializeField] private string targetScene = "MainMenu";
    [SerializeField] private float transitionDelay = 0f;

    public void OnBack()
    {
        if (transitionDelay > 0f)
            StartCoroutine(DelayedBack());
        else
            GoBack();
    }

    private void GoBack()
    {
        Time.timeScale = 1f; // pastikan tidak masih pause
        Transition.Instance?.TransitionToScene(targetScene);
    }

    private System.Collections.IEnumerator DelayedBack()
    {
        yield return new WaitForSeconds(transitionDelay);
        GoBack();
    }
}