using UnityEngine;

namespace ARKlinikNusantara.Visuals
{
    /// <summary>
    /// Memberikan efek visual 'Game Juice' pada bahan herbal & alat medis yang melayang di ruang AR:
    /// 1. Bobbing vertikal halus (gerakan mengapung sinusoidal naik-turun).
    /// 2. Rotasi horizontal lambat (idle 360 showcase spin).
    /// 3. Efek breathing scale halus agar tampak hidup dan menarik disentuh siswa.
    /// </summary>
    public class ARItemFloatingJuice : MonoBehaviour
    {
        [Header("Konfigurasi Mengapung (Bobbing)")]
        [SerializeField] private float bobHeight = 0.045f;
        [SerializeField] private float bobSpeed = 1.8f;

        [Header("Konfigurasi Rotasi")]
        [SerializeField] private float rotateSpeed = 22f;

        [Header("Konfigurasi Denyut Nafas (Pulse)")]
        [SerializeField] private float pulseScale = 0.025f;
        [SerializeField] private float pulseSpeed = 1.4f;

        private Vector3 initialLocalPos;
        private Vector3 initialScale;
        private float randomOffset;

        private void Start()
        {
            initialLocalPos = transform.localPosition;
            initialScale = transform.localScale;
            randomOffset = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            float time = Time.time * bobSpeed + randomOffset;

            // 1. Mengapung vertikal halus
            float newY = initialLocalPos.y + Mathf.Sin(time) * bobHeight;
            transform.localPosition = new Vector3(initialLocalPos.x, newY, initialLocalPos.z);

            // 2. Rotasi 360 derajat santai
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);

            // 3. Efek breathing scale halus
            if (pulseScale > 0.001f)
            {
                float scaleMod = 1f + Mathf.Sin(Time.time * pulseSpeed + randomOffset) * pulseScale;
                transform.localScale = initialScale * scaleMod;
            }
        }
    }
}
