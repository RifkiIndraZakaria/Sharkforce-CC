using UnityEngine;

public class TutorialStepOverride : MonoBehaviour
{
    [System.Serializable]
    public class StepOverride
    {
        public TutorialStep step;           // drag TutorialStep asset
        public GameObject[] objectsToActivate; // drag dari Hierarchy
        //public Transform[] spawnPoints;    // posisi kamera/marker (opsional)
    }

    [SerializeField] private StepOverride[] stepOverrides;

    // Cari override berdasarkan TutorialStep asset
    public StepOverride GetOverride(TutorialStep step)
    {
        foreach (var o in stepOverrides)
        {
            if (o.step == step) return o;
        }
        return null;
    }
}