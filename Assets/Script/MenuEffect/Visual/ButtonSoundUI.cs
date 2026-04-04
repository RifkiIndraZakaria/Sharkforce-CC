using UnityEngine;
using UnityEngine.EventSystems; // Wajib untuk interaksi UI
using UnityEngine.UI;

[RequireComponent(typeof(Selectable))]
public class ButtonSoundUI : MonoBehaviour, ISelectHandler, IPointerEnterHandler, IPointerClickHandler, ISubmitHandler
{
    [Header("Audio SFX")]
    public AudioClip highlightSound;
    public AudioClip clickSound;

    // Tambahkan variabel untuk menyimpan referensi komponen Selectable (Button)
    private Selectable selectable;

    private void Awake()
    {
        // Ambil komponen saat game dimulai
        selectable = GetComponent<Selectable>();
    }

    // 1. Highlight via Keyboard / Controller
    public void OnSelect(BaseEventData eventData)
    {
        PlaySFX(highlightSound);
    }

    // 2. Highlight via Kursor Mouse
    public void OnPointerEnter(PointerEventData eventData)
    {
        PlaySFX(highlightSound);
    }

    // 3. Klik Kiri Mouse
    public void OnPointerClick(PointerEventData eventData)
    {
        PlaySFX(clickSound);
    }

    // 4. Tekan Enter / Space di Keyboard, atau tombol "X/A" di Controller
    public void OnSubmit(BaseEventData eventData)
    {
        PlaySFX(clickSound);
    }

    // Fungsi bantuan untuk memanggil SoundManager
    private void PlaySFX(AudioClip clip)
    {
        // CEK DI SINI: Jika tombol sedang tidak bisa diklik (disabled), jangan mainkan suara
        if (selectable != null && !selectable.interactable)
        {
            return;
        }

        if (clip != null && SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFX(clip);
        }
    }
}