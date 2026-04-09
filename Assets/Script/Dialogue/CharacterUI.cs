using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using DG.Tweening;

public class CharacterUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Image characterImage;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform rectTransform;

    [Header("Setting")]
    [SerializeField] private bool isLeftSide = true;
    [SerializeField] private float dimAlpha = 0.5f;
    [SerializeField] private float slideDistance = 200f;
    [SerializeField] private float slideDuration = 0.5f;
    [SerializeField] private float highlightSpeed = 4f;
    [SerializeField] private float swapDuration = 0.2f; // durasi fade saat ganti karakter

    private CharacterData currentData;
    private Vector2 originalPosition;
    private float targetAlpha;
    private int currentCharacterIndex = -1;
    private Coroutine bounceCoroutine;

    private void Awake()
    {
        originalPosition = rectTransform.anchoredPosition;
        canvasGroup.alpha = 0f;
    }

    private void Update()
    {
        canvasGroup.alpha = Mathf.Lerp(canvasGroup.alpha, targetAlpha,
                            Time.deltaTime * highlightSpeed);
    }

    // Dipanggil saat scene dimulai
    public void SlideIn(CharacterData[] characters, int startIndex = 0)
    {
        if (characters == null || characters.Length == 0)
        {
            HideInstant();
            return;
        }

        currentCharacterIndex = startIndex;
        currentData = characters[startIndex];
        SetCharacterSprite(currentData, 0);

        StartCoroutine(SlideInAnimation());
    }

    public void HideInstant()
    {
        targetAlpha = 0f;
        currentCharacterIndex = -1;
        currentData = null;

        if (rectTransform != null)
        {
            rectTransform.DOKill();
            rectTransform.anchoredPosition = originalPosition;
        }

        if (canvasGroup != null)
            canvasGroup.alpha = 0f;
    }

    // Dipanggil saat baris dialog berganti — ganti karakter jika index berbeda
    public void UpdateCharacter(CharacterData[] characters, int index,
                                int expressionIndex, bool isSpeaking)
    {
        if (characters == null || index >= characters.Length) return;
        if (index == currentCharacterIndex) return;

        currentCharacterIndex = index;
        currentData = characters[index];

        // Tentukan ekspresi akhir setelah swap
        int targetExpression = isSpeaking
            ? expressionIndex
            : currentData.idleExpressionIndex;

        StartCoroutine(SwapCharacter(currentData, targetExpression));
    }

    private IEnumerator SwapCharacter(CharacterData newData, int targetExpression)
    {
        float elapsed = 0f;
        float startAlpha = canvasGroup.alpha;

        // Fade out
        while (elapsed < swapDuration)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f,
                                 elapsed / swapDuration);
            yield return null;
        }

        // Set sprite langsung ke ekspresi yang benar
        SetCharacterSprite(newData, targetExpression);

        // Fade in
        elapsed = 0f;
        while (elapsed < swapDuration)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(0f, targetAlpha,
                                 elapsed / swapDuration);
            yield return null;
        }

        canvasGroup.alpha = targetAlpha;
    }

    private void SetCharacterSprite(CharacterData data, int expressionIndex)
    {
        if (data == null) return;
        if (data.expressions.Length == 0) return;

        int safeIndex = Mathf.Clamp(expressionIndex, 0,
                                data.expressions.Length - 1);
        characterImage.sprite = data.expressions[safeIndex];

        // Flip karakter di sisi kanan
        rectTransform.localScale = isLeftSide
            ? new Vector3(1f, 1f, 1f)
            : new Vector3(-1f, 1f, 1f);
    }

    public void SetHighlight(bool isHighlighted)
    {
        bool wasDim = targetAlpha == dimAlpha;
        targetAlpha = isHighlighted ? 1f : dimAlpha;

        // DOTween untuk memudarkan (fade) warna karakter
        canvasGroup.DOFade(targetAlpha, 0.2f);

        // Jika karakter mulai bicara, buat efek lompat (Bounce)
        if (isHighlighted && wasDim)
        {
            // Hentikan animasi lompat sebelumnya agar tidak bertumpuk
            rectTransform.DOKill();

            // Kembalikan ke posisi awal dulu
            rectTransform.anchoredPosition = originalPosition;

            // DOTween: Pindah sumbu Y naik 15 pixel, dalam waktu 0.15 detik, 
            // SetLoops(2, Yoyo) artinya: Naik (1), lalu kembali turun (2).
            rectTransform.DOAnchorPosY(originalPosition.y + 15f, 0.15f)
                         .SetLoops(2, LoopType.Yoyo)
                         .SetEase(Ease.OutQuad);
        }
    }

    public void SetExpression(int expressionIndex)
    {
        if (currentData == null) return;
        int safeIndex = Mathf.Clamp(expressionIndex, 0,
                                currentData.expressions.Length - 1);
        characterImage.sprite = currentData.expressions[safeIndex];
    }

    public void SetIdle()
    {
        if (currentData == null) return;
        SetExpression(currentData.idleExpressionIndex);
    }

    private IEnumerator SlideInAnimation()
    {
        float offsetX = isLeftSide ? -slideDistance : slideDistance;
        Vector2 startPos = new Vector2(
            originalPosition.x + offsetX,
            originalPosition.y
        );

        float elapsed = 0f;
        canvasGroup.alpha = dimAlpha;
        targetAlpha = dimAlpha;

        while (elapsed < slideDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / slideDuration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);

            rectTransform.anchoredPosition = Vector2.Lerp(
                startPos, originalPosition, eased
            );

            yield return null;
        }

        rectTransform.anchoredPosition = originalPosition;
    }

    private IEnumerator BounceAnimation()
    {
        float duration = 0.15f;
        float elapsed = 0f;
        Vector2 startPos = rectTransform.anchoredPosition;
        Vector2 targetPos = startPos + new Vector2(0, 15f); // Lompat 15 pixel ke atas

        // Naik
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            rectTransform.anchoredPosition = Vector2.Lerp(startPos, targetPos, elapsed / duration);
            yield return null;
        }

        elapsed = 0f;

        // Turun kembali
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            rectTransform.anchoredPosition = Vector2.Lerp(targetPos, startPos, elapsed / duration);
            yield return null;
        }

        rectTransform.anchoredPosition = startPos;
    }
}
