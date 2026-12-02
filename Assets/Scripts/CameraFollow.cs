using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Mode Fixed (Saat Berada di Lokasi)")]
    [Tooltip("Jika aktif, kamera diam (fixed) saat berada di lokasi dan hanya follow saat traveling.")]
    public bool fixedWhenIdle = true;

    [Tooltip("Posisi fixed kamera di lokasi (biarkan kosong untuk otomatis pakai posisi awal Main Camera di scene).")]
    public Transform fixedAnchor;

    [Tooltip("Orthographic Size saat mode fixed (0 = otomatis pakai Size awal Main Camera di scene).")]
    public float fixedZoomSize = 0f;

    [Tooltip("Kecepatan kamera kembali halus ke posisi fixed setelah sampai di lokasi tujuan.")]
    public float returnToFixedSpeed = 4f;

    [Header("Mode Travel (Zoom Out & Follow)")]
    public Transform target; // Referensi ke objek Player
    public float smoothSpeed = 5f; // Kehalusan pergerakan kamera saat mengikuti Player
    public Vector3 offset = new Vector3(0f, 3.4f, -10f); // Jarak kamera dari Player saat traveling

    [Tooltip("Seberapa jauh kamera zoom out saat mulai traveling (ditambahkan ke Size normal kamera).")]
    public float travelZoomOutAmount = 1.5f;

    [Tooltip("Kehalusan animasi zoom out dan zoom in.")]
    public float zoomSmoothSpeed = 3f;

    [Tooltip("Jeda singkat (detik) agar kamera mulai zoom out dulu sebelum mengejar Player.")]
    public float followDelayAfterZoom = 0.2f;

    [Header("Batas Kamera (Opsional — dipakai jika Fixed When Idle dimatikan)")]
    public bool useBounds = false;
    public float minX = -10f;
    public float maxX = 10f;
    public float minY = -10f;
    public float maxY = 10f;

    [HideInInspector] public bool ignoreBounds = false;

    public bool IsTravelMode { get; private set; }

    private Camera cam;
    private Vector3 fixedPosition;
    private float baseFixedZoom;
    private float travelElapsed;

    void Start()
    {
        cam = GetComponent<Camera>();
        fixedPosition = fixedAnchor != null ? fixedAnchor.position : transform.position;

        if (cam != null && cam.orthographic)
        {
            baseFixedZoom = fixedZoomSize > 0f ? fixedZoomSize : cam.orthographicSize;
            cam.orthographicSize = baseFixedZoom;
        }
    }

    public void SetTravelMode(bool traveling)
    {
        IsTravelMode = traveling;
        if (traveling)
        {
            travelElapsed = 0f;
        }
    }

    // Opsional: bisa dipanggil jika lokasi tertentu butuh posisi/zoom fixed khusus
    public void SetFixedView(Vector2 worldPos, float orthoSize = 0f)
    {
        fixedPosition = new Vector3(worldPos.x, worldPos.y, transform.position.z);
        if (orthoSize > 0f)
        {
            baseFixedZoom = orthoSize;
        }
    }

    void LateUpdate()
    {
        // 1. Transisi Zoom (halus zoom out saat travel, halus zoom in kembali saat sampai di lokasi)
        if (cam != null && cam.orthographic)
        {
            float targetZoom = IsTravelMode ? (baseFixedZoom + travelZoomOutAmount) : baseFixedZoom;
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, targetZoom, zoomSmoothSpeed * Time.deltaTime);
        }

        // 2. Transisi Posisi Kamera
        if (IsTravelMode)
        {
            travelElapsed += Time.deltaTime;

            if (travelElapsed >= followDelayAfterZoom && target != null)
            {
                Vector3 desiredPosition = target.position + offset;
                desiredPosition.z = transform.position.z;

                Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
                smoothedPosition.z = transform.position.z;
                transform.position = smoothedPosition;
            }
        }
        else if (fixedWhenIdle)
        {
            Vector3 desiredFixed = fixedAnchor != null ? fixedAnchor.position : fixedPosition;
            desiredFixed.z = transform.position.z;

            Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredFixed, returnToFixedSpeed * Time.deltaTime);
            smoothedPosition.z = transform.position.z;
            transform.position = smoothedPosition;
        }
        else if (target != null)
        {
            Vector3 desiredPosition = target.position + offset;

            if (useBounds && !ignoreBounds)
            {
                desiredPosition.x = Mathf.Clamp(desiredPosition.x, minX, maxX);
                desiredPosition.y = Mathf.Clamp(desiredPosition.y, minY, maxY);
            }

            Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
            smoothedPosition.z = transform.position.z;
            transform.position = smoothedPosition;
        }
    }

    // Menggeser posisi kamera secara instan saat Origin Shift
    public void ShiftPosition(float offsetX)
    {
        Vector3 pos = transform.position;
        pos.x += offsetX;
        transform.position = pos;
    }
}
