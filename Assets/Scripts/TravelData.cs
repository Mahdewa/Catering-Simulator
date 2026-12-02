using System.Collections.Generic;
using UnityEngine;

public enum LocationId
{
    RumahMC,
    TokoSayur,
    Sawah,
    Bengkel,
    BalaiDesa,
    KebunJati
}

[System.Serializable]
public class LocationEntry
{
    public LocationId id;
    public string displayName;

    [TextArea(2, 4)]
    public string description;

    public Sprite icon;

    [Tooltip("Prefab lokasi (berisi bangunan + TravelSign/SignInteractable). Jika kosong, sementara akan memakai Default Destination Prefab di TravelManager.")]
    public GameObject locationPrefab;

    public bool isUnlocked = true;

    [Tooltip("Jarak tempuh khusus ke lokasi ini (0 = pakai Travel Distance default di TravelManager).")]
    public float customTravelDistance = 0f;
}

[CreateAssetMenu(fileName = "TravelData", menuName = "Catering Simulator/Travel Data")]
public class TravelData : ScriptableObject
{
    [Header("Daftar Semua Lokasi")]
    public List<LocationEntry> locations = new List<LocationEntry>();

    void Reset()
    {
        PopulateDefaultLocations();
    }

    [ContextMenu("Isi 6 Lokasi Default")]
    public void PopulateDefaultLocations()
    {
        locations = new List<LocationEntry>
        {
            new LocationEntry
            {
                id = LocationId.RumahMC,
                displayName = "Rumah MC",
                description = "Rumah dan dapur utama untuk menyiapkan pesanan katering.",
                isUnlocked = true
            },
            new LocationEntry
            {
                id = LocationId.TokoSayur,
                displayName = "Toko Sayur",
                description = "Tempat membeli bahan masakan dan sayuran segar.",
                isUnlocked = true
            },
            new LocationEntry
            {
                id = LocationId.Sawah,
                displayName = "Sawah",
                description = "Area persawahan di pinggir desa.",
                isUnlocked = true
            },
            new LocationEntry
            {
                id = LocationId.Bengkel,
                displayName = "Bengkel",
                description = "Bengkel untuk merawat dan meng-upgrade kendaraan.",
                isUnlocked = true
            },
            new LocationEntry
            {
                id = LocationId.BalaiDesa,
                displayName = "Balai Desa",
                description = "Pusat kegiatan dan acara warga desa.",
                isUnlocked = true
            },
            new LocationEntry
            {
                id = LocationId.KebunJati,
                displayName = "Kebun Jati",
                description = "Kawasan perkebunan jati di ujung desa.",
                isUnlocked = true
            }
        };
    }

    public LocationEntry GetLocation(LocationId id)
    {
        if (locations == null) return null;

        for (int i = 0; i < locations.Count; i++)
        {
            if (locations[i] != null && locations[i].id == id)
            {
                return locations[i];
            }
        }
        return null;
    }
}
