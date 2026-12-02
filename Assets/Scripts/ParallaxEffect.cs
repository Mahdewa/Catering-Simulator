using System.Collections.Generic;
using UnityEngine;

// Dijalankan setelah CameraFollow (default order 0) agar tidak terjadi jitter
[DefaultExecutionOrder(100)]
public class ParallaxEffect : MonoBehaviour
{
    [System.Serializable]
    public class ParallaxLayer
    {
        public Transform layerTransform;

        [Tooltip("0 = diam di dunia (ground), 0.1 - 0.9 = background jauh, 1 = ikut kamera penuh (langit/sky), negatif = foreground lebih cepat.")]
        public Vector2 parallaxMultiplier = new Vector2(0.5f, 0f);

        [Tooltip("Matikan jika ingin world tetap sepanjang ukuran asli di Scene (tidak melooping/memanjang).")]
        public bool infiniteHorizontal = false;

        [Tooltip("Hanya dipakai jika Infinite Horizontal aktif: otomatis membuat kloning tile kiri & kanan.")]
        public bool autoSeamlessTiles = false;

        [Tooltip("Jarak tambahan antar tile saat Infinite Horizontal aktif.")]
        public float extraTileSpacing = 0f;

        [Tooltip("Kecepatan gerak otomatis horizontal (cocok untuk awan/cloud). 0 = mati.")]
        public float autoScrollSpeedX = 0f;

        [HideInInspector] public Vector3 startPos;
        [HideInInspector] public Vector3 layerCamStartPos;
        [HideInInspector] public float tileStepWidth;
        [HideInInspector] public float autoScrollOffset;
    }

    [Header("Referensi Kamera")]
    [Tooltip("Biarkan kosong untuk otomatis menggunakan Main Camera.")]
    public Transform cameraTransform;

    [Header("Daftar Layer Parallax")]
    public List<ParallaxLayer> layers = new List<ParallaxLayer>();

    // Otomatis mengisi daftar layer saat script pertama kali ditempel ke parent Map di Inspector
    void Reset()
    {
        AutoFillChildLayers();
    }

    [ContextMenu("Auto-Fill Child Layers")]
    public void AutoFillChildLayers()
    {
        layers.Clear();

        foreach (Transform child in transform)
        {
            string lowerName = child.name.ToLower();

            // Lewati objek non-background/non-parallax
            if (lowerName.Contains("house") || lowerName.Contains("rumah") ||
                lowerName.Contains("sekat") || lowerName.Contains("sign") ||
                lowerName.Contains("parkir") || lowerName.Contains("point"))
            {
                continue;
            }

            Vector2 multiplier = new Vector2(0.5f, 0f);
            float scrollSpeed = 0f;

            if (lowerName.Contains("sky") || lowerName.Contains("langit"))
            {
                multiplier = new Vector2(1f, 0f);
            }
            else if (lowerName.Contains("cloud") || lowerName.Contains("awan"))
            {
                multiplier = new Vector2(0.85f, 0f);
                scrollSpeed = 0.5f;
            }
            else if (lowerName.Contains("bg 3") || lowerName.Contains("bg3") || lowerName.Contains("gunung"))
            {
                multiplier = new Vector2(0.75f, 0f);
            }
            else if (lowerName.Contains("bg 2") || lowerName.Contains("bg2") || lowerName.Contains("bukit"))
            {
                multiplier = new Vector2(0.6f, 0f);
            }
            else if (lowerName.Contains("bg 1") || lowerName.Contains("bg1") || lowerName.Contains("bangunan"))
            {
                multiplier = new Vector2(0.45f, 0f);
            }
            else if (lowerName.Contains("foreground"))
            {
                multiplier = new Vector2(-0.1f, 0f);
            }
            else if (lowerName.Contains("ground") || lowerName.Contains("lantai") || lowerName.Contains("jalan"))
            {
                multiplier = new Vector2(0f, 0f);
            }

            layers.Add(new ParallaxLayer
            {
                layerTransform = child,
                parallaxMultiplier = multiplier,
                infiniteHorizontal = false,
                autoSeamlessTiles = false,
                autoScrollSpeedX = scrollSpeed
            });
        }
    }

    void Start()
    {
        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        float camWorldWidth = 24f;
        Vector3 initialCamPos = Vector3.zero;

        if (cameraTransform != null)
        {
            initialCamPos = cameraTransform.position;

            Camera cam = cameraTransform.GetComponent<Camera>();
            if (cam != null && cam.orthographic)
            {
                camWorldWidth = cam.orthographicSize * 2f * cam.aspect;
            }
        }

        foreach (ParallaxLayer layer in layers)
        {
            if (layer.layerTransform == null) continue;

            layer.startPos = layer.layerTransform.position;
            layer.layerCamStartPos = initialCamPos;

            if (layer.layerTransform.TryGetComponent(out SpriteRenderer sr) && sr.sprite != null)
            {
                float spriteWorldWidth = sr.bounds.size.x;
                layer.tileStepWidth = spriteWorldWidth + Mathf.Max(0f, layer.extraTileSpacing);

                if (layer.infiniteHorizontal && layer.autoSeamlessTiles && layer.tileStepWidth > 0.01f)
                {
                    CreateSeamlessTiles(layer, sr, camWorldWidth);
                }
            }
        }
    }

    private void CreateSeamlessTiles(ParallaxLayer layer, SpriteRenderer sourceSr, float camWorldWidth)
    {
        float absScaleX = Mathf.Abs(layer.layerTransform.lossyScale.x);
        float localStepX = absScaleX > 0.0001f ? (layer.tileStepWidth / absScaleX) : layer.tileStepWidth;

        float halfMaxCamWidth = camWorldWidth * 0.75f;
        int tilesPerSide = Mathf.Clamp(Mathf.CeilToInt(halfMaxCamWidth / layer.tileStepWidth), 1, 3);

        for (int i = 1; i <= tilesPerSide; i++)
        {
            SpawnTileClone(layer.layerTransform, sourceSr, $"_TileLeft_{i}", -localStepX * i);
            SpawnTileClone(layer.layerTransform, sourceSr, $"_TileRight_{i}", localStepX * i);
        }
    }

    private void SpawnTileClone(Transform parent, SpriteRenderer sourceSr, string cloneName, float localX)
    {
        GameObject cloneObj = new GameObject(cloneName);
        cloneObj.transform.SetParent(parent, false);
        cloneObj.transform.localPosition = new Vector3(localX, 0f, 0f);
        cloneObj.transform.localRotation = Quaternion.identity;
        cloneObj.transform.localScale = Vector3.one;

        SpriteRenderer cloneSr = cloneObj.AddComponent<SpriteRenderer>();
        cloneSr.sprite = sourceSr.sprite;
        cloneSr.color = sourceSr.color;
        cloneSr.flipX = sourceSr.flipX;
        cloneSr.flipY = sourceSr.flipY;
        cloneSr.sharedMaterial = sourceSr.sharedMaterial;
        cloneSr.sortingLayerID = sourceSr.sortingLayerID;
        cloneSr.sortingOrder = sourceSr.sortingOrder;
        cloneSr.maskInteraction = sourceSr.maskInteraction;
        cloneSr.drawMode = sourceSr.drawMode;
        cloneSr.size = sourceSr.size;
        cloneSr.tileMode = sourceSr.tileMode;
    }

    void LateUpdate()
    {
        if (cameraTransform == null)
        {
            if (Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
                foreach (ParallaxLayer layer in layers)
                {
                    layer.layerCamStartPos = cameraTransform.position;
                }
            }
            else
            {
                return;
            }
        }

        foreach (ParallaxLayer layer in layers)
        {
            if (layer.layerTransform == null) continue;

            float camDeltaX = cameraTransform.position.x - layer.layerCamStartPos.x;
            float camDeltaY = cameraTransform.position.y - layer.layerCamStartPos.y;

            layer.autoScrollOffset += layer.autoScrollSpeedX * Time.deltaTime;

            float targetX = layer.startPos.x + (camDeltaX * layer.parallaxMultiplier.x) + layer.autoScrollOffset;
            float targetY = layer.startPos.y + (camDeltaY * layer.parallaxMultiplier.y);

            if (layer.infiniteHorizontal && layer.tileStepWidth > 0.01f)
            {
                float relativeX = cameraTransform.position.x - targetX;
                if (Mathf.Abs(relativeX) >= layer.tileStepWidth * 0.5f)
                {
                    float shift = Mathf.Round(relativeX / layer.tileStepWidth) * layer.tileStepWidth;
                    layer.startPos.x += shift;
                    targetX += shift;
                }
            }

            layer.layerTransform.position = new Vector3(targetX, targetY, layer.startPos.z);
        }
    }

    // Menyesuaikan posisi parallax saat Origin Shift:
    // - Layer infinite: digeser -offsetX agar tetap seamless
    // - Layer fixed-length (tidak dipanjangin): tetap pada jangkar scene aslinya agar tidak hanyut keluar map
    public void ShiftOrigin(float offsetX)
    {
        foreach (ParallaxLayer layer in layers)
        {
            if (layer.layerTransform == null) continue;

            if (layer.infiniteHorizontal)
            {
                layer.layerCamStartPos.x += offsetX;
                layer.startPos.x += offsetX;

                Vector3 pos = layer.layerTransform.position;
                pos.x += offsetX;
                layer.layerTransform.position = pos;
            }
            else
            {
                // Reset auto-scroll agar awan/objek non-infinite tidak melenceng jauh setelah beberapa kali travel
                layer.autoScrollOffset = 0f;
            }
        }
    }
}
