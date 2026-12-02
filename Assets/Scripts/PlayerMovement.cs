using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class PlayerMovement : MonoBehaviour
{
    [Header("Pengaturan Pergerakan")]
    public float speed = 5f; // Kecepatan jalan karakter
    public float stoppingDistance = 0.1f; // Jarak toleransi berhenti di titik tujuan
    public bool horizontalOnly = true; // Centang untuk game 2D side-view (hanya sumbu X), matikan untuk gerak bebas X & Y

    [Header("Pengaturan Interaksi")]
    [Tooltip("Layer objek yang bisa diklik untuk interaksi (default: Everything).")]
    public LayerMask interactableLayer = ~0;

    [HideInInspector] public bool isInputLocked = false;
    [HideInInspector] public float overrideMoveInput = 0f;

    public bool IsTraveling { get; private set; }

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Camera mainCamera;

    private Vector2 targetPosition;
    private bool hasTarget = false;
    private InteractableObject pendingInteractable;

    private float travelTargetX;
    private float travelSpeed;
    private Action onTravelArrived;

    void Start()
    {
        // Mengambil referensi komponen saat game dimulai
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        mainCamera = Camera.main;
    }

    void Update()
    {
        // Abaikan input manual saat sedang dalam mode travel otomatis
        if (IsTraveling)
        {
            return;
        }

        // Jika input dikunci secara programatis (misal: saat auto-walk pulang)
        if (isInputLocked)
        {
            hasTarget = false;
            pendingInteractable = null;
            UpdateFacing(overrideMoveInput);
            return;
        }

        // Cegah pergerakan jika panel map sedang terbuka
        if (MapPanelUI.IsOpen)
        {
            if (hasTarget || pendingInteractable != null)
            {
                StopMovement();
            }
            return;
        }

        // 1. MENDETEKSI KLIK KIRI MOUSE (Point and Click + Interaksi)
        if (Input.GetMouseButtonDown(0))
        {
            // Abaikan klik jika kursor sedang berada di atas elemen UI
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            if (mainCamera != null)
            {
                Vector3 mouseScreenPos = Input.mousePosition;
                mouseScreenPos.z = Mathf.Abs(mainCamera.transform.position.z - transform.position.z);
                Vector3 worldPos = mainCamera.ScreenToWorldPoint(mouseScreenPos);

                InteractableObject clickedInteractable = FindInteractableAtPoint(worldPos);

                if (clickedInteractable != null)
                {
                    pendingInteractable = clickedInteractable;
                    Vector2 interactPos = clickedInteractable.GetInteractPosition();
                    float stopDist = Mathf.Max(stoppingDistance, clickedInteractable.interactDistance);
                    float currentDist = horizontalOnly
                        ? Mathf.Abs(interactPos.x - rb.position.x)
                        : Vector2.Distance(interactPos, rb.position);

                    if (currentDist <= stopDist)
                    {
                        hasTarget = false;
                        UpdateFacing(clickedInteractable.transform.position.x - rb.position.x);
                        TriggerPendingInteraction();
                    }
                    else
                    {
                        targetPosition = new Vector2(interactPos.x, horizontalOnly ? rb.position.y : interactPos.y);
                        hasTarget = true;
                    }
                }
                else
                {
                    pendingInteractable = null;
                    targetPosition = new Vector2(worldPos.x, horizontalOnly ? rb.position.y : worldPos.y);
                    hasTarget = true;
                }
            }
        }
    }

    void FixedUpdate()
    {
        if (IsTraveling)
        {
            float diffX = travelTargetX - rb.position.x;

            if (Mathf.Abs(diffX) <= stoppingDistance)
            {
                IsTraveling = false;
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

                Action callback = onTravelArrived;
                onTravelArrived = null;
                callback?.Invoke();
                return;
            }

            float dirX = Mathf.Sign(diffX);
            float moveSpeed = Mathf.Min(travelSpeed, Mathf.Abs(diffX) / Time.fixedDeltaTime);
            rb.linearVelocity = new Vector2(dirX * moveSpeed, rb.linearVelocity.y);
            UpdateFacing(dirX);
            return;
        }

        if (isInputLocked)
        {
            rb.linearVelocity = new Vector2(overrideMoveInput * speed, rb.linearVelocity.y);
            return;
        }

        // 2. MENGGERAKKAN KARAKTER MENUJU TITIK TARGET
        if (!hasTarget)
        {
            rb.linearVelocity = horizontalOnly ? new Vector2(0f, rb.linearVelocity.y) : Vector2.zero;
            return;
        }

        float stopDist = pendingInteractable != null
            ? Mathf.Max(stoppingDistance, pendingInteractable.interactDistance)
            : stoppingDistance;

        if (horizontalOnly)
        {
            float diffX = targetPosition.x - rb.position.x;

            if (Mathf.Abs(diffX) <= stopDist)
            {
                hasTarget = false;
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

                if (pendingInteractable != null)
                {
                    UpdateFacing(pendingInteractable.transform.position.x - rb.position.x);
                    TriggerPendingInteraction();
                }
                return;
            }

            float dirX = Mathf.Sign(diffX);
            float moveSpeed = Mathf.Min(speed, Mathf.Abs(diffX) / Time.fixedDeltaTime);
            rb.linearVelocity = new Vector2(dirX * moveSpeed, rb.linearVelocity.y);
            UpdateFacing(dirX);
        }
        else
        {
            Vector2 diff = targetPosition - rb.position;
            float distance = diff.magnitude;

            if (distance <= stopDist)
            {
                hasTarget = false;
                rb.linearVelocity = Vector2.zero;

                if (pendingInteractable != null)
                {
                    UpdateFacing(pendingInteractable.transform.position.x - rb.position.x);
                    TriggerPendingInteraction();
                }
                return;
            }

            Vector2 dir = diff / distance;
            float moveSpeed = Mathf.Min(speed, distance / Time.fixedDeltaTime);
            rb.linearVelocity = dir * moveSpeed;

            if (Mathf.Abs(dir.x) > 0.01f)
            {
                UpdateFacing(dir.x);
            }
        }
    }

    private InteractableObject FindInteractableAtPoint(Vector2 worldPoint)
    {
        Collider2D[] hits = Physics2D.OverlapPointAll(worldPoint, interactableLayer);
        foreach (Collider2D hit in hits)
        {
            InteractableObject interactable = hit.GetComponent<InteractableObject>();
            if (interactable != null && interactable.isActiveAndEnabled)
            {
                return interactable;
            }
        }
        return null;
    }

    private void TriggerPendingInteraction()
    {
        InteractableObject targetInteractable = pendingInteractable;
        pendingInteractable = null;

        if (targetInteractable != null)
        {
            targetInteractable.Interact();
        }
    }

    // 3. MEMBALIKKAN ARAH WAJAH KARAKTER (Flipping)
    private void UpdateFacing(float directionX)
    {
        if (spriteRenderer == null) return;

        if (directionX > 0f)
        {
            spriteRenderer.flipX = false; // Menghadap kanan
        }
        else if (directionX < 0f)
        {
            spriteRenderer.flipX = true; // Menghadap kiri
        }
    }

    // Memulai perjalanan otomatis ke titik X tertentu (input manual dikunci sampai tujuan tercapai)
    public void StartTravelTo(float destinationX, float customSpeed = -1f, Action onArrived = null)
    {
        hasTarget = false;
        pendingInteractable = null;

        travelTargetX = destinationX;
        travelSpeed = customSpeed > 0f ? customSpeed : speed;
        onTravelArrived = onArrived;
        IsTraveling = true;
    }

    // Menggeser posisi player secara instan (termasuk Rigidbody2D) saat Origin Shift
    public void ShiftPosition(float offsetX)
    {
        SetPositionX(transform.position.x + offsetX);
        targetPosition.x += offsetX;
    }

    // Menetapkan posisi X player secara langsung (termasuk Rigidbody2D)
    public void SetPositionX(float newX)
    {
        Vector3 pos = transform.position;
        pos.x = newX;
        transform.position = pos;

        if (rb != null)
        {
            rb.position = new Vector2(newX, rb.position.y);
        }
    }

    // Mengatur tampilan visual player (misal disembunyikan sementara saat naik motor)
    public void SetVisualVisible(bool visible)
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = visible;
        }
    }

    // Menghentikan pergerakan karakter secara langsung (berguna saat dialog/interaksi)
    public void StopMovement()
    {
        hasTarget = false;
        pendingInteractable = null;
        IsTraveling = false;
        onTravelArrived = null;

        if (rb != null)
        {
            rb.linearVelocity = horizontalOnly ? new Vector2(0f, rb.linearVelocity.y) : Vector2.zero;
        }
    }
}