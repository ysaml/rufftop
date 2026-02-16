# Material System & Chip Display

A ScriptableObject-based material system for flexible part configuration and visual chip display.

## Overview

The Material System uses **ScriptableObjects** instead of enums, making it easy to:
- Add/remove materials without code changes
- Configure all material properties in the Inspector
- Reuse materials across parts, chips, and other systems

## Architecture

```
MaterialData (ScriptableObject)
    ↓
MaterialDatabase (Singleton ScriptableObject)
    ↓
Part (MonoBehaviour) ← Uses MaterialData
    ↓
ChipDisplaySystem (MonoBehaviour) ← Displays chips based on MaterialData
```

## Files

| File | Description |
|------|-------------|
| `Materials/MaterialData.cs` | ScriptableObject defining a material |
| `Materials/MaterialDatabase.cs` | Central database for all materials |
| `Parts/Part.cs` | Base class for parts, uses MaterialData |
| `ChipDisplaySystem.cs` | Visual chip display based on part properties |
| `Editor/MaterialDataCreator.cs` | Editor tools to create preset materials |

## Quick Start

### 1. Create Material Database

1. Go to **Assets > Create > Bey > Create Material Database**
2. This creates `Resources/MaterialDatabase.asset`

### 2. Create Preset Materials

1. Go to **Assets > Create > Bey > Create All Preset Materials**
2. This creates materials in `Materials/Presets/`:
   - Material_Plastic
   - Material_Steel
   - Material_Gold
   - Material_Holo
   - Material_Glass
   - Material_None

### 3. Populate Database

1. Select `MaterialDatabase` in Resources folder
2. Drag all materials into the `Materials` list
3. Set `Default Material` to `Material_None`

### 4. Assign Materials to Parts

1. Select a Part prefab (Crown, Link, Driver, Bling)
2. Drag a MaterialData asset to the `Material Data` field

## Creating Custom Materials

1. Go to **Assets > Create > Bey > Material Data**
2. Configure properties in Inspector:

### Basic Info
- **Material ID**: Unique identifier (auto-generated from name)
- **Display Name**: UI display name
- **Icon**: Sprite for UI
- **Primary Color**: Material color theme
- **Render Material**: Unity Material for 3D rendering

### Stats & Multipliers
- **Base Weight**: Weight contribution (grams)
- **Resistance Multiplier**: 0.1-2.0 (1.0 = neutral)
- **Spin Multiplier**: 0.1-2.0 (1.0 = neutral)
- **Tiers**: Low/Medium/High for chip display

### Cost & Economy
- **Additional Cost**: Extra cost when using this material
- **Flat Coin Bonus**: Coins earned after battle
- **Coin Bonus Multiplier**: Multiplier for coin earnings

### Special Properties
- **Can Be Lucky**: Allow lucky bonuses
- **Critical Chance**: 0-1 (0.2 = 20% crit)
- **Is Fragile**: Breaks easier
- **Special Effect**: Effect type (see below)

### Drop Rate
- **Drop Chance**: 0-100% for random generation

## Special Effects

```csharp
public enum SpecialEffect
{
    None,           // No special effect
    CoinBonus,      // Gold - extra coins
    CriticalHit,    // Holo - chance for crits
    SpeedBoost,     // Plastic - faster movement
    DefenseBoost,   // Steel - more defense
    Fragile,        // Glass - high risk/reward
    Lucky           // Special lucky effects
}
```

## Chip Display System

The ChipDisplaySystem automatically shows visual chips based on part properties.

### Setup

1. Add `ChipDisplaySystem` component to a GameObject
2. Create chip GameObjects (icons/badges)
3. Map chips in Inspector:

```
Material Chips:
  - Material: Material_Steel → Chip Object: SteelChipIcon
  - Material: Material_Gold  → Chip Object: GoldChipIcon

Resistance Chips:
  - Tier: High   → Chip Object: HighResistChip
  - Tier: Medium → Chip Object: MedResistChip
  - Tier: Low    → Chip Object: LowResistChip

(Same for Spin, Weight, Rarity, Effects)
```

### Usage

```csharp
// Automatic display (recommended)
chipDisplaySystem.DisplayChipsForPart(part);

// Display for material only
chipDisplaySystem.DisplayChipsForMaterial(materialData);

// Manual control
chipDisplaySystem.ShowMaterialChip(goldMaterial);
chipDisplaySystem.ShowResistanceChip(StatTier.High);
chipDisplaySystem.ShowRarityChip(Rarity.Legendary);

// Property toggles
chipDisplaySystem.ShowLucky(true);
chipDisplaySystem.ShowBroken(false);
chipDisplaySystem.ShowFragile(true);

// Hide all
chipDisplaySystem.HideAllChips();
```

## Part API

### Get Material Info

```csharp
Part part = GetComponent<Part>();

// Material data
MaterialData mat = part.Material;
string name = part.GetMaterialName();
Sprite icon = part.GetMaterialIcon();
Color color = part.GetMaterialColor();

// Stats (with material multipliers applied)
float weight = part.GetWeight();
float resistance = part.GetResistance();
float spin = part.GetSpin();

// Tiers (for chip display)
StatTier resistTier = part.GetResistanceTier();
StatTier spinTier = part.GetSpinTier();
WeightTier weightTier = part.GetWeightTier();

// Special effects
SpecialEffect effect = part.GetSpecialEffect();
float critChance = part.GetCriticalChance();
bool fragile = part.IsFragile();
int coinBonus = part.GetMaterialCoinBonus();

// Descriptions
string summary = part.GetMaterialDescription();
string formatted = part.GetFormattedMaterialDescription();
```

### Set Material

```csharp
// Direct assignment
part.Material = steelMaterial;

// From database
part.Material = MaterialDatabase.Instance.GetMaterial("gold");
part.Material = MaterialDatabase.Instance.GetRandomMaterial();
```

## MaterialDatabase API

```csharp
var db = MaterialDatabase.Instance;

// Get by ID
MaterialData mat = db.GetMaterial("steel");

// Get by index
MaterialData mat = db.GetMaterialAt(0);

// Random selection
MaterialData random = db.GetRandomMaterial();
MaterialData randomExcluding = db.GetRandomMaterialExcluding(glassMat);

// Filter
List<MaterialData> heavyMats = db.GetMaterialsByWeight(WeightTier.Heavy);
List<MaterialData> critMats = db.GetMaterialsWithEffect(SpecialEffect.CriticalHit);

// Check
bool exists = db.HasMaterial("gold");
int index = db.IndexOf(goldMaterial);
```

## Backwards Compatibility

The system maintains backwards compatibility with the old `MaterialType` enum:

```csharp
// Legacy property still works (reads/writes to new system)
part.materialProperties.materialType  // Returns MaterialType enum

// Legacy chip display
chipDisplaySystem.ShowMaterialChipLegacy(MaterialType.steel);
```

Parts with the old `materialProperties` field will continue to work.
Migrate gradually by assigning `MaterialData` assets.

## Tiers & Enums

```csharp
public enum StatTier { Low, Medium, High }
public enum WeightTier { Light, Medium, Heavy }

public enum Rarity { Common, Uncommon, Rare, Epic, Legendary }
```

## Tips

1. **Organization**: Keep materials in `Assets/Materials/`
2. **Naming**: Use `Material_Name` convention
3. **Database**: Always have one in `Resources/MaterialDatabase`
4. **Default**: Set a neutral default material
5. **Drop Chances**: Should total ~100% for proper random selection
6. **Presets**: Use editor tools to create standard materials

## Migration from Enum System

1. Create MaterialDatabase and preset materials
2. Update Part prefabs to use `Material Data` field
3. The `materialProperties` field still works for legacy
4. Gradually migrate all parts to use MaterialData
