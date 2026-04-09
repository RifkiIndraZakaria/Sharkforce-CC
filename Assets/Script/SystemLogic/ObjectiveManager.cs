using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[DefaultExecutionOrder(-40)]
public class ObjectiveManager : MonoBehaviour
{
    public static ObjectiveManager Instance { get; private set; }

    private readonly List<ObjectiveRuntimeState> activeObjectives = new List<ObjectiveRuntimeState>();

    private ObjectiveContext activeContext;
    private bool requireAllObjectives = true;
    private bool hasRaisedCompletion;

    public event Action<ObjectiveRuntimeState> ObjectiveUpdated;
    public event Action<ObjectiveRuntimeState> ObjectiveCompleted;
    public event Action ObjectivesSatisfied;

    public IReadOnlyList<ObjectiveRuntimeState> ActiveObjectives => activeObjectives;
    public bool HasActiveSession => activeObjectives.Count > 0;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
    }

    private void Update()
    {
        if (!HasActiveSession)
            return;

        for (int i = 0; i < activeObjectives.Count; i++)
            EvaluateFrameDrivenObjective(activeObjectives[i]);
    }

    public void BeginSession(ObjectiveData[] objectiveDefinitions, bool requireAll, ObjectiveContext context)
    {
        ClearObjectives();

        if (objectiveDefinitions == null || objectiveDefinitions.Length == 0)
            return;

        activeContext = context;
        requireAllObjectives = requireAll;
        hasRaisedCompletion = false;

        foreach (ObjectiveData definition in objectiveDefinitions)
        {
            if (definition == null)
                continue;

            activeObjectives.Add(new ObjectiveRuntimeState(definition));
        }
    }

    public void ClearObjectives()
    {
        activeObjectives.Clear();
        activeContext = null;
        requireAllObjectives = true;
        hasRaisedCompletion = false;
    }

    public void ReportDash()
    {
        ReportObjective(TutorialObjectiveType.Dash, string.Empty, string.Empty);
    }

    public void ReportDestroyObject(string tag)
    {
        ReportObjective(TutorialObjectiveType.DestroyByTag, tag, string.Empty);
    }

    public void ReportDestroyById(string id)
    {
        ReportObjective(TutorialObjectiveType.DestroyObject, string.Empty, id);
    }

    public void ReportCollectItem(string tag)
    {
        ReportObjective(TutorialObjectiveType.CollectItem, tag, string.Empty);
    }

    public void ReportEnterWater()
    {
        ReportObjective(TutorialObjectiveType.EnterWater, string.Empty, string.Empty);
    }

    public void ReportEnterZone(string id)
    {
        ReportObjective(TutorialObjectiveType.EnterZone, string.Empty, id);
    }

    public void ReportCustomObjective(string id)
    {
        ReportObjective(TutorialObjectiveType.Custom, string.Empty, id);
    }

    private void EvaluateFrameDrivenObjective(ObjectiveRuntimeState objective)
    {
        if (objective == null || objective.IsCompleted)
            return;

        switch (objective.Definition.objectiveType)
        {
            case TutorialObjectiveType.Move:
                EvaluateMoveObjective(objective);
                break;
            case TutorialObjectiveType.ReachPosition:
                EvaluateReachPositionObjective(objective);
                break;
            case TutorialObjectiveType.SurviveTime:
                EvaluateSurviveTimeObjective(objective);
                break;
        }
    }

    private void EvaluateMoveObjective(ObjectiveRuntimeState objective)
    {
        if (activeContext?.PlayerMovement == null)
            return;

        Vector2 moved = (Vector2)activeContext.PlayerMovement.transform.position - activeContext.PlayerStartPosition;
        float dot = Vector2.Dot(moved.normalized, objective.Definition.moveDirection.normalized);

        if (dot > 0.5f && moved.magnitude >= objective.Definition.moveDistance)
            ApplyProgressChange(objective, runtime => runtime.AddProgress());
    }

    private void EvaluateReachPositionObjective(ObjectiveRuntimeState objective)
    {
        if (activeContext?.PlayerMovement == null)
            return;

        if (objective.Definition.targetPosition == null)
        {
            Debug.LogWarning($"[ObjectiveManager] Objective '{objective.Definition.objectiveDescription}' butuh targetPosition, tetapi belum di-assign.");
            return;
        }

        float distance = Vector2.Distance(
            activeContext.PlayerMovement.transform.position,
            objective.Definition.targetPosition.position
        );

        if (distance <= objective.Definition.reachRadius)
            ApplyProgressChange(objective, runtime => runtime.AddProgress());
    }

    private void EvaluateSurviveTimeObjective(ObjectiveRuntimeState objective)
    {
        if (activeContext?.PlayerHealth != null && activeContext.PlayerHealth.IsDead)
        {
            ApplyProgressChange(objective, runtime => runtime.ResetProgress());
            return;
        }

        ApplyProgressChange(objective, runtime =>
        {
            bool changed = runtime.SetSurviveTimer(runtime.SurviveTimer + Time.deltaTime);
            if (runtime.SurviveTimer >= objective.Definition.surviveSeconds)
                changed |= runtime.Complete();

            return changed;
        });
    }

    private void ReportObjective(TutorialObjectiveType type, string tag, string id)
    {
        if (!HasActiveSession)
            return;

        foreach (ObjectiveRuntimeState objective in activeObjectives)
        {
            if (objective == null || objective.IsCompleted)
                continue;

            ObjectiveData definition = objective.Definition;
            if (definition.objectiveType != type)
                continue;

            if (!string.IsNullOrEmpty(definition.targetTag) && definition.targetTag != tag)
                continue;

            if (!string.IsNullOrEmpty(definition.objectiveId) && definition.objectiveId != id)
                continue;

            ApplyProgressChange(objective, runtime => runtime.AddProgress());
            break;
        }
    }

    private void ApplyProgressChange(ObjectiveRuntimeState objective, Func<ObjectiveRuntimeState, bool> applyChange)
    {
        bool wasCompleted = objective.IsCompleted;
        if (!applyChange(objective))
            return;

        ObjectiveUpdated?.Invoke(objective);

        if (!wasCompleted && objective.IsCompleted)
            ObjectiveCompleted?.Invoke(objective);

        if (!hasRaisedCompletion && AreObjectivesSatisfied())
        {
            hasRaisedCompletion = true;
            ObjectivesSatisfied?.Invoke();
        }
    }

    private bool AreObjectivesSatisfied()
    {
        if (activeObjectives.Count == 0)
            return false;

        return requireAllObjectives
            ? activeObjectives.All(objective => objective.IsCompleted)
            : activeObjectives.Any(objective => objective.IsCompleted);
    }
}
