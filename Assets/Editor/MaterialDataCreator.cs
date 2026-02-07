using UnityEngine;
using UnityEditor;

/// <summary>
/// Editor utility to create preset MaterialData ScriptableObjects.
/// </summary>
public class MaterialDataCreator : Editor
{
    [MenuItem("Assets/Create/Bey/Create All Preset Materials", false, 100)]
    public static void CreateAllPresetMaterials()
    {
        string path = "Assets/Materials/Presets";
        
        // Ensure directory exists
        if (!AssetDatabase.IsValidFolder(path))
        {
            AssetDatabase.CreateFolder("Assets/Materials", "Presets");
        }

        CreatePlasticMaterial(path);
        CreateSteelMaterial(path);
        CreateGoldMaterial(path);
        CreateHoloMaterial(path);
        CreateGlassMaterial(path);
        CreateNoneMaterial(path);
        
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        
        Debug.Log("Created all preset materials in " + path);
    }

    private static void CreatePlasticMaterial(string path)
    {
        var material = ScriptableObject.CreateInstance<MaterialData>();
        
        // Use SerializedObject to set private fields
        var so = new SerializedObject(material);
        so.FindProperty("materialId").stringValue = "plastic";
        so.FindProperty("displayName").stringValue = "Plastic";
        so.FindProperty("primaryColor").colorValue = new Color(0.2f, 0.8f, 1f);
        so.FindProperty("baseWeight").floatValue = 5f;
        so.FindProperty("resistanceMultiplier").floatValue = 0.6f;
        so.FindProperty("spinMultiplier").floatValue = 1.2f;
        so.FindProperty("resistanceTier").enumValueIndex = (int)StatTier.Low;
        so.FindProperty("spinTier").enumValueIndex = (int)StatTier.High;
        so.FindProperty("weightTier").enumValueIndex = (int)WeightTier.Light;
        so.FindProperty("additionalCost").intValue = 0;
        so.FindProperty("dropChance").floatValue = 40f;
        so.FindProperty("specialEffect").enumValueIndex = (int)SpecialEffect.SpeedBoost;
        so.FindProperty("shortDescription").stringValue = "Lightweight bouncy material";
        so.FindProperty("detailedDescription").stringValue = "Lightweight bouncy budget option. Great for Speed builds.";
        so.ApplyModifiedPropertiesWithoutUndo();
        
        AssetDatabase.CreateAsset(material, $"{path}/Material_Plastic.asset");
    }

    private static void CreateSteelMaterial(string path)
    {
        var material = ScriptableObject.CreateInstance<MaterialData>();
        
        var so = new SerializedObject(material);
        so.FindProperty("materialId").stringValue = "steel";
        so.FindProperty("displayName").stringValue = "Steel";
        so.FindProperty("primaryColor").colorValue = new Color(0.6f, 0.6f, 0.7f);
        so.FindProperty("baseWeight").floatValue = 20f;
        so.FindProperty("resistanceMultiplier").floatValue = 1.3f;
        so.FindProperty("spinMultiplier").floatValue = 0.5f;
        so.FindProperty("resistanceTier").enumValueIndex = (int)StatTier.High;
        so.FindProperty("spinTier").enumValueIndex = (int)StatTier.Low;
        so.FindProperty("weightTier").enumValueIndex = (int)WeightTier.Heavy;
        so.FindProperty("additionalCost").intValue = 50;
        so.FindProperty("dropChance").floatValue = 25f;
        so.FindProperty("specialEffect").enumValueIndex = (int)SpecialEffect.DefenseBoost;
        so.FindProperty("shortDescription").stringValue = "Heavy durable material";
        so.FindProperty("detailedDescription").stringValue = "Heavy and durable. Excellent for Defense builds.";
        so.ApplyModifiedPropertiesWithoutUndo();
        
        AssetDatabase.CreateAsset(material, $"{path}/Material_Steel.asset");
    }

    private static void CreateGoldMaterial(string path)
    {
        var material = ScriptableObject.CreateInstance<MaterialData>();
        
        var so = new SerializedObject(material);
        so.FindProperty("materialId").stringValue = "gold";
        so.FindProperty("displayName").stringValue = "Gold";
        so.FindProperty("primaryColor").colorValue = new Color(1f, 0.84f, 0f);
        so.FindProperty("baseWeight").floatValue = 15f;
        so.FindProperty("resistanceMultiplier").floatValue = 1.0f;
        so.FindProperty("spinMultiplier").floatValue = 1.0f;
        so.FindProperty("resistanceTier").enumValueIndex = (int)StatTier.Medium;
        so.FindProperty("spinTier").enumValueIndex = (int)StatTier.Medium;
        so.FindProperty("weightTier").enumValueIndex = (int)WeightTier.Medium;
        so.FindProperty("additionalCost").intValue = 100;
        so.FindProperty("flatCoinBonus").intValue = 50;
        so.FindProperty("coinBonusMultiplier").floatValue = 1.5f;
        so.FindProperty("dropChance").floatValue = 10f;
        so.FindProperty("specialEffect").enumValueIndex = (int)SpecialEffect.CoinBonus;
        so.FindProperty("shortDescription").stringValue = "Balanced with coin bonus";
        so.FindProperty("detailedDescription").stringValue = "Gives 50 coins after battles. Balanced stats for Wealth builds.";
        so.ApplyModifiedPropertiesWithoutUndo();
        
        AssetDatabase.CreateAsset(material, $"{path}/Material_Gold.asset");
    }

    private static void CreateHoloMaterial(string path)
    {
        var material = ScriptableObject.CreateInstance<MaterialData>();
        
        var so = new SerializedObject(material);
        so.FindProperty("materialId").stringValue = "holo";
        so.FindProperty("displayName").stringValue = "Holographic";
        so.FindProperty("primaryColor").colorValue = new Color(0.6f, 0.2f, 0.8f);
        so.FindProperty("baseWeight").floatValue = 8f;
        so.FindProperty("resistanceMultiplier").floatValue = 0.95f;
        so.FindProperty("spinMultiplier").floatValue = 1.5f;
        so.FindProperty("resistanceTier").enumValueIndex = (int)StatTier.Medium;
        so.FindProperty("spinTier").enumValueIndex = (int)StatTier.High;
        so.FindProperty("weightTier").enumValueIndex = (int)WeightTier.Light;
        so.FindProperty("additionalCost").intValue = 75;
        so.FindProperty("criticalChance").floatValue = 0.2f;
        so.FindProperty("dropChance").floatValue = 15f;
        so.FindProperty("specialEffect").enumValueIndex = (int)SpecialEffect.CriticalHit;
        so.FindProperty("shortDescription").stringValue = "Reflective critical hit material";
        so.FindProperty("detailedDescription").stringValue = "Reflective surface causes critical hits. 20% crit chance.";
        so.ApplyModifiedPropertiesWithoutUndo();
        
        AssetDatabase.CreateAsset(material, $"{path}/Material_Holo.asset");
    }

    private static void CreateGlassMaterial(string path)
    {
        var material = ScriptableObject.CreateInstance<MaterialData>();
        
        var so = new SerializedObject(material);
        so.FindProperty("materialId").stringValue = "glass";
        so.FindProperty("displayName").stringValue = "Glass";
        so.FindProperty("primaryColor").colorValue = new Color(0.9f, 0.95f, 1f, 0.8f);
        so.FindProperty("baseWeight").floatValue = 6f;
        so.FindProperty("resistanceMultiplier").floatValue = 0.2f;
        so.FindProperty("spinMultiplier").floatValue = 1.5f;
        so.FindProperty("resistanceTier").enumValueIndex = (int)StatTier.Low;
        so.FindProperty("spinTier").enumValueIndex = (int)StatTier.High;
        so.FindProperty("weightTier").enumValueIndex = (int)WeightTier.Light;
        so.FindProperty("additionalCost").intValue = 25;
        so.FindProperty("isFragile").boolValue = true;
        so.FindProperty("dropChance").floatValue = 8f;
        so.FindProperty("shortDescription").stringValue = "Fragile but nimble";
        so.FindProperty("detailedDescription").stringValue = "Fragile but incredibly nimble. High risk, high reward.";
        so.ApplyModifiedPropertiesWithoutUndo();
        
        AssetDatabase.CreateAsset(material, $"{path}/Material_Glass.asset");
    }

    private static void CreateNoneMaterial(string path)
    {
        var material = ScriptableObject.CreateInstance<MaterialData>();
        
        var so = new SerializedObject(material);
        so.FindProperty("materialId").stringValue = "none";
        so.FindProperty("displayName").stringValue = "Standard";
        so.FindProperty("primaryColor").colorValue = Color.gray;
        so.FindProperty("baseWeight").floatValue = 10f;
        so.FindProperty("resistanceMultiplier").floatValue = 1.0f;
        so.FindProperty("spinMultiplier").floatValue = 1.0f;
        so.FindProperty("resistanceTier").enumValueIndex = (int)StatTier.Medium;
        so.FindProperty("spinTier").enumValueIndex = (int)StatTier.Medium;
        so.FindProperty("weightTier").enumValueIndex = (int)WeightTier.Medium;
        so.FindProperty("additionalCost").intValue = 0;
        so.FindProperty("dropChance").floatValue = 50f;
        so.FindProperty("specialEffect").enumValueIndex = (int)SpecialEffect.None;
        so.FindProperty("shortDescription").stringValue = "Standard material";
        so.FindProperty("detailedDescription").stringValue = "No special properties or effects.";
        so.ApplyModifiedPropertiesWithoutUndo();
        
        AssetDatabase.CreateAsset(material, $"{path}/Material_None.asset");
    }

    [MenuItem("Assets/Create/Bey/Create Material Database", false, 101)]
    public static void CreateMaterialDatabase()
    {
        string resourcesPath = "Assets/Resources";
        
        // Ensure Resources folder exists
        if (!AssetDatabase.IsValidFolder(resourcesPath))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }

        var database = ScriptableObject.CreateInstance<MaterialDatabase>();
        AssetDatabase.CreateAsset(database, $"{resourcesPath}/MaterialDatabase.asset");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        
        Debug.Log("Created MaterialDatabase in Resources folder. Don't forget to populate it with materials!");
        Selection.activeObject = database;
    }
}
