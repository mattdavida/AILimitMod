using MelonLoader;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using Il2CppInterop.Runtime;
using UniverseLib;

namespace AILimitMod.Services
{
    /// <summary>
    /// Access to the complete item database through GameDef.Config.Instance
    /// This contains ALL items in the game, not just player inventory
    /// </summary>
    public static class ItemDatabaseService
        {
            private static object? _config;
            private static System.Type? _configType;
            
            /// <summary>
            /// Goods (collectible items) mapping - items in 1000+ range
            /// These are safe to unlock and don't break quests
            /// </summary>
            private static readonly Dictionary<int, string> GoodsMapping = new Dictionary<int, string>
            {
                { 1001, "Crystalized Remains" },
                { 1002, "Mechanical Part" },
                { 1003, "Crystalized Disc" },
                { 1004, "Noise Tape" },
                { 1005, "Salt Brick" },
                { 1006, "Tape Player" },
                { 1007, "Sheppard's Tag" },
                { 1008, "Clergy Mask" },
                { 1009, "Twenty-Side dice" },
                { 1010, "Crystalized bone" },
                { 1011, "Chipped Chitinous" },
                { 1012, "Crystalized Cluster" },
                { 1013, "Levitating Core" },
                { 1014, "Alcohol" },
                { 1015, "Stellar Remains" },
                { 1016, "Cleansing chalice" },
                { 1038, "Firebearer's Codex, Part 1" },
                { 1039, "Firebearer's Codex, Part 2" },
                { 1040, "Firebearer's Codex, Part 3" },
                { 1041, "Firebearer's Codex, Part 4" },
                { 1042, "Firebearer's Codex, Part 5" },
                { 1043, "Firebearer's Codex, Part 6" },
                { 1044, "Firebearer's Codex, Part 7" },
                { 1045, "Firebearer's Codex, Part 8" },
                { 1046, "Firebearer's Codex, Part 9" },
                { 1047, "Firebearer's Codex, Part 10" }, // Fixed duplicate ID
                { 1048, "Firebearer's Codex, Part 11" }  // Fixed duplicate ID
            };
            
            // Toggle for infinite use functionality
            private static bool _enableInfiniteUse = false; // Default disabled - user must enable with F1
            
            public static bool EnableInfiniteUse 
            { 
                get => _enableInfiniteUse; 
                set => _enableInfiniteUse = value; 
            }
            
            /// <summary>
            /// Set infinite use for all items in the database (both enable and disable)
            /// </summary>
            public static void SetInfiniteUseForAllItems(bool enableInfinite)
            {
                try
                {
                    var allItems = GetAllItemsFromDatabase(enableInfiniteUse: enableInfinite, modifyItems: true);
                    int modifiedCount = allItems.Count;
                    
                    if (enableInfinite)
                    {
                        MelonLogger.Msg($"✅ Applied infinite use to {modifiedCount} items");
                    }
                    else
                    {
                        MelonLogger.Msg($"✅ Restored normal consumption to {modifiedCount} items");
                    }
                }
                catch (Exception ex)
                {
                    MelonLogger.Error($"Error setting infinite use: {ex.Message}");
                }
            }
            private static System.Type? _itemDefineType;
            
            /// <summary>
            /// Get the GameDef.Config.Instance singleton
            /// </summary>
            private static object? GetConfig()
            {
                if (_config != null && _configType != null) return _config;
                
                try
                {
                    // Find GameDef.Config type - focus on the known assembly
                    var assembly = System.AppDomain.CurrentDomain.GetAssemblies()
                        .FirstOrDefault(a => a.GetName().Name == "Il2CppSenseGame.Logic");
                        
                    if (assembly != null)
                    {
                        // Use the Il2Cpp class name as seen in Unity Explorer
                        _configType = assembly.GetType("Il2CppGameDef.Config");
                        if (_configType != null)
                        {
                            MelonLogger.Msg($"✅ Found Config type: {_configType.FullName}");
                        }
                        else
                        {
                            MelonLogger.Error("❌ Il2CppGameDef.Config type not found in Il2CppSenseGame.Logic assembly");
                        }
                    }
                    
                    if (_configType == null) return null;
                    
                    // Look for the game's Config instance in GlobalConfig.ConfigData
                    MelonLogger.Msg($"✅ Config class found, looking for GlobalConfig.ConfigData: {_configType.FullName}");
                    
                    // Find GlobalConfig class - correct namespace with dot
                    var globalConfigType = assembly.GetType("Il2Cpp.GlobalConfig");
                    if (globalConfigType != null)
                    {
                        MelonLogger.Msg("✅ Found GlobalConfig class, accessing ConfigData field...");
                        // Unity Explorer accesses ConfigData as a PROPERTY, not the raw NativeFieldInfoPtr field
                        var configDataProperty = globalConfigType.GetProperty("ConfigData", BindingFlags.Public | BindingFlags.Static | BindingFlags.NonPublic);
                        if (configDataProperty != null)
                        {
                            MelonLogger.Msg("✅ Found ConfigData property, using Unity Explorer's safe property access...");
                            try
                            {
                                var configObj = configDataProperty.GetValue(null);
                                if (configObj != null)
                                {
                                    MelonLogger.Msg($"✅ Got Config object via property: {configObj.GetType().FullName}");
                                    
                                    // Apply Unity Explorer's safety pattern: TryCast the result
                                    if (configObj is Il2CppSystem.Object il2cppConfigObj)
                                    {
                                        _config = il2cppConfigObj.TryCast<Il2CppGameDef.Config>();
                                    }
                                    else
                                    {
                                        _config = configObj;
                                        MelonLogger.Msg($"✅ Object is not Il2CppSystem.Object, using direct assignment: {configObj.GetType().FullName}");
                                    }
                                    
                                    if (_config != null)
                                    {
                                        MelonLogger.Msg($"✅ Successfully accessed Config: {_config.GetType().FullName}");
                                    }
                                    else
                                    {
                                        MelonLogger.Warning("⚠️ Config object is null after processing");
                                    }
                                }
                                else
                                {
                                    MelonLogger.Warning("⚠️ ConfigData property returned null");
                                }
                            }
                            catch (Exception ex)
                            {
                                MelonLogger.Error($"❌ Error accessing ConfigData property: {ex.Message}");
                            }
                        }
                        else
                        {
                            MelonLogger.Error("❌ ConfigData property not found");
                            
                            // Debug: Show what fields are actually available
                            var allFields = globalConfigType.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.NonPublic);
                            MelonLogger.Msg($"Available fields: {string.Join(", ", allFields.Select(f => f.Name))}");
                        }
                    }
                    else
                    {
                        MelonLogger.Error("❌ GlobalConfig class not found");
                        return null;
                    }
                    
                    return _config;
                }
                catch (Exception ex)
                {
                    MelonLogger.Error($"Error getting GameDef.Config.Instance: {ex.Message}");
                    return null;
                }
            }
            
            /// <summary>
            /// Get the ItemDefine type for reflection
            /// </summary>
            private static System.Type? GetItemDefineType()
            {
                if (_itemDefineType != null) return _itemDefineType;
                
                try
                {
                    // Focus on the correct assembly where GameDef.ItemDefine exists
                    var assembly = System.AppDomain.CurrentDomain.GetAssemblies()
                        .FirstOrDefault(a => a.GetName().Name == "Il2CppSenseGame.Logic");
                        
                    if (assembly != null)
                    {
                        // Use the Il2Cpp class name: Il2CppGameDef.ItemDefine
                        _itemDefineType = assembly.GetType("Il2CppGameDef.ItemDefine");
                        
                        if (_itemDefineType != null)
                        {
                            MelonLogger.Msg($"✅ Found ItemDefine type: {_itemDefineType.FullName}");
                        }
                        else
                        {
                            MelonLogger.Error($"❌ Il2CppGameDef.ItemDefine not found in Il2CppSenseGame.Logic assembly");
                        }
                    }
                    else
                    {
                        MelonLogger.Error($"❌ Il2CppSenseGame.Logic assembly not found");
                    }
                    
                    return _itemDefineType;
                }
                catch (Exception ex)
                {
                    MelonLogger.Error($"Error getting ItemDefine type: {ex.Message}");
                    return null;
                }
            }
            
            /// <summary>
            /// Get all items from database (discovery only, no modification)
            /// </summary>
            public static List<(int id, string name, object itemDefine)> GetAllItemsFromDatabase()
            {
                return GetAllItemsFromDatabase(enableInfiniteUse: false, modifyItems: false);
            }
            
            /// <summary>
            /// Get all items from the complete game database with optional infinite use modification
            /// </summary>
            public static List<(int id, string name, object itemDefine)> GetAllItemsFromDatabase(bool enableInfiniteUse, bool modifyItems = true)
            {
                var result = new List<(int id, string name, object itemDefine)>();
                int modifiedCount = 0;
                
                try
                {
                    var config = GetConfig();
                    if (config == null)
                    {
                        MelonLogger.Error("GameDef.Config.Instance not available");
                        return result;
                    }
                    
                    // Get the Item property (List<ItemDefine>) - it's an INSTANCE property!
                    var itemProperty = _configType!.GetProperty("Item", BindingFlags.Public | BindingFlags.Instance);
                    if (itemProperty == null)
                    {
                        MelonLogger.Error("Config.Item instance property not found");
                        return result;
                    }
                    
                    var itemList = itemProperty.GetValue(config); // Use the config instance
                    if (itemList == null)
                    {
                        MelonLogger.Warning("Config.Item list is null");
                        return result;
                    }
                    
                    MelonLogger.Msg($"✅ Found Config.Item with type: {itemList.GetType().FullName}");
                    
                    // Enumerate the List<ItemDefine>
                    var listType = itemList.GetType();
                    var getEnumeratorMethod = listType.GetMethod("GetEnumerator", Type.EmptyTypes);
                    if (getEnumeratorMethod != null)
                    {
                        var enumerator = getEnumeratorMethod.Invoke(itemList, null);
                        if (enumerator != null)
                        {
                            var enumeratorType = enumerator.GetType();
                            var moveNextMethod = enumeratorType.GetMethod("MoveNext");
                            var currentProperty = enumeratorType.GetProperty("Current");
                            
                            if (moveNextMethod != null && currentProperty != null)
                            {
                                while ((bool)moveNextMethod.Invoke(enumerator, null))
                                {
                                    var current = currentProperty.GetValue(enumerator);
                                    if (current != null)
                                    {
                                        // Extract ItemDefine properties
                                        var itemDefineType = current.GetType();
                                        
                                        // Get ID
                                        var idProp = itemDefineType.GetProperty("ID");
                                        var id = idProp?.GetValue(current);
                                        
                                        // Get Name (try NameID first, then other name properties)
                                        var nameIdProp = itemDefineType.GetProperty("NameID");
                                        var nameId = nameIdProp?.GetValue(current);
                                        
                                        // For now, use NameID as identifier, later we can look up localized strings
                                        var displayName = $"Item_{id}_NameID_{nameId}";
                                        
                                        // Try to get other useful properties for name
                                        var iconProp = itemDefineType.GetProperty("Icon");
                                        var icon = iconProp?.GetValue(current);
                                        
                                        var sortTypeProp = itemDefineType.GetProperty("SortType");
                                        var sortType = sortTypeProp?.GetValue(current);
                                        
                                        // Get additional rich data from ItemDefine
                                        var descriptionIdProp = itemDefineType.GetProperty("DescriptionID");
                                        var descriptionId = descriptionIdProp?.GetValue(current);
                                        
                                        var rarityProp = itemDefineType.GetProperty("RarityLevel");
                                        var rarity = rarityProp?.GetValue(current);
                                        
                                        var sellPriceProp = itemDefineType.GetProperty("SellPrice");
                                        var sellPrice = sellPriceProp?.GetValue(current);
                                        
                                        var maxCountProp = itemDefineType.GetProperty("MaxCount");
                                        var maxCount = maxCountProp?.GetValue(current);
                                        
                                        var useTypeProp = itemDefineType.GetProperty("Type");
                                        var useType = useTypeProp?.GetValue(current);
                                        
                                        // Set IsInfinite for all consumable items (only if modification requested)
                                        if (modifyItems)
                                        {
                                            var isInfiniteProp = itemDefineType.GetProperty("IsInfinite");
                                            if (isInfiniteProp != null && isInfiniteProp.CanWrite)
                                            {
                                                try
                                                {
                                                    isInfiniteProp.SetValue(current, enableInfiniteUse);
                                                    modifiedCount++;
                                                }
                                                catch
                                                {
                                                    // Silently continue if modification fails
                                                }
                                            }
                                        }

                                        if (icon != null && !string.IsNullOrEmpty(icon.ToString()))
                                        {
                                            // Use ItemDefine.ID to get real name from known mapping (discovered via testing)
                                            var knownNames = new Dictionary<int, string>
                                            {
                                                // Regular consumables (1-999)
                                                {1, "Life Dew"}, {2, "Mud Ball"}, {3, "Salted Mud Ball"}, {4, "Eucharist"},
                                                {5, "Stone"}, {6, "Mini Bomb"}, {7, "Portable Electrification"}, {8, "Pure Crystal"},
                                                {9, "Magnetic Surge"}, {10, "Stabilizer"}, {11, "Devitalized Fetus"}, {12, "Disordered Fetus"},
                                                {13, "Portable Ignition"}, {14, "Antidote"}, {15, "Envenomed Needle"}, {16, "Phosphorous Dart"},
                                                {17, "Sacred Blood Crystal"}, {18, "Shriek Core"}, {19, "Portable Lightning Bolt"}, {20, "Portable Lightning Orb"},
                                                {25, "Broken Branch"}, {26, "Ore Bell"}, 
                                                {101, "Luminous Carbon"}, {102, "Luminous Diamond"}, {103, "Luminous Silica"}, {104, "Iridescence"},
                                                {105, "Tiny Resonance"}, {106, "Contemporary Resonance"}, {107, "Hereditary Resonance"}, {108, "Adaptive Fragment"},
                                                
                                                // Goods (1000-1999) - Safe to unlock, don't break quests
                                                {1001, "Crystalized Remains"}, {1002, "Mechanical Part"}, {1003, "Crystalized Disc"}, {1004, "Noise Tape"},
                                                {1005, "Salt Brick"}, {1006, "Tape Player"}, {1007, "Sheppard's Tag"}, {1008, "Clergy Mask"},
                                                {1009, "Twenty-Side dice"}, {1010, "Crystalized bone"}, {1011, "Chipped Chitinous"}, {1012, "Crystalized Cluster"},
                                                {1013, "Levitating Core"}, {1014, "Alcohol"}, {1015, "Stellar Remains"}, {1016, "Cleansing chalice"},
                                                {1038, "Firebearer's Codex, Part 1"}, {1039, "Firebearer's Codex, Part 2"}, {1040, "Firebearer's Codex, Part 3"},
                                                {1041, "Firebearer's Codex, Part 4"}, {1042, "Firebearer's Codex, Part 5"}, {1043, "Firebearer's Codex, Part 6"},
                                                {1044, "Firebearer's Codex, Part 7"}, {1045, "Firebearer's Codex, Part 8"}, {1046, "Firebearer's Codex, Part 9"},
                                                {1047, "Firebearer's Codex, Part 10"}, {1048, "Firebearer's Codex, Part 11"},
                                                
                                                // Key items (2000+) - EXCLUDED from dropdown to prevent quest breaking
                                                // {2001, "Standard Spell Frame"}, {2002, "Counter Field"}, {2003, "Shield"}, // Commented out - don't show these
                                                
                                                // Other items
                                                {10403, "Envenomed Needle"}, {10404, "Sacred Blood Crystal"}
                                            };
                                            
                                            var itemName = knownNames.ContainsKey((int)id) ? knownNames[(int)id] : $"Unknown Item {id}";
                                            var itemDesc = $"ItemID:{id}, UseType:{useType}, Rarity:{rarity}";
                                            
                                            displayName = $"🎯 {itemName}\n" +
                                                        $"    ├─ Description: {itemDesc}\n" +
                                                        $"    ├─ Icon: {icon}\n" +
                                                        $"    ├─ IDs: Item:{id}, Name:{nameId}, Desc:{descriptionId}\n" +
                                                        $"    ├─ Types: Sort:{sortType}, Use:{useType}\n" +
                                                        $"    └─ Stats: Rarity:{rarity}, Price:{sellPrice}, Max:{maxCount}";
                                        }
                                        
                                        if (id != null)
                                        {
                                            int itemId = (int)id;
                                            
                                            // Filter out key items (2000+) to prevent quest breaking
                                            // These items can break quest progression if unlocked improperly
                                            if (itemId < 2000)
                                            {
                                                result.Add((itemId, displayName, current));
                                            }
                                            // Optionally log filtered items for debugging
                                            else if (itemId >= 2000 && itemId < 2010) // Only log first few to avoid spam
                                            {
                                                MelonLogger.Msg($"🔒 Filtered key item ID {itemId} (quest-critical)");
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    MelonLogger.Error($"Error enumerating Config.Item list: {ex.Message}");
                }
                
                if (enableInfiniteUse && modifiedCount > 0)
                {
                    MelonLogger.Msg($"🎯 SUCCESS: Enabled infinite use for {modifiedCount} items!");
                }
                else if (enableInfiniteUse && modifiedCount == 0)
                {
                    MelonLogger.Msg("⚠️ No items were modified for infinite use");
                }
                
                return result;
            }
            
            /// <summary>
            /// Get localized string by ID using LocalizationManager.Instance.GetCurLocal()
            /// </summary>
            private static string? GetLocalizedString(int localizationId)
            {
                try
                {
                    // Use LocalizationManager.Instance.GetCurLocal(int id)
                    var localizationManagerType = AppDomain.CurrentDomain.GetAssemblies()
                        .SelectMany(a => a.GetTypes())
                        .FirstOrDefault(t => t.FullName == "LocalizationManager");
                    
                    if (localizationManagerType == null) return null;
                    
                    var instanceProperty = localizationManagerType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
                    if (instanceProperty == null) return null;
                    
                    var localizationManager = instanceProperty.GetValue(null);
                    if (localizationManager == null) return null;
                    
                    var getCurLocalMethod = localizationManagerType.GetMethod("GetCurLocal", new Type[] { typeof(int) });
                    if (getCurLocalMethod == null) return null;
                    
                    var result = getCurLocalMethod.Invoke(localizationManager, new object[] { localizationId });
                    return result?.ToString();
                }
                catch (Exception ex)
                {
                    // Silently fail for localization lookup
                    return null;
                }
            }
            
            /// <summary>
            /// Get specific item by ID using Config.GetItemByID
            /// </summary>
            public static object? GetItemByID(int id)
            {
                try
                {
                    var config = GetConfig();
                    if (config == null) return null;
                    
                    var getItemByIdMethod = _configType!.GetMethod("GetItemByID", new[] { typeof(int), GetItemDefineType() });
                    if (getItemByIdMethod == null) return null;
                    
                    return getItemByIdMethod.Invoke(config, new object[] { id, null });
                }
                catch (Exception ex)
                {
                    MelonLogger.Error($"Error getting item by ID {id}: {ex.Message}");
                    return null;
                }
            }
            
            /// <summary>
            /// Show complete database discovery with all items and categories (F2 Debug)
            /// </summary>
            public static void LogAllItemsFromDatabase()
            {
                try
                {
                    MelonLogger.Msg("🔍 F2 - Complete Item Database Discovery");
                    MelonLogger.Msg($"🔧 Current infinite use setting: {(EnableInfiniteUse ? "ENABLED" : "DISABLED")} (Toggle with F1)");
                    
                    var allItems = GetAllItemsFromDatabase(); // F2 is discovery only - no modification
                    
                    if (allItems.Count == 0)
                    {
                        MelonLogger.Warning("❌ No items found in database");
                        return;
                    }
                    
                    MelonLogger.Msg($"📊 Database Summary: {allItems.Count} total items discovered");
                    
                    // Group by type if we can extract it
                    var itemsByType = new Dictionary<string, List<(int id, string name)>>();
                    foreach (var item in allItems)
                    {
                        try
                        {
                            var itemDefineType = item.itemDefine.GetType();
                            var sortTypeProp = itemDefineType.GetProperty("SortType");
                            var sortType = sortTypeProp?.GetValue(item.itemDefine)?.ToString() ?? "Unknown";
                            
                            if (!itemsByType.ContainsKey(sortType))
                                itemsByType[sortType] = new List<(int, string)>();
                            
                            itemsByType[sortType].Add((item.id, item.name));
                        }
                        catch { }
                    }
                    
                    MelonLogger.Msg("\n📊 Items grouped by type:");
                    foreach (var group in itemsByType.OrderBy(g => g.Key))
                    {
                        MelonLogger.Msg($"[TYPE_{group.Key}] {group.Value.Count} items: {string.Join(", ", group.Value.Take(5).Select(x => $"ID{x.id}"))}...");
                    }
                    
                    MelonLogger.Msg($"\n=== DATABASE DISCOVERY COMPLETE ===");
                    MelonLogger.Msg($"📈 Total items in complete database: {allItems.Count}");
                    MelonLogger.Msg($"🎯 This is the COMPLETE item catalog, not just player inventory!");
                    
                    // Show ALL 122 items with their real names
                    MelonLogger.Msg("\n🎯 COMPLETE ITEM DATABASE - ALL 122 ITEMS:");
                    MelonLogger.Msg("📋 Item ID Ranges:");
                    MelonLogger.Msg("   1-999: Consumables & Materials (player obtainable)");
                    MelonLogger.Msg("   1000-1999: Goods (collectibles, lore items)");
                    MelonLogger.Msg("   2000-2999: Key Items (quest items, spells)");
                    MelonLogger.Msg("   10000+: Debug/NG+ variants (ignore for dropdown)");
                    MelonLogger.Msg("");
                    
                    var detailedItems = GetAllItemsFromDatabase();
                    
                    foreach (var item in detailedItems)
                    {
                        var category = item.id < 1000 ? "CONSUMABLE" : 
                                      item.id < 2000 ? "GOODS" : 
                                      item.id < 10000 ? "KEY_ITEM" : "DEBUG";
                        MelonLogger.Msg($"ID{item.id}: {item.name} [{category}]");
                    }
                }
                catch (Exception ex)
                {
                    MelonLogger.Error($"Error in LogAllItemsFromDatabase: {ex.Message}");
                }
            }
        
        /// <summary>
        /// Get ALL items from database INCLUDING key items (2000+) - for unlock buttons only
        /// This bypasses the safety filtering in GetAllItemsFromDatabase()
        /// </summary>
        public static List<(int id, string name, int current)> GetAllItemsIncludingKeyItems()
        {
            var result = new List<(int id, string name, int current)>();
            
            try
            {
                MelonLogger.Msg("🔍 Discovering ALL items including key items (2000+)...");
                
                // Use the same discovery logic as GetAllItemsFromDatabase but without filtering
                var config = GetConfig();
                if (config == null)
                {
                    MelonLogger.Error("❌ Config.Instance not available for key item discovery");
                    return result;
                }
                
                // Get the Item property (List<ItemDefine>) - it's an INSTANCE property!
                var itemProperty = _configType!.GetProperty("Item", BindingFlags.Public | BindingFlags.Instance);
                if (itemProperty == null)
                {
                    MelonLogger.Error("❌ Config.Item instance property not found");
                    return result;
                }
                
                var itemList = itemProperty.GetValue(config); // Use the config instance
                if (itemList == null)
                {
                    MelonLogger.Error("❌ Config.Item list is null");
                    return result;
                }
                
                // Enumerate the List<ItemDefine>
                var listType = itemList.GetType();
                var getEnumeratorMethod = listType.GetMethod("GetEnumerator", Type.EmptyTypes);
                if (getEnumeratorMethod != null)
                {
                    var enumerator = getEnumeratorMethod.Invoke(itemList, null);
                    if (enumerator != null)
                    {
                        var enumeratorType = enumerator.GetType();
                        var moveNextMethod = enumeratorType.GetMethod("MoveNext");
                        var currentProperty = enumeratorType.GetProperty("Current");
                        
                        if (moveNextMethod != null && currentProperty != null)
                        {
                            while ((bool)moveNextMethod.Invoke(enumerator, null))
                            {
                                var item = currentProperty.GetValue(enumerator);
                                if (item == null) continue;
                                
                                var idProperty = item.GetType().GetProperty("ID");
                                var id = idProperty?.GetValue(item);
                                
                                if (id != null)
                                {
                                    int itemId = (int)id;
                                    
                                    // Use the GoodsMapping for display names
                                    string displayName = GoodsMapping.ContainsKey(itemId) ? GoodsMapping[itemId] : $"Unknown Item {itemId}";
                                    
                                    // For current count, we'll just use 0 since this is for unlock operations
                                    int currentCount = 0;
                                    
                                    // NO FILTERING - include ALL items including key items
                                    result.Add((itemId, displayName, currentCount));
                                }
                            }
                        }
                    }
                }
                
                MelonLogger.Msg($"🔍 Found {result.Count} total items including key items");
                return result.OrderBy(x => x.id).ToList();
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error in GetAllItemsIncludingKeyItems: {ex.Message}");
                return result;
            }
        }
    }
}