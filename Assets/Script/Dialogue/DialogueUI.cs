using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DialogueUI : MonoBehaviour
{
    [Header("Teks")]
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text dialogueText;

    [Header("Indikator")]
    [SerializeField] private GameObject nextIndicator;  // panah ▼
    [SerializeField] private AutoIndicatorAnim autoIndicator;  // teks "AUTO" yang sudah dipasang script animasi

    [Header("Tombol")]
    [SerializeField] private Button nextButton;
    [SerializeField] private Button autoButton;
    [SerializeField] private Button logButton;

    public void SetSpeaker(string name, Color color)
    {
        nameText.text = name;
        nameText.color = color;
    }

    public void SetText(string text)
    {
        dialogueText.text = text;
    }

    public void ShowNextIndicator(bool show)
    {
        nextIndicator.SetActive(show);
    }

    public void SetAutoIndicator(bool isAuto)
    {
        // 2. KODE INI TETAP SAMA SECARA TULISAN
        // Tapi sekarang ia memanggil fungsi SetActive() yang kita buat di dalam AutoIndicatorAnim.cs
        if (autoIndicator != null)
        {
            autoIndicator.SetActive(isAuto);
        }
    }
}