using UnityEngine;

public class DustParticleController : MonoBehaviour
{
    [Header("Emission")]
    [SerializeField] private float minEmission = 3f;
    [SerializeField] private float maxEmission = 12f;
    [SerializeField] private float changeSpeed = 0.5f; // kecepatan perubahan density

    private ParticleSystem dustParticle;
    private ParticleSystem.EmissionModule emission;
    private float targetEmission;
    private float currentEmission;

    private void Awake()
    {
        dustParticle = GetComponent<ParticleSystem>();
        emission = dustParticle.emission;
        currentEmission = minEmission;
        targetEmission = Random.Range(minEmission, maxEmission);
    }

    private void Update()
    {
        // Perlahan ubah emission rate ke target
        currentEmission = Mathf.MoveTowards(currentEmission, targetEmission,
                          changeSpeed * Time.deltaTime);

        emission.rateOverTime = currentEmission;

        // Pilih target baru saat sudah dekat
        if (Mathf.Abs(currentEmission - targetEmission) < 0.1f)
            targetEmission = Random.Range(minEmission, maxEmission);
    }
}
