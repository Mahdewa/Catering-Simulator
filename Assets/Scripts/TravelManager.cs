using UnityEngine;

[DefaultExecutionOrder(50)]
public class TravelManager : MonoBehaviour
{
    public static TravelManager Instance { get; private set; }

    [Header("Data Lokasi (TravelData)")]
    [Tooltip("Aset ScriptableObject TravelData berisi daftar semua lokasi.")]
    public TravelData travelData;

    [Tooltip("Lokasi awal saat game dimulai.")]
    public LocationId startingLocationId = LocationId.RumahMC;

    [Header("Pengaturan Jarak & Kecepatan Travel")]
    [Tooltip("Jarak default antara Parkiran (Sign) lokasi saat ini ke Parkiran (Sign) lokasi tujuan.")]
    public float travelDistance = 40f;

    [Tooltip("Kecepatan perjalanan menuju Parkiran (Sign) tujuan.")]
    public float travelSpeed = 8f;

    [Header("Lokasi Aktif & Fallback")]
    [Tooltip("GameObject lokasi yang saat ini tampil di scene (punya child SignInteractable sebagai titik parkiran).")]
    public GameObject currentLocationObj;

    [Tooltip("Prefab fallback jika lokasi di TravelData belum memiliki prefab sendiri.")]
    public GameObject defaultDestinationPrefab;

    [Header("Kendaraan / Motor (Opsional — isi nanti jika sprite motor sudah siap)")]
    [Tooltip("Biarkan kosong jika belum ada objek motor. Jika diisi, motor akan terparkir di Sign dan ikut melaju saat travel.")]
    public Transform vehicleTransform;

    public bool snapVehicleToParkingOnStart = true;
    public bool hidePlayerWhileTraveling = false;
    public float dismountOffsetX = -1.5f;

    [Header("Referensi (Auto-Find jika kosong)")]
    public PlayerMovement playerMovement;
    public CameraFollow cameraFollow;
    public ParallaxEffect parallaxEffect;

    [Tooltip("Collider sekat/pembatas yang sementara dimatikan selama travel agar bisa lewat.")]
    public Collider2D[] travelPassThroughColliders;

    public LocationId CurrentLocationId { get; private set; }

    private GameObject nextLocationObj;
    private float activeShiftX;
    private float targetParkingX;
    private bool isCarryingVehicle;
    private bool hasPendingLocationId;
    private LocationId pendingLocationId;

    private Rigidbody2D vehicleRb;
    private Collider2D vehicleCollider;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        CurrentLocationId = startingLocationId;
    }

    void Start()
    {
        if (playerMovement == null) playerMovement = FindFirstObjectByType<PlayerMovement>();
        if (cameraFollow == null) cameraFollow = FindFirstObjectByType<CameraFollow>();
        if (parallaxEffect == null) parallaxEffect = FindFirstObjectByType<ParallaxEffect>();

        if (vehicleTransform != null)
        {
            vehicleRb = vehicleTransform.GetComponent<Rigidbody2D>();
            vehicleCollider = vehicleTransform.GetComponent<Collider2D>();

            if (snapVehicleToParkingOnStart)
            {
                Transform startParking = FindParkingPoint(currentLocationObj);
                if (startParking != null)
                {
                    SetVehicleX(startParking.position.x);
                }
            }
        }
    }

    void LateUpdate()
    {
        if (isCarryingVehicle && vehicleTransform != null && playerMovement != null)
        {
            SetVehicleX(playerMovement.transform.position.x);
        }
    }

    public LocationEntry GetLocationData(LocationId id)
    {
        return travelData != null ? travelData.GetLocation(id) : null;
    }

    public bool CanTravelTo(LocationId targetId)
    {
        if (playerMovement != null && playerMovement.IsTraveling) return false;
        if (targetId == CurrentLocationId) return false;

        LocationEntry entry = GetLocationData(targetId);
        if (entry != null && !entry.isUnlocked) return false;

        return true;
    }

    // Berangkat ke lokasi berdasarkan LocationId di TravelData
    public void TravelTo(LocationId targetId)
    {
        if (!CanTravelTo(targetId))
        {
            Debug.LogWarning($"Tidak bisa travel ke {targetId} (sedang di lokasi yang sama, terkunci, atau sedang traveling).");
            return;
        }

        LocationEntry entry = GetLocationData(targetId);
        GameObject prefab = (entry != null && entry.locationPrefab != null)
            ? entry.locationPrefab
            : defaultDestinationPrefab;

        float distance = (entry != null && entry.customTravelDistance > 0f)
            ? entry.customTravelDistance
            : travelDistance;

        pendingLocationId = targetId;
        hasPendingLocationId = true;

        StartTravelInternal(prefab, distance);
    }

    // Fallback jika dipanggil langsung dengan prefab (tanpa LocationId)
    public void TravelTo(GameObject destinationPrefab = null)
    {
        hasPendingLocationId = false;
        GameObject prefab = destinationPrefab != null ? destinationPrefab : defaultDestinationPrefab;
        StartTravelInternal(prefab, travelDistance);
    }

    private void StartTravelInternal(GameObject prefabToSpawn, float distanceToUse)
    {
        if (playerMovement == null)
        {
            playerMovement = FindFirstObjectByType<PlayerMovement>();
        }

        if (playerMovement == null)
        {
            Debug.LogWarning("PlayerMovement tidak ditemukan di scene!");
            return;
        }

        if (playerMovement.IsTraveling) return;

        // 1. Tentukan patokan (anchor) dari Parkiran (SignInteractable) lokasi saat ini
        Vector3 anchorPos = GetCurrentAnchorPosition();
        Vector3 targetParkingPos = anchorPos + new Vector3(distanceToUse, 0f, 0f);
        activeShiftX = distanceToUse;
        targetParkingX = targetParkingPos.x;

        // 2. Matikan sekat sementara & aktifkan kamera mode travel (zoom out + follow)
        SetPassThroughColliders(false);
        if (cameraFollow != null)
        {
            cameraFollow.ignoreBounds = true;
            cameraFollow.SetTravelMode(true);
        }

        // 3. Jika objek motor sudah dipasang, player "naik" motor
        if (vehicleTransform != null)
        {
            playerMovement.SetPositionX(vehicleTransform.position.x);
            isCarryingVehicle = true;

            if (vehicleCollider != null)
            {
                vehicleCollider.enabled = false;
            }

            if (hidePlayerWhileTraveling)
            {
                playerMovement.SetVisualVisible(false);
            }
        }

        // 4. Spawn prefab lokasi tujuan dan sejajarkan Parkiran (Sign)-nya tepat di targetParkingPos
        if (prefabToSpawn != null)
        {
            nextLocationObj = Instantiate(prefabToSpawn, targetParkingPos, Quaternion.identity);

            Transform nextParking = FindParkingPoint(nextLocationObj);
            if (nextParking != null)
            {
                Vector3 alignDelta = targetParkingPos - nextParking.position;
                alignDelta.z = 0f;
                nextLocationObj.transform.position += alignDelta;
            }
            else if (currentLocationObj != null)
            {
                nextLocationObj.transform.position = currentLocationObj.transform.position + new Vector3(distanceToUse, 0f, 0f);
            }
        }

        // 5. Melaju otomatis ke kanan menuju Parkiran (Sign) lokasi tujuan
        playerMovement.StartTravelTo(targetParkingX, travelSpeed, OnArrivedAtDestination);
    }

    private void OnArrivedAtDestination()
    {
        isCarryingVehicle = false;

        if (hasPendingLocationId)
        {
            CurrentLocationId = pendingLocationId;
            hasPendingLocationId = false;
        }

        if (vehicleTransform != null)
        {
            SetVehicleX(targetParkingX);
        }

        // 1. Hapus lokasi lama, lalu geser lokasi baru mundur -activeShiftX agar Parkiran-nya menempati patokan awal
        if (nextLocationObj != null)
        {
            if (currentLocationObj != null)
            {
                Destroy(currentLocationObj);
            }

            Vector3 locPos = nextLocationObj.transform.position;
            locPos.x -= activeShiftX;
            nextLocationObj.transform.position = locPos;

            currentLocationObj = nextLocationObj;
            nextLocationObj = null;
        }

        // 2. Origin Shift 1 frame: geser Motor (jika ada), Player, Kamera, dan Parallax mundur -activeShiftX bersamaan
        if (vehicleTransform != null)
        {
            SetVehicleX(vehicleTransform.position.x - activeShiftX);
        }

        if (playerMovement != null)
        {
            playerMovement.ShiftPosition(-activeShiftX);
        }

        if (cameraFollow != null)
        {
            cameraFollow.ShiftPosition(-activeShiftX);
            cameraFollow.ignoreBounds = false;
            cameraFollow.SetTravelMode(false);
        }
        else if (Camera.main != null)
        {
            Vector3 camPos = Camera.main.transform.position;
            camPos.x -= activeShiftX;
            Camera.main.transform.position = camPos;
        }

        if (parallaxEffect != null)
        {
            parallaxEffect.ShiftOrigin(-activeShiftX);
        }

        // 3. Jika memakai objek motor, player turun otomatis di samping motor
        if (vehicleTransform != null && playerMovement != null)
        {
            if (hidePlayerWhileTraveling)
            {
                playerMovement.SetVisualVisible(true);
            }

            if (Mathf.Abs(dismountOffsetX) > 0.01f)
            {
                playerMovement.SetPositionX(vehicleTransform.position.x + dismountOffsetX);
            }
        }

        if (vehicleCollider != null)
        {
            vehicleCollider.enabled = true;
        }

        // 4. Aktifkan kembali sekat pembatas
        SetPassThroughColliders(true);

        Debug.Log($"Sampai di {CurrentLocationId}! Origin berhasil di-reset.");
    }

    private void SetVehicleX(float newX)
    {
        if (vehicleTransform == null) return;

        Vector3 pos = vehicleTransform.position;
        pos.x = newX;
        vehicleTransform.position = pos;

        if (vehicleRb != null)
        {
            vehicleRb.position = new Vector2(newX, vehicleRb.position.y);
        }
    }

    private Vector3 GetCurrentAnchorPosition()
    {
        Transform currentParking = FindParkingPoint(currentLocationObj);
        if (currentParking != null)
        {
            return currentParking.position;
        }

        if (playerMovement != null)
        {
            return playerMovement.transform.position;
        }

        if (currentLocationObj != null)
        {
            return currentLocationObj.transform.position;
        }

        return transform.position;
    }

    // Prioritas utama: pakai objek SignInteractable (Parkiran) di dalam prefab lokasi sebagai patokan
    private Transform FindParkingPoint(GameObject locationObj)
    {
        if (locationObj == null) return null;

        SignInteractable sign = locationObj.GetComponentInChildren<SignInteractable>(true);
        if (sign != null)
        {
            return sign.transform;
        }

        Transform parking = locationObj.transform.Find("TitikParkir");
        if (parking == null)
        {
            parking = locationObj.transform.Find("TitikParkiran");
        }
        return parking;
    }

    private void SetPassThroughColliders(bool enabledState)
    {
        if (travelPassThroughColliders == null) return;

        foreach (Collider2D col in travelPassThroughColliders)
        {
            if (col != null)
            {
                col.enabled = enabledState;
            }
        }
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    // Visualisasi posisi Parkiran (Sign) sekarang (Hijau) -> Parkiran (Sign) tujuan (Kuning) di Scene View
    void OnDrawGizmosSelected()
    {
        Vector3 startPoint = GetCurrentAnchorPosition();
        Vector3 endPoint = startPoint + new Vector3(travelDistance, 0f, 0f);

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(startPoint, endPoint);

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(startPoint, 0.8f);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(endPoint, 0.8f);
        Gizmos.DrawLine(endPoint + Vector3.down * 3f, endPoint + Vector3.up * 3f);
    }
}
