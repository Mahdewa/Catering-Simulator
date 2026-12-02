using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class MapLocationPin : MonoBehaviour
{
    [Header("Lokasi Pin Ini")]
    public LocationId locationId;

    [Header("Indikator Visual (Opsional)")]
    [Tooltip("Objek penanda bahwa player sedang berada di lokasi ini (misal pin ikon wajah player).")]
    public GameObject currentLocationMarker;

    [Tooltip("Objek penanda highlight saat pin ini sedang dipilih sebagai tujuan.")]
    public GameObject selectedHighlight;

    [Tooltip("Objek penanda jika lokasi masih terkunci (misal ikon tanda tanya / gembok).")]
    public GameObject lockedMarker;

    [Tooltip("Teks nama lokasi pada pin (opsional, otomatis diisi dari TravelData).")]
    public TMP_Text labelText;

    private Button button;

    void Awake()
    {
        button = GetComponent<Button>();
        if (button != null)
        {
            button.onClick.AddListener(OnPinClicked);
        }
    }

    private void OnPinClicked()
    {
        if (MapPanelUI.Instance != null)
        {
            MapPanelUI.Instance.SelectLocation(locationId);
        }
    }

    public void RefreshState(LocationEntry data, bool isCurrentLocation, bool isSelected)
    {
        if (button == null)
        {
            button = GetComponent<Button>();
        }

        bool isUnlocked = data == null || data.isUnlocked;

        if (labelText != null && data != null)
        {
            labelText.text = isUnlocked ? data.displayName : "???";
        }

        if (currentLocationMarker != null)
        {
            currentLocationMarker.SetActive(isCurrentLocation);
        }

        if (selectedHighlight != null)
        {
            selectedHighlight.SetActive(isSelected && !isCurrentLocation && isUnlocked);
        }

        if (lockedMarker != null)
        {
            lockedMarker.SetActive(!isUnlocked);
        }

        if (button != null)
        {
            // Tidak bisa memilih lokasi yang sedang ditempati atau masih terkunci
            button.interactable = isUnlocked && !isCurrentLocation;
        }
    }
}
