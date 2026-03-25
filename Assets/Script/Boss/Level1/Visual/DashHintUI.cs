using UnityEngine;
using System.Collections;

public class DashHintUI : MonoBehaviour
{
    private void Start()
    {
        StartCoroutine(BounceAnimation());
    }

    private IEnumerator BounceAnimation()
    {
        Vector3 originalPos = transform.localPosition;
        while (true)
        {
            float elapsed = 0f;
            while (elapsed < 0.5f)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / 0.5f;
                transform.localPosition = originalPos +
                    Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.2f;
                yield return null;
            }
        }
    }
}