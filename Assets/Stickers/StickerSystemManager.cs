using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Centralized Sticker System Manager - Singleton
/// Manages all sticker prefabs and instantiates stickers for Beys on demand
/// </summary>
public class StickerSystemManager : MonoBehaviour
{
    public static StickerSystemManager Instance { get; private set; }

    [System.Serializable]
    public struct StickerPrefabEntry
    {
        public StickerType stickerType;
        public GameObject prefab;
    }

    [SerializeField] private List<StickerPrefabEntry> stickerPrefabs = new List<StickerPrefabEntry>();
    [SerializeField] private bool debugMode = false;

    private Dictionary<StickerType, GameObject> stickerPrefabCache = new Dictionary<StickerType, GameObject>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Cache all prefabs
        foreach (var entry in stickerPrefabs)
        {
            if (entry.prefab != null)
            {
                stickerPrefabCache[entry.stickerType] = entry.prefab;
                Log($"Cached sticker prefab: {entry.stickerType}");
            }
            else
            {
                LogWarning($"Missing prefab for sticker: {entry.stickerType}");
            }
        }
    }

    /// <summary>
    /// Instantiates and applies a sticker to a Bey by sticker type
    /// </summary>
    public Sticker ApplyStickerByType(StickerType stickerType, BeyMovement targetBey)
    {
        if (targetBey == null)
        {
            LogWarning($"Cannot apply sticker {stickerType} - Bey is null");
            return null;
        }

        if (!stickerPrefabCache.TryGetValue(stickerType, out GameObject prefab))
        {
            LogWarning($"Sticker prefab not found: {stickerType}");
            return null;
        }

        // Instantiate the sticker component on the Bey
        GameObject stickerInstance = Instantiate(prefab, targetBey.transform);
        Sticker sticker = stickerInstance.GetComponent<Sticker>();

        if (sticker == null)
        {
            LogWarning($"Sticker prefab for {stickerType} does not have a Sticker component");
            Destroy(stickerInstance);
            return null;
        }

        // Get or create BeyLocalStickerManager to handle sticker lifecycle
        BeyLocalStickerManager localManager = targetBey.GetComponent<BeyLocalStickerManager>();
        if (localManager == null)
        {
            localManager = targetBey.gameObject.AddComponent<BeyLocalStickerManager>();
        }

        // Register with local manager
        localManager.RegisterSticker(sticker);

        Log($"Applied sticker '{stickerType}' to {targetBey.getBeyName}");
        return sticker;
    }

    /// <summary>
    /// Applies multiple stickers by their types
    /// </summary>
    public List<Sticker> ApplyStickersByTypes(List<StickerType> stickerTypes, BeyMovement targetBey)
    {
        List<Sticker> appliedStickers = new List<Sticker>();

        foreach (StickerType type in stickerTypes)
        {
            Sticker sticker = ApplyStickerByType(type, targetBey);
            if (sticker != null)
                appliedStickers.Add(sticker);
        }

        return appliedStickers;
    }

    /// <summary>
    /// Applies all stickers from a preset (e.g., Part configuration)
    /// </summary>
    public List<Sticker> ApplyStickersFromPart(Part part, BeyMovement targetBey)
    {
        List<Sticker> appliedStickers = new List<Sticker>();

        if (part == null || targetBey == null)
            return appliedStickers;

        var partStickers = part.GetStickers();
        foreach (var stickerComponent in partStickers)
        {
            // If part already has sticker components, use them
            Sticker sticker = stickerComponent as Sticker;
            if (sticker != null)
            {
                BeyLocalStickerManager localManager = targetBey.GetComponent<BeyLocalStickerManager>();
                if (localManager == null)
                    localManager = targetBey.gameObject.AddComponent<BeyLocalStickerManager>();

                localManager.RegisterSticker(sticker);
                appliedStickers.Add(sticker);
            }
        }

        return appliedStickers;
    }

    /// <summary>
    /// Gets a sticker prefab by type (for manual instantiation if needed)
    /// </summary>
    public GameObject GetStickerPrefab(StickerType stickerType)
    {
        stickerPrefabCache.TryGetValue(stickerType, out GameObject prefab);
        return prefab;
    }

    /// <summary>
    /// Registers a new sticker prefab at runtime
    /// </summary>
    public void RegisterStickerPrefab(StickerType stickerType, GameObject prefab)
    {
        if (prefab == null)
        {
            LogWarning($"Cannot register null prefab for {stickerType}");
            return;
        }

        stickerPrefabCache[stickerType] = prefab;
        Log($"Registered sticker prefab: {stickerType}");
    }

    /// <summary>
    /// Gets all registered sticker types
    /// </summary>
    public IReadOnlyList<StickerType> GetAllRegisteredStickerTypes()
    {
        return new List<StickerType>(stickerPrefabCache.Keys);
    }

    private void Log(string message)
    {
        if (debugMode)
            Debug.Log($"[StickerSystemManager] {message}");
    }

    private void LogWarning(string message)
    {
        if (debugMode)
            Debug.LogWarning($"[StickerSystemManager] {message}");
    }
}
