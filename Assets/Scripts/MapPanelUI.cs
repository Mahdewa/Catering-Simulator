using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MapPanelUI : MonoBehaviour
{
    public static MapPanelUI Instance { get; private set; }
    public static bool IsOpen { get; private set; }

    [Header("Referensi UI Utama")]
    [Tooltip("Panel UI Map yang akan ditampilkan/disembunyikan.")]
    public GameObject panelMap;

    [Tooltip("Tombol Go / Let's go! untuk berangkat ke lokasi yang dipilih.")]
    public Button goButton;

    [Tooltip("Tombol tutup/kembali (opsional, Esc juga bisa menutup panel).")]
    public Button closeButton;

    [Header("Panel Info Lokasi Kanan (Opsional)")]
    [Tooltip("Teks nama lokasi yang sedang diklik/dipilih di peta.")]
    public TMP_Text selectedNameText;

    [Tooltip("Teks deskripsi singkat lokasi yang dipilih.")]
    public TMP_Text selectedDescriptionText;

    [Tooltip("Gambar ikon lokasi yang dipilih.")]
    public Image selectedIconImage;

    [Header("Pengaturan Panel")]
    public bool hideOnStart = true;
    public bool closeWithEscape = true;

    [Header("Fallback (Jika Belum Menggunakan TravelManager)")]
    public PlayerMovement playerMovement;
    public Transform parkingPoint;
    public float travelSpeed = 8f;

    private MapLocationPin[] locationPins;
    private LocationId selectedLocationId;
    private bool hasSelectedLocation;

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
    }

    void Start()
    {
        if (goButton != null)
        {
            goButton.onClick.AddListener(OnClickGo);
        }

        if (closeButton != null)
        {
            closeButton.onClick.AddListener(ClosePanel);
        }

        if (playerMovement == null)
        {
            playerMovement = FindFirstObjectByType<PlayerMovement>();
        }

        if (panelMap != null)
        {
            locationPins = panelMap.GetComponentsInChildren<MapLocationPin>(true);
        }

        if (hideOnStart && panelMap != null)
        {
            panelMap.SetActive(false);
            IsOpen = false;
        }
        else if (panelMap != null)
        {
            IsOpen = panelMap.activeSelf;
            if (IsOpen) RefreshUI();
        }
    }

    void Update()
    {
        if (closeWithEscape && IsOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            ClosePanel();
        }
    }

    // Dipanggil oleh MapLocationPin saat salah satu pin lokasi di peta diklik
    public void SelectLocation(LocationId locationId)
    {
        if (TravelManager.Instance != null && !TravelManager.Instance.CanTravelTo(locationId))
        {
            return;
        }

        selectedLocationId = locationId;
        hasSelectedLocation = true;
        RefreshUI();
    }

    public void OnClickGo()
    {
        if (TravelManager.Instance != null)
        {
            bool usingPins = locationPins != null && locationPins.Length > 0;

            if (usingPins)
            {
                if (!hasSelectedLocation) return;

                LocationId destination = selectedLocationId;
                ClosePanel();
                TravelManager.Instance.TravelTo(destination);
                return;
            }

            // Fallback jika belum ada pin di PanelMap (langsung berangkat pakai Default Destination Prefab)
            ClosePanel();
            TravelManager.Instance.TravelTo();
            return;
        }

        ClosePanel();

        if (playerMovement == null)
        {
            playerMovement = FindFirstObjectByType<PlayerMovement>();
        }

        if (playerMovement == null || parkingPoint == null)
        {
            Debug.LogWarning("TravelManager / PlayerMovement / ParkingPoint belum diatur!");
            return;
        }

        playerMovement.StartTravelTo(parkingPoint.position.x, travelSpeed, () =>
        {
            Debug.Log("Sampai di titik parkiran!");
        });
    }

    public void OpenPanel()
    {
        if (panelMap == null) return;

        hasSelectedLocation = false;
        panelMap.SetActive(true);
        IsOpen = true;

        // Refresh daftar pin (jaga-jaga jika ada perubahan di Hierarchy)
        locationPins = panelMap.GetComponentsInChildren<MapLocationPin>(true);
        RefreshUI();
    }

    public void ClosePanel()
    {
        if (panelMap == null) return;

        panelMap.SetActive(false);
        IsOpen = false;
    }

    public void TogglePanel()
    {
        if (IsOpen) ClosePanel();
        else OpenPanel();
    }

    private void RefreshUI()
    {
        TravelManager tm = TravelManager.Instance;
        LocationId currentId = tm != null ? tm.CurrentLocationId : LocationId.RumahMC;

        // 1. Update status visual semua pin lokasi
        if (locationPins != null)
        {
            for (int i = 0; i < locationPins.Length; i++)
            {
                MapLocationPin pin = locationPins[i];
                if (pin == null) continue;

                LocationEntry data = tm != null ? tm.GetLocationData(pin.locationId) : null;
                bool isCurrent = pin.locationId == currentId;
                bool isSelected = hasSelectedLocation && pin.locationId == selectedLocationId;

                pin.RefreshState(data, isCurrent, isSelected);
            }
        }

        // 2. Update panel info kanan (jika sudah dihubungkan di Inspector)
        LocationEntry selectedData = (hasSelectedLocation && tm != null)
            ? tm.GetLocationData(selectedLocationId)
            : null;

        if (selectedNameText != null)
        {
            if (selectedData != null)
            {
                selectedNameText.text = selectedData.displayName;
            }
            else if (hasSelectedLocation)
            {
                selectedNameText.text = selectedLocationId.ToString();
            }
            else
            {
                selectedNameText.text = "Pilih Lokasi";
            }
        }

        if (selectedDescriptionText != null)
        {
            selectedDescriptionText.text = selectedData != null ? selectedData.description : "";
        }

        if (selectedIconImage != null)
        {
            if (selectedData != null && selectedData.icon != null)
            {
                selectedIconImage.sprite = selectedData.icon;
                selectedIconImage.enabled = true;
            }
            else
            {
                selectedIconImage.enabled = false;
            }
        }

        // 3. Aktifkan tombol Go hanya jika tujuan valid sudah dipilih (kecuali belum ada pin sama sekali)
        if (goButton != null)
        {
            bool usingPins = locationPins != null && locationPins.Length > 0;
            goButton.interactable = !usingPins || hasSelectedLocation;
        }
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
            IsOpen = false;
        }
    }
}
