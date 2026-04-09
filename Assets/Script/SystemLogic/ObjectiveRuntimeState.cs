using UnityEngine;

public sealed class ObjectiveContext
{
    public ObjectiveContext(PlayerFollowMouse playerMovement, PlayerHealth playerHealth, Vector2 playerStartPosition)
    {
        PlayerMovement = playerMovement;
        PlayerHealth = playerHealth;
        PlayerStartPosition = playerStartPosition;
    }

    public PlayerFollowMouse PlayerMovement { get; }
    public PlayerHealth PlayerHealth { get; }
    public Vector2 PlayerStartPosition { get; }
}

public sealed class ObjectiveRuntimeState
{
    public ObjectiveRuntimeState(ObjectiveData definition)
    {
        Definition = definition;
        Reset();
    }

    public ObjectiveData Definition { get; }
    public int CurrentCount { get; private set; }
    public float SurviveTimer { get; private set; }
    public int RequiredCount => Mathf.Max(1, Definition != null ? Definition.requiredCount : 1);
    public bool IsCompleted => CurrentCount >= RequiredCount;

    public void Reset()
    {
        CurrentCount = 0;
        SurviveTimer = 0f;
    }

    public bool AddProgress(int amount = 1)
    {
        if (amount <= 0 || IsCompleted)
            return false;

        int previous = CurrentCount;
        CurrentCount = Mathf.Clamp(CurrentCount + amount, 0, RequiredCount);
        return CurrentCount != previous;
    }

    public bool SetSurviveTimer(float value)
    {
        float clampedValue = Mathf.Max(0f, value);
        if (Mathf.Approximately(SurviveTimer, clampedValue))
            return false;

        SurviveTimer = clampedValue;
        return true;
    }

    public bool ResetProgress()
    {
        if (CurrentCount == 0 && Mathf.Approximately(SurviveTimer, 0f))
            return false;

        Reset();
        return true;
    }

    public bool Complete()
    {
        if (IsCompleted)
            return false;

        CurrentCount = RequiredCount;
        return true;
    }
}
