using System.Collections;
using UnityEngine;

/// <summary>
/// Pemutar animasi page turn archive berbasis satu Animator di root TurnEffect.
/// Trigger yang dipakai:
/// - TurnLeftPage
/// - TurnRightPage
/// </summary>
public class ArchivePageTurnEffect : MonoBehaviour
{
    private static readonly int TurnLeftPageTrigger = Animator.StringToHash("TurnLeftPage");
    private static readonly int TurnRightPageTrigger = Animator.StringToHash("TurnRightPage");

    [Header("References")]
    [SerializeField] private Animator turnAnimator;
    [SerializeField] private CanvasGroup turnCanvasGroup;

    [Header("Animasi")]
    [SerializeField] private float duration = 0.35f;

    [Header("Audio")]
    [SerializeField] private AudioClip sharedTurnClip;
    [SerializeField] private AudioClip turnLeftClip;
    [SerializeField] private AudioClip turnRightClip;

    private void Awake()
    {
        if (turnAnimator == null)
            turnAnimator = GetComponent<Animator>();

        SetVisible(false);
    }

    /// <summary>
    /// isTurnRight = true  -> trigger TurnRightPage
    /// isTurnRight = false -> trigger TurnLeftPage
    /// </summary>
    public IEnumerator PlayPageTurn(bool isTurnRight = true)
    {
        if (turnAnimator == null)
            yield break;

        SetVisible(true);
        PlayTurnAudio(isTurnRight);

        turnAnimator.Rebind();
        turnAnimator.Update(0f);
        turnAnimator.ResetTrigger(TurnLeftPageTrigger);
        turnAnimator.ResetTrigger(TurnRightPageTrigger);
        turnAnimator.SetTrigger(isTurnRight ? TurnRightPageTrigger : TurnLeftPageTrigger);

        yield return new WaitForSecondsRealtime(duration);

        SetVisible(false);
    }

    private void PlayTurnAudio(bool isTurnRight)
    {
        AudioClip clip = isTurnRight ? turnRightClip : turnLeftClip;
        if (clip == null)
            clip = sharedTurnClip;

        if (clip != null)
            SoundManager.Instance?.PlaySFX(clip);
    }

    private void SetVisible(bool visible)
    {
        if (turnCanvasGroup != null)
        {
            turnCanvasGroup.alpha = visible ? 1f : 0f;
            turnCanvasGroup.interactable = visible;
            turnCanvasGroup.blocksRaycasts = visible;
            return;
        }

        gameObject.SetActive(visible);
    }
}
