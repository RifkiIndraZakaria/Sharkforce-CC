using UnityEngine;

public class TutorialFocusOverride : MonoBehaviour
{
    [System.Serializable]
    public class FocusEntry
    {
        public TutorialStep step;
        [Tooltip("Target UI. Jika kosong, script akan mencoba mencari berdasarkan 'Target Name'")]
        public RectTransform focusTarget;
        [Tooltip("Nama GameObject di Hierarchy (Gunakan jika target UI di-generate secara dinamis)")]
        public string targetName;
        public Vector2 padding = new Vector2(48f, 48f);
    }

    [SerializeField] private FocusEntry[] focusEntries;

    public bool TryGetFocus(TutorialStep step, out RectTransform focusTarget, out Vector2 padding)
    {
        focusTarget = null;
        padding = Vector2.zero;

        if (step == null || focusEntries == null)
            return false;

        foreach (FocusEntry entry in focusEntries)
        {
            if (entry == null || entry.step != step)
                continue;

            // Jika referensi langsung ada, gunakan itu
            if (entry.focusTarget != null)
            {
                focusTarget = entry.focusTarget;
                padding = entry.padding;
                return true;
            }

            // Jika referensi kosong tapi ada nama, coba cari secara dinamis (Hanya untuk Menu UI)
            if (!string.IsNullOrEmpty(entry.targetName))
            {
                GameObject foundObj = GameObject.Find(entry.targetName);
                if (foundObj != null)
                {
                    focusTarget = foundObj.GetComponent<RectTransform>();
                    padding = entry.padding;
                    return focusTarget != null;
                }
            }
        }

        return false;
    }
}