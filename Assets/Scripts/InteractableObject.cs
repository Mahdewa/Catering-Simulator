using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Collider2D))]
public class InteractableObject : MonoBehaviour
{
    [Header("Info Objek")]
    public string objectName = "Objek";

    [Header("Pengaturan Interaksi")]
    [Tooltip("Titik tujuan berdiri player saat berinteraksi. Jika kosong, memakai posisi objek ini.")]
    public Transform interactPoint;

    [Tooltip("Jarak maksimal player dari titik interaksi agar aksi langsung dijalankan.")]
    public float interactDistance = 0.8f;

    [Header("Highlight Saat Hover (Opsional)")]
    public bool highlightOnHover = true;
    public Color hoverColor = new Color(1f, 0.95f, 0.75f, 1f);

    [Header("Aksi Saat Berinteraksi")]
    public UnityEvent onInteract;

    private SpriteRenderer spriteRenderer;
    private Color originalColor;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
        }
    }

    public Vector2 GetInteractPosition()
    {
        return interactPoint != null ? (Vector2)interactPoint.position : (Vector2)transform.position;
    }

    public virtual void Interact()
    {
        Debug.Log($"Berinteraksi dengan: {objectName}");
        onInteract?.Invoke();
    }

    void OnMouseEnter()
    {
        if (!highlightOnHover || spriteRenderer == null) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        spriteRenderer.color = hoverColor;
    }

    void OnMouseExit()
    {
        ResetHighlight();
    }

    void OnDisable()
    {
        ResetHighlight();
    }

    private void ResetHighlight()
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.color = originalColor;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 pos = interactPoint != null ? interactPoint.position : transform.position;
        Gizmos.DrawWireSphere(pos, interactDistance);
    }
}
