using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class SceneTransitionButton : MonoBehaviour
{
    public enum RouteMode
    {
        Direct,
        RouteByFlag
    }

    [Header("Mode")]
    [SerializeField] private RouteMode routeMode = RouteMode.Direct;

    [Header("Direct Route")]
    [SerializeField] private SceneTransitionRequest directRoute = new SceneTransitionRequest
    {
        useTransition = true
    };

    [Header("Flag Route")]
    [SerializeField] private SceneRouteByFlag sceneRouteByFlag;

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
            targetButton.onClick.RemoveListener(HandleClick);
            targetButton.onClick.AddListener(HandleClick);
        }
    }

    private void OnDisable()
    {
        if (targetButton != null)
            targetButton.onClick.RemoveListener(HandleClick);
    }

    public void HandleClick()
    {
        switch (routeMode)
        {
            case RouteMode.RouteByFlag:
                if (sceneRouteByFlag == null)
                {
                    Debug.LogWarning("SceneTransitionButton: SceneRouteByFlag belum di-assign.", this);
                    return;
                }

                sceneRouteByFlag.Route();
                return;

            default:
                SceneTransitionLoader.Load(directRoute, this);
                return;
        }
    }

    public void SetDirectRoute(SceneTransitionRequest request)
    {
        directRoute = request;
        routeMode = RouteMode.Direct;
    }

    public void SetRouteByFlag(SceneRouteByFlag routeByFlag)
    {
        sceneRouteByFlag = routeByFlag;
        routeMode = RouteMode.RouteByFlag;
    }

    public void SetTargetButton(Button button)
    {
        targetButton = button;
    }
}
