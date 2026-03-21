using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class UIFlicker : MonoBehaviour
{
    public enum FlickerType
    {
        Subtle,    // Kedip halus — seperti lampu hampir mati
        Glitch,    // Kedip acak cepat — seperti listrik tidak stabil
        Pulse      // Berdenyut teratur — seperti sinyal
    }

    [Header("Setting")]
    [SerializeField] private FlickerType flickerType = FlickerType.Subtle;
    [SerializeField] private float minAlpha = 0.4f;
    [SerializeField] private float maxAlpha = 1f;
    //[SerializeField] private bool affectColor = true; // false = hanya alpha

    [Header("Subtle")]
    [SerializeField] private float subtleSpeed = 2f;
    [SerializeField] private float subtleIntensity = 0.15f;

    [Header("Glitch")]
    [SerializeField] private float glitchInterval = 0.1f;  // jeda antar kedip
    [SerializeField] private float glitchDuration = 0.05f; // lama satu kedip
    [SerializeField] private int glitchBurstCount = 3;     // kedip per burst

    [Header("Pulse")]
    [SerializeField] private float pulseSpeed = 1f;

    private Image image;
    private TMP_Text tmpText;
    private Color originalColor;

    private void Awake()
    {
        image = GetComponent<Image>();
        tmpText = GetComponent<TMP_Text>();

        // Simpan warna asli
        originalColor = image != null ? image.color :
                        tmpText != null ? tmpText.color : Color.white;
    }

    private void Start()
    {
        switch (flickerType)
        {
            case FlickerType.Subtle: StartCoroutine(SubtleFlicker()); break;
            case FlickerType.Glitch: StartCoroutine(GlitchFlicker()); break;
            case FlickerType.Pulse: StartCoroutine(PulseFlicker()); break;
        }
    }

    private IEnumerator SubtleFlicker()
    {
        float offset = Random.Range(0f, 100f); // random start supaya tidak sinkron

        while (true)
        {
            float noise = Mathf.PerlinNoise(Time.time * subtleSpeed + offset, 0f);
            float alpha = Mathf.Lerp(maxAlpha - subtleIntensity, maxAlpha, noise);

            SetAlpha(alpha);
            yield return null;
        }
    }

    private IEnumerator GlitchFlicker()
    {
        while (true)
        {
            // Tunggu interval sebelum burst berikutnya
            yield return new WaitForSeconds(Random.Range(glitchInterval, glitchInterval * 4f));

            // Burst — kedip beberapa kali cepat
            int burstCount = Random.Range(1, glitchBurstCount + 1);
            for (int i = 0; i < burstCount; i++)
            {
                // Kedip mati
                SetAlpha(minAlpha);
                yield return new WaitForSeconds(glitchDuration);

                // Kedip nyala
                SetAlpha(maxAlpha);
                yield return new WaitForSeconds(glitchDuration);
            }

            // Kadang mati agak lama setelah burst
            if (Random.value < 0.3f)
            {
                SetAlpha(minAlpha);
                yield return new WaitForSeconds(Random.Range(0.1f, 0.4f));
                SetAlpha(maxAlpha);
            }
        }
    }

    private IEnumerator PulseFlicker()
    {
        while (true)
        {
            float t = (Mathf.Sin(Time.time * pulseSpeed * Mathf.PI * 2f) + 1f) / 2f;
            float alpha = Mathf.Lerp(minAlpha, maxAlpha, t);
            SetAlpha(alpha);
            yield return null;
        }
    }

    private void SetAlpha(float alpha)
    {
        Color c = originalColor;
        c.a = alpha;

        if (image != null) image.color = c;
        if (tmpText != null) tmpText.color = c;
    }

    // Bisa dipanggil dari luar untuk ganti tipe flicker saat runtime
    public void SetFlickerType(FlickerType type)
    {
        StopAllCoroutines();
        flickerType = type;

        switch (flickerType)
        {
            case FlickerType.Subtle: StartCoroutine(SubtleFlicker()); break;
            case FlickerType.Glitch: StartCoroutine(GlitchFlicker()); break;
            case FlickerType.Pulse: StartCoroutine(PulseFlicker()); break;
        }
    }
}
