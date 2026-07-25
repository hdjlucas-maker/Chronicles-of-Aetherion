using System;
using UnityEngine;

namespace Aetherion.Inventory
{
    public enum ItemCategory
    {
        Weapon, Shield, Armor, Helmet, Boots, Gloves, Ring, Amulet, Back,
        Potion, Food, Drink, Material, Tool, Block, Seed, Book, Scroll,
        Relic, Key, Quest, Currency, Misc
    }

    public enum ItemType
    {
        None, Weapon, Staff, Shield, Helmet, Chestplate, Leggings, Boots, Gloves,
        Ring, Necklace, Offhand, Consumable, Material, Misc
    }

    public enum ItemRarity
    {
        Common, Uncommon, Rare, Epic, Legendary, Mythic, Divine
    }

    public enum WeaponType
    {
        Sword, Axe, Mace, Dagger, Spear, Bow, Crossbow, Staff, Wand, Tome, Fist, Scythe
    }

    /// <summary>
    /// Immutable data definition for an item type.
    /// </summary>
    [Serializable]
    public class ItemData
    {
        // ─── Identity ─────────────────────────────────────────────────────────
        public string      Id;
        public string      Name;
        public string      Description;
        public string      itemName => Name;
        public ItemType    itemType => ResolveItemType();
        public string      Lore;
        public ItemCategory Category;
        public ItemRarity   Rarity;
        public int         MaxStack;    // 1 for equipment, 64+ for materials
        public float       Weight;
        public int         GoldValue;
 
        private ItemType ResolveItemType()
        {
            if (IsEquippable)
            {
                return EquipSlot switch
                {
                    EquipSlot.Head      => ItemType.Helmet,
                    EquipSlot.Chest     => ItemType.Chestplate,
                    EquipSlot.Legs      => ItemType.Leggings,
                    EquipSlot.Feet      => ItemType.Boots,
                    EquipSlot.MainHand  => WeaponType == WeaponType.Staff ? ItemType.Staff : ItemType.Weapon,
                    EquipSlot.OffHand   => ItemType.Offhand,
                    EquipSlot.Accessory => ItemType.Necklace,
                    _                   => ItemType.Misc,
                };
            }
            if (IsConsumable) return ItemType.Consumable;
            if (Category == ItemCategory.Material || Category == ItemCategory.Block || Category == ItemCategory.Seed)
                return ItemType.Material;
            return ItemType.Misc;
        }
        public string      IconId;
        public string      ModelId;

        // ─── Equipment Stats ──────────────────────────────────────────────────
        public bool   IsEquippable;
        public EquipSlot EquipSlot;
        public WeaponType WeaponType;
        public float  Damage;
        public float  DamageMin;
        public float  DamageMax;
        public float  AttackSpeed;
        public float  AttackRange;
        public float  Defense;
        public float  MagicDefense;
        public float  Durability;
        public float  MaxDurability;

        // ─── Stat Bonuses ─────────────────────────────────────────────────────
        public float BonusStrength;
        public float BonusAgility;
        public float BonusIntelligence;
        public float BonusVitality;
        public float BonusEndurance;
        public float BonusLuck;
        public float BonusDefense;
        public float BonusMagicPower;
        public float BonusCritChance;
        public float BonusMoveSpeed;
        public float BonusHealthRegen;
        public float BonusManaRegen;

        // ─── Resistances ──────────────────────────────────────────────────────
        public float ResistFire;
        public float ResistIce;
        public float ResistLightning;
        public float ResistPoison;
        public float ResistDark;
        public float ResistHoly;

        // ─── Consumable ───────────────────────────────────────────────────────
        public bool   IsConsumable;
        public float  HealAmount;
        public float  ManaRestoreAmount;
        public float  StaminaRestoreAmount;
        public float  HungerRestoreAmount;
        public float  ThirstRestoreAmount;
        public string[] AppliedEffects;
        public float[]  EffectDurations;
        public float[]  EffectIntensities;
        public float    ConsumeDuration;  // time to consume

        // ─── Tool ─────────────────────────────────────────────────────────────
        public string ToolType;    // "Pickaxe","Axe","Shovel","Hoe","FishingRod"
        public float  ToolPower;   // mining speed multiplier
        public string[] CanHarvest; // block categories this tool can harvest

        // ─── Magic ────────────────────────────────────────────────────────────
        public string[] GrantedSpells;
        public float    MagicPowerBonus;
        public float    SpellCooldownReduction;

        // ─── Requirements ─────────────────────────────────────────────────────
        public int    RequiredLevel;
        public string RequiredClass;
        public float  RequiredStrength;
        public float  RequiredAgility;
        public float  RequiredIntelligence;

        // ─── Crafting ─────────────────────────────────────────────────────────
        public bool   IsCraftable;
        public string CraftingRecipeId;

        // ─── Special ──────────────────────────────────────────────────────────
        public string SpecialAbility;
        public string SetId;       // for set bonuses
        public bool   IsUnique;
        public bool   IsQuestItem;
        public bool   IsBindOnPickup;
        public bool   IsBindOnEquip;
    }

    /// <summary>
    /// Runtime instance of an item (with quantity, durability, enchantments).
    /// </summary>
    [Serializable]
     public class ItemInstance
     {
         public string ItemId;
         public int    Quantity;
         public float  Durability;
         public int    EnchantmentLevel;
         public string[] Enchantments;
         public bool   IsIdentified;
 
         public ItemInstance(string id, int qty = 1)
         {
             ItemId    = id;
             Quantity  = qty;
             IsIdentified = true;
         }
 
         public ItemData GetData() => ItemDatabase.Instance?.GetItem(ItemId);
     }
 
     [Serializable]
     public class InventoryItem
     {
         public ItemData itemData;
         public int quantity;
     }
 }
 
    [Serializable]
    public class InventoryItem
    {
        public ItemData itemData;
        public int quantity;
    }
}
