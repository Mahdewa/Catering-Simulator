using UnityEngine;

public class SignInteractable : InteractableObject
{
    [Header("Pengaturan Sign")]
    [Tooltip("Biarkan kosong untuk otomatis menggunakan MapPanelUI.Instance.")]
    public MapPanelUI mapPanelUI;

    void Reset()
    {
        objectName = "Sign Peta";
    }

    public override void Interact()
    {
        base.Interact();

        MapPanelUI targetUI = mapPanelUI != null ? mapPanelUI : MapPanelUI.Instance;
        if (targetUI != null)
        {
            targetUI.OpenPanel();
        }
        else
        {
            Debug.LogWarning("MapPanelUI tidak ditemukan di scene!");
        }
    }
}
