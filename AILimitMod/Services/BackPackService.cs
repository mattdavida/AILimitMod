using MelonLoader;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using Il2CppInterop.Runtime;
using UniverseLib;

namespace AILimitMod.Services
{
    public class BackPackService
    {
        private static BackPackService? _instance;
        public static BackPackService Instance => _instance ??= new BackPackService();
        
        // Cached game references (like heroController in Silksong)
        private System.Type? _backPackManagerType;
        private object? _backPackInstance;
        
        // Cached discovery data (refreshed on scene load)
        private List<(int id, string name)>? _discoveredItems;
        private List<(int id, string name)>? _discoveredArmor;
        
        // Scene tracking for refresh detection
        private string _lastSceneName = "";
        private int _lastItemDicCount = -1;
        
        private BackPackService() { }
        
        // Public properties for null checking (like heroController)
        public bool IsBackPackManagerAvailable => _backPackInstance != null;
        public bool AreItemsDiscovered => _discoveredItems != null;
        public bool IsArmorDiscovered => _discoveredArmor != null;
        
        #region Common Unlock Helpers - Refactored Pattern
        
        /// <summary>
        /// Common pattern for all unlock operations - handles error checking, logging, and exception handling
        /// </summary>
        private bool ExecuteUnlockOperation(string operationName, Func<UnlockResult> unlockLogic)
        {
            if (_backPackInstance == null)
            {
                MelonLogger.Error($"BackPackManager not available for {operationName}");
                return false;
            }

            try
            {
                MelonLogger.Msg($"🚀 {operationName} - Starting...");
                var result = unlockLogic();
                
                if (result.Success)
                {
                    MelonLogger.Msg($"✅ {operationName} completed successfully! Added {result.AddedCount} items");
                }
                else
                {
                    MelonLogger.Warning($"⚠️ {operationName} completed with issues. Added {result.AddedCount} items");
                }
                
                return result.Success;
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"❌ Error in {operationName}: {ex.Message}");
                return false;
            }
        }
        
        /// <summary>
        /// Result structure for unlock operations
        /// </summary>
        private struct UnlockResult
        {
            public bool Success { get; set; }
            public int AddedCount { get; set; }
            public string Details { get; set; }
            
            public UnlockResult(bool success, int addedCount, string details = "")
            {
                Success = success;
                AddedCount = addedCount;
                Details = details;
            }
        }
        
        /// <summary>
        /// Range-based unlock helper for items like armor, headwear, etc.
        /// </summary>
        private UnlockResult UnlockItemRange(int startId, int endId, Func<int, bool> addItemFunc, string itemType)
        {
            int successCount = 0;
            int totalAttempts = endId - startId + 1;
            
            for (int id = startId; id <= endId; id++)
            {
                try
                {
                    if (addItemFunc(id))
                    {
                        successCount++;
                    }
                }
                catch (Exception ex)
                {
                    MelonLogger.Warning($"Failed to add {itemType} ID {id}: {ex.Message}");
                }
            }
            
            bool success = successCount > 0;
            return new UnlockResult(success, successCount, $"{successCount}/{totalAttempts} {itemType} items processed");
        }
        
        /// <summary>
        /// Specific items unlock helper for hardcoded lists
        /// </summary>
        private UnlockResult UnlockSpecificItems(int[] itemIds, Func<int, bool> addItemFunc, string itemType)
        {
            int successCount = 0;
            
            foreach (int id in itemIds)
            {
                try
                {
                    if (addItemFunc(id))
                    {
                        successCount++;
                    }
                }
                catch (Exception ex)
                {
                    MelonLogger.Warning($"Failed to add {itemType} ID {id}: {ex.Message}");
                }
            }
            
            bool success = successCount > 0;
            return new UnlockResult(success, successCount, $"{successCount}/{itemIds.Length} {itemType} items processed");
        }
        
        /// <summary>
        /// Helper method for adding magic spells using reflection
        /// </summary>
        private bool AddMagic(int magicId)
        {
            try
            {
                var addMagicMethod = _backPackManagerType?.GetMethod("AddMagic", new[] { typeof(int) });
                if (addMagicMethod == null)
                {
                    MelonLogger.Error("AddMagic method not found");
                    return false;
                }
                
                var result = addMagicMethod.Invoke(_backPackInstance, new object[] { magicId });
                return result != null;
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"Failed to add magic ID {magicId}: {ex.Message}");
                return false;
            }
        }
        
        /// <summary>
        /// Helper method for adding accessories (nucleus) using reflection
        /// </summary>
        private bool AddAccessories(int accessoryId)
        {
            try
            {
                var addAccessoriesMethod = _backPackManagerType?.GetMethod("AddAccessories", new[] { typeof(int) });
                if (addAccessoriesMethod == null)
                {
                    MelonLogger.Error("AddAccessories method not found");
                    return false;
                }
                
                var result = addAccessoriesMethod.Invoke(_backPackInstance, new object[] { accessoryId });
                return result != null;
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"Failed to add accessory ID {accessoryId}: {ex.Message}");
                return false;
            }
        }
        
        /// <summary>
        /// Helper method for adding weapons with skill using reflection
        /// </summary>
        private bool AddWeaponWithSkill(int weaponId)
        {
            try
            {
                var addWeaponMethod = _backPackManagerType?.GetMethod("AddWeaponWithSkill", new[] { typeof(int) });
                if (addWeaponMethod == null)
                {
                    MelonLogger.Error("AddWeaponWithSkill method not found");
                    return false;
                }
                
                var result = addWeaponMethod.Invoke(_backPackInstance, new object[] { weaponId });
                return result != null;
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"Failed to add weapon ID {weaponId}: {ex.Message}");
                return false;
            }
        }
        
        /// <summary>
        /// Direct reflection-based AddWeaponWithSkill for range scanning
        /// </summary>
        private bool AddWeaponDirect(int weaponId)
        {
            try
            {
                var addWeaponMethod = _backPackManagerType?.GetMethod("AddWeaponWithSkill", new[] { typeof(int) });
                if (addWeaponMethod != null)
                {
                    var result = addWeaponMethod.Invoke(_backPackInstance, new object[] { weaponId });
                    return result != null;
                }
                return false;
            }
            catch
            {
                return false;
            }
        }
        
        /// <summary>
        /// Direct reflection-based AddMagic for discovery (bypasses our AddMagic method)
        /// </summary>
        private bool AddMagicDirect(int magicId)
        {
            try
            {
                var addMagicMethod = _backPackManagerType?.GetMethod("AddMagic", new[] { typeof(int) });
                if (addMagicMethod != null)
                {
                    var result = addMagicMethod.Invoke(_backPackInstance, new object[] { magicId });
                    return result != null;
                }
                return false;
            }
            catch
            {
                return false;
            }
        }
        
        /// <summary>
        /// Direct reflection-based AddAccessories for discovery (bypasses our AddAccessories method)
        /// </summary>
        private bool AddAccessoriesDirect(int accessoryId)
        {
            try
            {
                var addAccessoriesMethod = _backPackManagerType?.GetMethod("AddAccessories", new[] { typeof(int) });
                if (addAccessoriesMethod != null)
                {
                    var result = addAccessoriesMethod.Invoke(_backPackInstance, new object[] { accessoryId });
                    return result != null;
                }
                return false;
            }
            catch
            {
                return false;
            }
        }
        
        /// <summary>
        /// Dictionary-based unlock helper for items with name mappings
        /// </summary>
        private UnlockResult UnlockDictionaryItems(Dictionary<int, string> itemDict, Func<int, bool> addItemFunc, string itemType)
        {
            int successCount = 0;
            
            foreach (var kvp in itemDict)
            {
                try
                {
                    if (addItemFunc(kvp.Key))
                    {
                        successCount++;
                    }
                }
                catch (Exception ex)
                {
                    MelonLogger.Warning($"Failed to add {itemType} '{kvp.Value}' (ID: {kvp.Key}): {ex.Message}");
                }
            }
            
            bool success = successCount > 0;
            return new UnlockResult(success, successCount, $"{successCount}/{itemDict.Count} {itemType} items processed");
        }
        
        /// <summary>
        /// Wrapper for AddHeadwear to match Func<int, bool> signature
        /// </summary>
        private bool AddHeadwearWrapper(int headwearId)
        {
            return AddHeadwear(headwearId);
        }
        
        /// <summary>
        /// Wrapper for AddArmor to match Func<int, bool> signature
        /// </summary>
        private bool AddArmorWrapper(int armorId)
        {
            return AddArmor(armorId);
        }
        
        /// <summary>
        /// Direct reflection-based AddArmor for discovery (bypasses our AddArmor method)
        /// </summary>
        private bool AddArmorDirect(int armorId)
        {
            try
            {
                var addArmorMethod = _backPackManagerType?.GetMethod("AddArmor", new[] { typeof(int) });
                if (addArmorMethod != null)
                {
                    var result = addArmorMethod.Invoke(_backPackInstance, new object[] { armorId });
                    return result != null;
                }
                return false;
            }
            catch
            {
                return false;
            }
        }
        
        /// <summary>
        /// Direct reflection-based AddHeadwear for discovery (bypasses our AddHeadwear method)
        /// </summary>
        private bool AddHeadwearDirect(int headwearId)
        {
            try
            {
                var addHeadwearMethod = _backPackManagerType?.GetMethod("AddHeadwear", new[] { typeof(int) });
                if (addHeadwearMethod != null)
                {
                    var result = addHeadwearMethod.Invoke(_backPackInstance, new object[] { headwearId });
                    return result != null;
                }
                return false;
            }
            catch
            {
                return false;
            }
        }
        
        /// <summary>
        /// Smart unlock with duplicate checking - scans range and only adds new items
        /// </summary>
        private UnlockResult SmartUnlockRange(int startId, int endId, string getListMethodName, Func<int, bool> addItemFunc, string itemType)
        {
            try
            {
                // Get existing items to avoid duplicates
                var getListMethod = _backPackManagerType?.GetMethod(getListMethodName);
                var existingItems = getListMethod?.Invoke(_backPackInstance, null) as System.Collections.IList;
                
                var existingIds = new HashSet<int>();
                if (existingItems != null)
                {
                    MelonLogger.Msg($"Player currently has {existingItems.Count} {itemType}");
                    
                    // Extract IDs from existing items
                    foreach (var item in existingItems)
                    {
                        try
                        {
                            var idProp = item.GetType().GetProperty("DefineID") ?? item.GetType().GetProperty("ID");
                            if (idProp != null && idProp.GetValue(item) is int id)
                            {
                                existingIds.Add(id);
                            }
                        }
                        catch { /* Skip items we can't read */ }
                    }
                }
                
                int addedCount = 0;
                int skippedCount = 0;
                
                // Test range-based discovery but only add new items
                for (int id = startId; id <= endId; id++)
                {
                    try
                    {
                        if (!existingIds.Contains(id))
                        {
                            if (addItemFunc(id))
                            {
                                addedCount++;
                            }
                        }
                        else
                        {
                            skippedCount++;
                        }
                    }
                    catch (Exception ex)
                    {
                        MelonLogger.Warning($"Failed to process {itemType} ID {id}: {ex.Message}");
                    }
                }
                
                bool success = addedCount > 0;
                return new UnlockResult(success, addedCount, $"Added {addedCount}, skipped {skippedCount} existing {itemType}");
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error in smart unlock: {ex.Message}");
                return new UnlockResult(false, 0, "Smart unlock failed");
            }
        }
        
        #endregion
        
        /// <summary>
        /// Try to find and cache BackPackManager reference (like caching heroController)
        /// Call this from OnUpdate until it succeeds
        /// </summary>
        public void TryFindBackPackManager()
        {
            if (_backPackInstance != null) return; // Already found
            
            try
            {
                // Find BackPackManager type
                var targetAssemblies = new[] { "Il2CppSenseGame.Logic", "SenseGame.Logic", "Assembly-CSharp", "Il2Cpp" };
                
                foreach (var assemblyName in targetAssemblies)
                {
                    try
                    {
                        var assembly = System.AppDomain.CurrentDomain.GetAssemblies()
                            .FirstOrDefault(a => a.GetName().Name == assemblyName);
                            
                        if (assembly != null)
                        {
                            var candidateType = assembly.GetType("Il2Cpp.BackPackManager") ?? 
                                              assembly.GetType("BackPackManager") ??
                                              assembly.GetType("SenseGame.Logic.BackPackManager");
                            
                            if (candidateType != null)
                            {
                                _backPackManagerType = candidateType;
                                break;
                            }
                        }
                    }
                    catch { }
                }
                
                if (_backPackManagerType == null) return; // Not ready yet
                
                // Get Instance
                var instanceProperty = _backPackManagerType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
                if (instanceProperty == null) return; // Not ready yet
                
                _backPackInstance = instanceProperty.GetValue(null);
                if (_backPackInstance != null)
                {
                    MelonLogger.Msg("BackPackManager found! Item/Armor controls active.");
                }
            }
            catch (Exception)
            {
                // Silently fail - we'll try again next frame
                // MelonLogger.Error($"Error finding BackPackManager: {ex.Message}");
            }
        }
        
        /// <summary>
        /// Ensure items are discovered with scene load refresh detection
        /// Refreshes on scene change or ItemDic count change - DISCOVERY ONLY!
        /// </summary>
        public void EnsureItemsDiscovered()
        {
            if (_backPackInstance == null) return; // Not ready yet
            
            // Check if we need to refresh (scene change or new items discovered)
            bool needsRefresh = false;
            
            try
            {
                // Get current scene name for comparison
                var currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                if (currentScene != _lastSceneName)
                {
                    needsRefresh = true;
                    _lastSceneName = currentScene;
                    MelonLogger.Msg($"🔄 Scene changed to '{currentScene}' - refreshing item discovery");
                }
                
                // Check if ItemDic count changed (new items discovered)
                var itemDicProperty = _backPackManagerType!.GetProperty("ItemDic", BindingFlags.Public | BindingFlags.Instance);
                if (itemDicProperty != null)
                {
                    var itemDic = itemDicProperty.GetValue(_backPackInstance);
                    if (itemDic != null)
                    {
                        var dicType = itemDic.GetType();
                        var countProperty = dicType.GetProperty("Count");
                        if (countProperty != null)
                        {
                            var currentCount = (int)countProperty.GetValue(itemDic);
                            if (currentCount != _lastItemDicCount)
                            {
                                needsRefresh = true;
                                _lastItemDicCount = currentCount;
                                MelonLogger.Msg($"🔄 ItemDic count changed to {currentCount} - refreshing item discovery");
                            }
                        }
                    }
                }
                
                // Only refresh if needed
                if (!needsRefresh && _discoveredItems != null) return; // Already discovered and up-to-date
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"Error checking refresh conditions: {ex.Message}");
                // Fall through to refresh anyway
            }
            
            try
            {
                _discoveredItems = new List<(int id, string name)>();
                
                var itemDicProperty = _backPackManagerType!.GetProperty("ItemDic", BindingFlags.Public | BindingFlags.Instance);
                if (itemDicProperty != null)
                {
                    var itemDic = itemDicProperty.GetValue(_backPackInstance);
                    if (itemDic != null)
                    {
                        // Use the same logic as F1 discovery that works
                        var dicType = itemDic.GetType();
                        var getEnumeratorMethod = dicType.GetMethod("GetEnumerator", Type.EmptyTypes);
                        if (getEnumeratorMethod != null)
                        {
                            var enumerator = getEnumeratorMethod.Invoke(itemDic, null);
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
                                            var kvpType = current.GetType();
                                            var keyProp = kvpType.GetProperty("Key");
                                            var valueProp = kvpType.GetProperty("Value");
                                            
                                            if (keyProp != null && valueProp != null)
                                            {
                                                var itemId = keyProp.GetValue(current);
                                                var itemInfo = valueProp.GetValue(current);
                                                
                                                if (itemInfo != null)
                                                {
                                                    // Extract item name safely
                                                    var itemInfoType = itemInfo.GetType();
                                                    var nameProp = itemInfoType.GetProperty("Name") ?? 
                                                                  itemInfoType.GetProperty("name") ?? 
                                                                  itemInfoType.GetProperty("ItemName");
                                                    
                                                    var itemName = nameProp?.GetValue(itemInfo)?.ToString() ?? "Unknown";
                                                    _discoveredItems.Add(((int)itemId, itemName));
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
                
                MelonLogger.Msg($"✅ Auto-discovered {_discoveredItems.Count} items for dropdown");
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error discovering items: {ex.Message}");
                _discoveredItems = null; // Reset so we can try again
            }
        }
        
        /// <summary>
        /// Discover armor using working range-based approach (like the original F9 method)
        /// Tests armor IDs 1-100 to find valid ones - this was the working approach!
        /// </summary>
        public void EnsureArmorDiscovered()
        {
            if (_discoveredArmor != null) return; // Already discovered
            if (_backPackInstance == null) return; // Not ready yet
            
            try
            {
                _discoveredArmor = new List<(int id, string name)>();
                
                MelonLogger.Msg("Discovering armor using range-based approach (1-100)...");
                
                // Get AddArmor method for testing
                var addArmorMethod = _backPackManagerType!.GetMethod("AddArmor", new[] { typeof(int) });
                if (addArmorMethod == null)
                {
                    MelonLogger.Error("AddArmor method not found for armor discovery");
                    return;
                }
                
                // Try to find a way to check armor existence without adding
                // First try to use ArmorDic for discovery (read-only)
                var armorDicProperty = _backPackManagerType!.GetProperty("ArmorDic", BindingFlags.Public | BindingFlags.Instance);
                if (armorDicProperty != null)
                {
                    var armorDic = armorDicProperty.GetValue(_backPackInstance);
                    if (armorDic != null)
                    {
                        MelonLogger.Msg("Using ArmorDic for discovery (no adding)");
                        ExtractArmorFromDictionary(armorDic, _discoveredArmor);
                        MelonLogger.Msg($"✓ Discovered {_discoveredArmor.Count} armor pieces from ArmorDic");
                        return; // Success with dictionary approach
                    }
                }
                
                // Fallback: Range-based discovery (will add armor during discovery)
                MelonLogger.Warning("ArmorDic not available - using range scan (will add armor during discovery)");
                for (int armorId = 1; armorId <= 100; armorId++)
                {
                    try
                    {
                        // Test if this armor ID exists by calling AddArmor (unfortunately adds to inventory)
                        var result = addArmorMethod.Invoke(_backPackInstance, new object[] { armorId });
                        
                        if (result != null)
                        {
                            // Extract name from the ArmorInfo result
                            var name = ExtractArmorName(result);
                            _discoveredArmor.Add((armorId, name));
                            MelonLogger.Msg($"✓ Found armor ID {armorId}: {name}");
                        }
                    }
                    catch (Exception)
                    {
                        // This armor ID doesn't exist, continue
                    }
                }
                
                MelonLogger.Msg($"✓ Discovered {_discoveredArmor.Count} armor pieces using range scan");
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error discovering armor: {ex.Message}");
                _discoveredArmor = null; // Reset so we can try again
            }
        }
        
        /// <summary>
        /// Get all discovered items (like getting player data in Silksong)
        /// </summary>
        public IReadOnlyList<(int id, string name)> GetItems()
        {
            EnsureItemsDiscovered();
            return (_discoveredItems ?? new List<(int id, string name)>()).AsReadOnly();
        }
        
        /// <summary>
        /// Get all discovered armor
        /// </summary>
        public IReadOnlyList<(int id, string name)> GetArmor()
        {
            EnsureArmorDiscovered();
            return (_discoveredArmor ?? new List<(int id, string name)>()).AsReadOnly();
        }
        
        /// <summary>
        /// Add a specific item with quantity
        /// </summary>
        public bool AddItem(int itemId, int quantity = 999, string? itemName = null, bool suppressLogging = false)
        {
            if (_backPackInstance == null || _backPackManagerType == null)
            {
                MelonLogger.Error("❌ BackPackManager not available yet");
                return false;
            }
            
            try
            {
                // Find PickUpItemInfo nested type
                var pickUpItemInfoType = _backPackManagerType.GetNestedType("PickUpItemInfo");
                if (pickUpItemInfoType == null)
                {
                    MelonLogger.Error("❌ PickUpItemInfo nested type not found");
                    return false;
                }
                
                // Create PickUpItemInfo instance
                var constructor = pickUpItemInfoType.GetConstructor(new System.Type[] { typeof(int), typeof(int) });
                if (constructor == null)
                {
                    MelonLogger.Error("❌ PickUpItemInfo constructor not found");
                    return false;
                }
                
                var pickUpItem = constructor.Invoke(new object[] { itemId, quantity });
                
                // Call AddItem method
                var addItemMethod = _backPackManagerType.GetMethod("AddItem", new System.Type[] { pickUpItemInfoType });
                if (addItemMethod == null)
                {
                    MelonLogger.Error("❌ AddItem method not found");
                    return false;
                }
                
                addItemMethod.Invoke(_backPackInstance, new object[] { pickUpItem });
                
                // Log with item name if provided, otherwise use ID (unless suppressed)
                if (!suppressLogging)
                {
                var displayName = itemName ?? $"item ID {itemId}";
                MelonLogger.Msg($"✓ Added {quantity}x {displayName} to inventory");
                }
                return true;
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error adding item {itemId}: {ex.Message}");
                return false;
            }
        }
        
        /// <summary>
        /// Add headwear to player inventory
        /// </summary>
        public bool AddHeadwear(int headwearId, string displayName = "")
        {
            if (_backPackInstance == null)
            {
                MelonLogger.Error("BackPackManager not available for AddHeadwear");
                return false;
            }
            
            try
            {
                displayName = string.IsNullOrEmpty(displayName) ? $"Headwear ID {headwearId}" : displayName;
                
                var addHeadwearMethod = _backPackManagerType!.GetMethod("AddHeadwear", new[] { typeof(int) });
                if (addHeadwearMethod == null)
                {
                    MelonLogger.Error("AddHeadwear method not found");
                    return false;
                }
                
                var result = addHeadwearMethod.Invoke(_backPackInstance, new object[] { headwearId });
                
                if (result != null)
                {
                    try
                    {
                        MelonLogger.Msg($"✓ Added {displayName} to inventory (returned: {result})");
                    }
                    catch
                    {
                        MelonLogger.Msg($"✓ Added {displayName} to inventory (returned: {result.GetType().Name})");
                    }
                    return true;
                }
                else
                {
                    MelonLogger.Msg($"⚠️ AddHeadwear returned null for {displayName} - may not exist");
                    return false;
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error adding headwear {headwearId}: {ex.Message}");
                return false;
            }
        }
        
        /// <summary>
        /// Add weapon to player inventory with associated skill
        /// </summary>
        public bool AddWeapon(int weaponId, string displayName = "")
        {
            if (_backPackInstance == null)
            {
                MelonLogger.Error("BackPackManager not available for AddWeapon");
                return false;
            }
            
            try
            {
                displayName = string.IsNullOrEmpty(displayName) ? $"Weapon ID {weaponId}" : displayName;
                
                var addWeaponMethod = _backPackManagerType!.GetMethod("AddWeaponWithSkill", new[] { typeof(int) });
                if (addWeaponMethod == null)
                {
                    MelonLogger.Error("AddWeaponWithSkill method not found");
                    return false;
                }
                
                var result = addWeaponMethod.Invoke(_backPackInstance, new object[] { weaponId });
                
                if (result != null)
                {
                    try
                    {
                        MelonLogger.Msg($"⚔️ Added {displayName} to inventory (returned: {result})");
                    }
                    catch
                    {
                        MelonLogger.Msg($"⚔️ Added {displayName} to inventory (returned: {result.GetType().Name})");
                    }
                    return true;
                }
                else
                {
                    MelonLogger.Msg($"⚠️ AddWeaponWithSkill returned null for {displayName} - may not exist");
                    return false;
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error adding weapon {weaponId}: {ex.Message}");
                return false;
            }
        }
        
        /// <summary>
        /// Add magic spell to player inventory
        /// </summary>
        public bool AddMagic(int magicId, string displayName = "")
        {
            if (_backPackInstance == null)
            {
                MelonLogger.Error("BackPackManager not available for AddMagic");
                return false;
            }
            
            try
            {
                displayName = string.IsNullOrEmpty(displayName) ? $"Magic ID {magicId}" : displayName;
                
                var addMagicMethod = _backPackManagerType!.GetMethod("AddMagic", new[] { typeof(int) });
                if (addMagicMethod == null)
                {
                    MelonLogger.Error("AddMagic method not found");
                    return false;
                }
                
                var result = addMagicMethod.Invoke(_backPackInstance, new object[] { magicId });
                
                if (result != null)
                {
                    try
                    {
                        MelonLogger.Msg($"🪄 Added {displayName} to inventory (returned: {result})");
                    }
                    catch
                    {
                        MelonLogger.Msg($"🪄 Added {displayName} to inventory (returned: {result.GetType().Name})");
                    }
                    return true;
                }
                else
                {
                    MelonLogger.Msg($"⚠️ AddMagic returned null for {displayName} - may not exist");
                    return false;
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error adding magic {magicId}: {ex.Message}");
                return false;
            }
        }
        
        /// <summary>
        /// Add accessories to player inventory
        /// </summary>
        public bool AddAccessories(int accessoryId, string displayName = "")
        {
            if (_backPackInstance == null)
            {
                MelonLogger.Error("BackPackManager not available for AddAccessories");
                return false;
            }
            
            try
            {
                displayName = string.IsNullOrEmpty(displayName) ? $"Accessory ID {accessoryId}" : displayName;
                
                var addAccessoriesMethod = _backPackManagerType!.GetMethod("AddAccessories", new[] { typeof(int) });
                if (addAccessoriesMethod == null)
                {
                    MelonLogger.Error("AddAccessories method not found");
                    return false;
                }
                
                var result = addAccessoriesMethod.Invoke(_backPackInstance, new object[] { accessoryId });
                
                if (result != null)
                {
                    try
                    {
                        MelonLogger.Msg($"💍 Added {displayName} to inventory (returned: {result})");
                    }
                    catch
                    {
                        MelonLogger.Msg($"💍 Added {displayName} to inventory (returned: {result.GetType().Name})");
                    }
                    return true;
                }
                else
                {
                    MelonLogger.Msg($"⚠️ AddAccessories returned null for {displayName} - may not exist");
                    return false;
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error adding accessory {accessoryId}: {ex.Message}");
                return false;
            }
        }
        
        /// <summary>
        /// Add a specific armor piece
        /// </summary>
        public bool AddArmor(int armorId, string? armorName = null)
        {
            if (_backPackInstance == null || _backPackManagerType == null)
            {
                MelonLogger.Error("❌ BackPackManager not available yet");
                return false;
            }
            
            try
            {
                var addArmorMethod = _backPackManagerType.GetMethod("AddArmor", new System.Type[] { typeof(int) });
                if (addArmorMethod == null)
                {
                    MelonLogger.Error("❌ AddArmor method not found");
                    return false;
                }
                
                // Call AddArmor and check the result
                MelonLogger.Msg($"[AddArmor] Calling AddArmor with ID: {armorId}");
                var result = addArmorMethod.Invoke(_backPackInstance, new object[] { armorId });
                
                // Log with armor name if provided, otherwise use ID
                var displayName = armorName ?? $"armor ID {armorId}";
                
                if (result != null)
                {
                    // Try to extract the ID from the returned ArmorInfo to verify
                    try
                    {
                        var returnedIdProp = result.GetType().GetProperty("ID") ?? result.GetType().GetProperty("Id");
                        var returnedId = returnedIdProp?.GetValue(result);
                        MelonLogger.Msg($"✓ Added {displayName} to inventory (returned: {result.GetType().Name}, ID: {returnedId})");
                    }
                    catch
                    {
                        MelonLogger.Msg($"✓ Added {displayName} to inventory (returned: {result.GetType().Name})");
                    }
                    return true;
                }
                else
                {
                    MelonLogger.Msg($"⚠️ AddArmor returned null for {displayName} - may not exist or already equipped");
                    return false;
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error adding armor {armorId}: {ex.Message}");
                return false;
            }
        }
        
        
        #region Private Implementation
        
        private void ExtractItemsFromDictionary(object itemDic, List<(int id, string name)> items)
        {
            try
            {
                var dicType = itemDic.GetType();
                var getEnumeratorMethod = dicType.GetMethod("GetEnumerator", Type.EmptyTypes);
                
                if (getEnumeratorMethod != null)
                {
                    var enumerator = getEnumeratorMethod.Invoke(itemDic, null);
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
                                    var kvpType = current.GetType();
                                    var keyProp = kvpType.GetProperty("Key");
                                    var valueProp = kvpType.GetProperty("Value");
                                    
                                    if (keyProp != null && valueProp != null)
                                    {
                                        var id = keyProp.GetValue(current);
                                        var itemInfo = valueProp.GetValue(current);
                                        
                                        if (itemInfo != null)
                                        {
                                            var name = ExtractItemName(itemInfo);
                                            items.Add(((int)id, name));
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
                MelonLogger.Error($"Error extracting items from dictionary: {ex.Message}");
            }
        }
        
        private void ExtractArmorFromList(object armorInfoList, List<(int id, string name)> armor)
        {
            try
            {
                MelonLogger.Msg("Extracting armor from ArmorInfoList...");
                
                // Get the List<int> enumerator
                var getEnumeratorMethod = armorInfoList.GetType().GetMethod("GetEnumerator");
                if (getEnumeratorMethod != null)
                {
                    var enumerator = getEnumeratorMethod.Invoke(armorInfoList, null);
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
                                    var armorId = (int)current;
                                    // For now, just use ID as name - we could look up names later
                                    armor.Add((armorId, $"Armor ID {armorId}"));
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error extracting armor from list: {ex.Message}");
            }
        }
        
        private void ExtractArmorFromDictionary(object armorDic, List<(int id, string name)> armor)
        {
            try
            {
                var dicType = armorDic.GetType();
                var getEnumeratorMethod = dicType.GetMethod("GetEnumerator", Type.EmptyTypes);
                
                if (getEnumeratorMethod != null)
                {
                    var enumerator = getEnumeratorMethod.Invoke(armorDic, null);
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
                                    var kvpType = current.GetType();
                                    var keyProp = kvpType.GetProperty("Key");
                                    var valueProp = kvpType.GetProperty("Value");
                                    
                                    if (keyProp != null && valueProp != null)
                                    {
                                        var id = keyProp.GetValue(current);
                                        var armorInfo = valueProp.GetValue(current);
                                        
                                        if (armorInfo != null)
                                        {
                                            var armorId = (int)id;
                                            var name = ExtractArmorName(armorInfo);
                                            
                                            // Check for duplicates (debugging)
                                            if (armor.Any(a => a.id == armorId))
                                            {
                                                MelonLogger.Msg($"[BackPackService] Duplicate armor ID found: {armorId} - {name}");
                                            }
                                            else
                                            {
                                                armor.Add((armorId, name));
                                            }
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
                MelonLogger.Error($"Error extracting armor from dictionary: {ex.Message}");
            }
        }
        
        private string ExtractItemName(object itemInfo)
        {
            try
            {
                var itemType = itemInfo.GetType();
                var nameProps = new[] { "Name", "ItemName", "name" };
                
                foreach (var propName in nameProps)
                {
                    try
                    {
                        var prop = itemType.GetProperty(propName);
                        if (prop != null)
                        {
                            var value = prop.GetValue(itemInfo);
                            if (value != null)
                            {
                                return value.ToString().Replace(":", "").Replace("\n", " ").Replace("\r", "");
                            }
                        }
                    }
                    catch { }
                }
                
                return "Unknown";
            }
            catch
            {
                return "Unknown";
            }
        }
        
        private string ExtractArmorName(object armorInfo)
        {
            try
            {
                var armorType = armorInfo.GetType();
                var nameProps = new[] { "Name", "name", "ItemName" };
                
                foreach (var propName in nameProps)
                {
                    try
                    {
                        var prop = armorType.GetProperty(propName);
                        if (prop != null)
                        {
                            var value = prop.GetValue(armorInfo);
                            if (value != null)
                            {
                                return value.ToString().Replace(":", "").Replace("\n", " ").Replace("\r", "");
                            }
                        }
                    }
                    catch { }
                }
                
                return $"Armor_{armorInfo.GetType().Name}";
            }
            catch
            {
                return "Unknown Armor";
            }
        }
        
        /// <summary>
        /// Smart armor unlock - only adds armor that's not already in the player's inventory
        /// Uses GetArmorList() to check existing armor and prevent duplicates
        /// </summary>
        public void UnlockAllArmor()
        {
            ExecuteUnlockOperation("Unlock All Armor (Smart Discovery)", () =>
            {
                var result = SmartUnlockRange(1, 200, "GetArmorList", AddArmorDirect, "armor");
                
                // Clear discovery cache so it gets refreshed on next access
                _discoveredArmor = null;
                
                // Get final count
                var getArmorListMethod = _backPackManagerType?.GetMethod("GetArmorList");
                var finalArmorList = getArmorListMethod?.Invoke(_backPackInstance, null) as System.Collections.IList;
                MelonLogger.Msg($"📋 Total armor in inventory: {finalArmorList?.Count ?? 0}");
                
                return result;
            });
        }
        
        /// <summary>
        /// Unlock all normal quality headwear (26 pieces)
        /// Based on discovered pattern: IDs 1-26 (including White Sparrow's Mask DLC)
        /// </summary>
        public void UnlockAllNormalHeadwear()
        {
            ExecuteUnlockOperation("Unlock All Normal Headwear", () =>
                UnlockItemRange(1, 26, AddHeadwearWrapper, "normal headwear")
            );
        }
        
        /// <summary>
        /// Unlock all enhanced quality headwear (24 pieces) 
        /// Based on discovered pattern: IDs 101-124 (enhanced versions of 1-24)
        /// </summary>
        public void UnlockAllEnhancedHeadwear()
        {
            ExecuteUnlockOperation("Unlock All Enhanced Headwear", () =>
                UnlockItemRange(101, 124, AddHeadwearWrapper, "enhanced headwear")
            );
        }

        /// <summary>
        /// Smart headwear unlock - only adds headwear that's not already in the player's inventory
        /// Uses GetHeadwearList() to check existing headwear and prevent duplicates
        /// </summary>
        public void UnlockAllHeadwear()
        {
            ExecuteUnlockOperation("Unlock All Headwear (Smart Discovery)", () =>
            {
                var result = SmartUnlockRange(1, 300, "GetHeadwearList", AddHeadwearDirect, "headwear");
            
                // Get final count
                var getHeadwearListMethod = _backPackManagerType?.GetMethod("GetHeadwearList");
                var finalHeadwearList = getHeadwearListMethod?.Invoke(_backPackInstance, null) as System.Collections.IList;
                MelonLogger.Msg($"🎩 Total headwear in inventory: {finalHeadwearList?.Count ?? 0}");
                
                return result;
            });
        }
        
        
        /// <summary>
        /// Smart magic unlock - only adds magic spells that aren't already in the player's inventory
        /// Uses GetMagicList() to check existing magic and prevent duplicates
        /// </summary>
        public void UnlockAllMagic()
        {
            ExecuteUnlockOperation("Unlock All Magic (Smart Discovery)", () =>
            {
                var result = SmartUnlockRange(1, 300, "GetMagicList", AddMagicDirect, "magic");
            
                // Get final count
                var getMagicListMethod = _backPackManagerType?.GetMethod("GetMagicList");
                var finalMagicList = getMagicListMethod?.Invoke(_backPackInstance, null) as System.Collections.IList;
                MelonLogger.Msg($"🪄 Total magic in inventory: {finalMagicList?.Count ?? 0}");
                
                return result;
            });
        }
        
        /// <summary>
        /// Smart accessories unlock - only adds accessories that aren't already in the player's inventory
        /// Uses GetAccessoriesList() to check existing accessories and prevent duplicates
        /// </summary>
        public void UnlockAllAccessories()
        {
            ExecuteUnlockOperation("Unlock All Accessories (Smart Discovery)", () =>
            {
                var result = SmartUnlockRange(1, 200, "GetAccessoriesList", AddAccessoriesDirect, "accessories");
            
                // Get final count
                var getAccessoriesListMethod = _backPackManagerType?.GetMethod("GetAccessoriesList");
                var finalAccessoriesList = getAccessoriesListMethod?.Invoke(_backPackInstance, null) as System.Collections.IList;
                MelonLogger.Msg($"💍 Total accessories in inventory: {finalAccessoriesList?.Count ?? 0}");
                
                return result;
            });
        }
        
        #endregion
        
        #region Debug Methods
        
        /// <summary>
        /// Discover weapon patterns using range-based approach like armor/headwear discovery
        /// Tests weapon IDs 1-200 to find Normal/Enhanced/Secret patterns
        /// </summary>
        public void UnlockAllWeapons()
        {
            ExecuteUnlockOperation("Unlock All Weapons (Range Discovery)", () =>
                UnlockItemRange(1, 500, AddWeaponDirect, "weapons")
            );
        }

        // OLD METHOD REPLACED - keeping for reference if needed
        /*
        public void UnlockAllWeapons_OLD()
        {
            if (_backPackInstance == null)
            {
                MelonLogger.Error("BackPackManager not available for UnlockAllWeapons");
                return;
            }
            
            try
            {
                MelonLogger.Msg("=== UNLOCKING ALL WEAPONS (1-500 RANGE) ===");
                
                var addWeaponMethod = _backPackManagerType?.GetMethod("AddWeaponWithSkill", new[] { typeof(int) });
                if (addWeaponMethod == null)
                {
                    MelonLogger.Error("AddWeaponWithSkill method not found");
                    return;
                }
                
                int successCount = 0;
                
                for (int weaponId = 1; weaponId <= 500; weaponId++)
                {
                    try
                    {
                        var result = addWeaponMethod.Invoke(_backPackInstance, new object[] { weaponId });
                        if (result != null)
                        {
                            successCount++;
                            // Extract weapon name for logging
                            try
                            {
                                var resultType = result.GetType();
                                var nameProp = resultType.GetProperty("Name") ?? 
                                              resultType.GetProperty("name") ?? 
                                              resultType.GetProperty("ItemName");
                                var name = nameProp?.GetValue(result) ?? "Unknown";
                                
                                MelonLogger.Msg($"✅ Unlocked weapon: {name} (ID: {weaponId})");
                            }
                            catch
                            {
                                MelonLogger.Msg($"✅ Unlocked weapon ID: {weaponId}");
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        // Silently continue for failed attempts
                    }
                }
                
                MelonLogger.Msg($"=== ALL WEAPONS UNLOCK COMPLETE ===");
                MelonLogger.Msg($"⚔️ Successfully unlocked {successCount} weapons from range 1-500");
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error in UnlockAllWeapons: {ex.Message}");
            }
        }
        */

        public void UnlockAllMaxLevelMagic()
        {
                // All 18 magic spells from wiki discovery
                int[] magicSpellIds = {
                    1,   // Railgun
                    2,   // Partial Reconstruction
                    3,   // Lightning Tornado
                    4,   // Spears of Punishment
                    5,   // Lightning Bolt
                    6,   // Terra Inferno
                    7,   // Lightning Hammer
                    8,   // Flame Jet
                    9,   // Scales Blast
                    10,  // Lightning Cluster
                    11,  // Ethereal Orb
                    12,  // Ethereal Beam
                    13,  // Minimum Pain
                    14,  // Trailblazer's Oath
                    15,  // Ignition
                    16,  // Electrification
                    17,  // Missile Barrage
                    18   // EX Railgun
                };
                
            ExecuteUnlockOperation("Unlock All Magic Spells", () =>
                UnlockSpecificItems(magicSpellIds, AddMagic, "magic spells")
            );
        }

        public void UnlockAllNucleus()
        {
                // All 13 nucleus items from comprehensive discovery (11 tradeable + 2 non-tradeable)
                int[] nucleusIds = {
                    1,   // Standard Nucleus (non-tradeable)
                    2,   // Void Nucleus
                    3,   // Elite Necro's Nucleus
                    4,   // Cleansing Knight's Nucleus
                    5,   // Clergy's Nucleus
                    6,   // Persephone's Nucleus
                    7,   // Elite Necro's Fusion Nucleus
                    8,   // Mutant Clergy's Nucleus
                    9,   // Divine Vessel's Nucleus
                    10,  // Guardian's Nucleus
                    11,  // Mutant Blader Nucleus
                    12,  // Nucleus on the Child's Tiara
                    13   // Turbid Nucleus (non-tradeable)
                };
                
            ExecuteUnlockOperation("Unlock All Nucleus Items", () =>
                UnlockSpecificItems(nucleusIds, AddAccessories, "nucleus items")
            );
        }

        public void UnlockAllDiscoveredItems()
        {
            if (_backPackInstance == null)
            {
                MelonLogger.Error("BackPackManager not available for unlocking items");
                return;
            }
            
            try
            {
                MelonLogger.Msg("=== UNLOCKING ALL DISCOVERED ITEMS ===");
                MelonLogger.Msg("📦 Adding 1x each of all 51 discovered items to trigger dropdown refresh...");
                
                // Hardcoded list of all 51 discovered items (reliable fallback)
                var allDiscoveredItems = new Dictionary<int, string>
                {
                    {1, "Life Dew"}, {2, "Mud Ball"}, {3, "Salted Mud Ball"}, {4, "Eucharist"}, {5, "Stone"},
                    {6, "Mini Bomb"}, {7, "Portable Electrification"}, {8, "Pure Crystal"}, {9, "Magnetic Surge"}, {10, "Stabilizer"},
                    {11, "Devitalized Fetus"}, {12, "Disordered Fetus"}, {13, "Portable Ignition"}, {14, "Antidote"}, {15, "Envenomed Needle"},
                    {16, "Phosphorous Dart"}, {17, "Sacred Blood Crystal"}, {18, "Shriek Core"}, {19, "Portable Lightning Bolt"}, {20, "Portable Lightning Orb"},
                    {25, "Broken Branch"}, {26, "Ore Bell"},
                    {101, "Luminous Carbon"}, {102, "Luminous Diamond"}, {103, "Luminous Silica"}, {105, "Tiny Resonance"}, {106, "Contemporary Resonance"}, {108, "Adaptive Fragment"},
                    {1001, "Crystallized Remains"}, {1002, "Mechanical Part"}, {1003, "Crystallized Disc"}, {1004, "Noise Tape"}, {1005, "Salt Brick"},
                    {1006, "Tape Player"}, {1007, "Shepherd's Tag"}, {1010, "Crystallized Bone"}, {1038, "Firebearer's Codex, Part I"}, {1040, "Firebearer's Codex, Part III"},
                    {2001, "Standard Spell Frame"}, {2002, "Counter Field"}, {2003, "Shield"}, {2004, "Thunder Step"}, {2005, "Piercing Claw"},
                    {2010, "Seal Needle"}, {2013, "Ancient Map"}, {2029, "Old Notepad"}, {2100, "Soil: Flooded Street"},
                    {2602, "Arboretum Key"}, {2603, "Cemetery Key"}, {2604, "Hideout Key"}, {2608, "Inspector's Emblem"}
                };
                
                int successCount = 0;
                int failCount = 0;
                
                foreach (var item in allDiscoveredItems)
                {
                    try
                    {
                        // Add 1 of each item to trigger discovery
                        bool success = AddItem(item.Key, 1, item.Value);
                        if (success)
                        {
                            successCount++;
                            MelonLogger.Msg($"✅ Added 1x {item.Value} (ID:{item.Key})");
                        }
                        else
                        {
                            failCount++;
                            MelonLogger.Warning($"❌ Failed to add {item.Value} (ID:{item.Key})");
                        }
                    }
                    catch (Exception ex)
                    {
                        failCount++;
                        MelonLogger.Error($"❌ Error adding {item.Value} (ID:{item.Key}): {ex.Message}");
                    }
                }
                
                MelonLogger.Msg($"=== ITEM UNLOCK COMPLETE ===");
                MelonLogger.Msg($"✅ Successfully added {successCount} items");
                if (failCount > 0)
                {
                    MelonLogger.Msg($"❌ Failed to add {failCount} items");
                }
                MelonLogger.Msg($"🔄 This should refresh your dropdown with all available items!");
                MelonLogger.Msg($"📋 Check your inventory - it now contains samples of all discovered items");
                
                // Force refresh of discovered items to update dropdown
                _discoveredItems = null;
                _lastItemDicCount = -1; // Force refresh on next access
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error in UnlockAllDiscoveredItems: {ex.Message}");
            }
        }


        public void DiscoverSkillsLogOnly()
        {
            if (_backPackInstance == null)
            {
                MelonLogger.Error("BackPackManager not available for skill discovery");
                return;
            }
            
            try
            {
                MelonLogger.Msg("=== SKILL DISCOVERY (LOGGING ONLY) ===");
                MelonLogger.Msg("🔍 Discovering skill IDs and names WITHOUT adding to inventory...");
                
                // Use the SkillDic to get skill names safely
                var skillDicProperty = _backPackManagerType!.GetProperty("SkillDic", BindingFlags.Public | BindingFlags.Instance);
                if (skillDicProperty == null)
                {
                    MelonLogger.Error("SkillDic property not found");
                    return;
                }
                
                var skillDic = skillDicProperty.GetValue(_backPackInstance);
                if (skillDic == null)
                {
                    MelonLogger.Warning("SkillDic is null - might be empty early in game");
                    return;
                }
                
                MelonLogger.Msg($"✅ Found SkillDic with type: {skillDic.GetType().FullName}");
                
                // Try to get dictionary count safely
                var dicType = skillDic.GetType();
                var countProperty = dicType.GetProperty("Count");
                if (countProperty != null)
                {
                    var count = countProperty.GetValue(skillDic);
                    MelonLogger.Msg($"🎯 SkillDic contains {count} skills");
                }
                
                // Now let's safely enumerate what's actually in the dictionary
                var foundSkills = new List<(int id, string name)>();
                
                try
                {
                    // Use reflection to safely enumerate the dictionary
                    var getEnumeratorMethod = dicType.GetMethod("GetEnumerator", Type.EmptyTypes);
                    if (getEnumeratorMethod != null)
                    {
                        var enumerator = getEnumeratorMethod.Invoke(skillDic, null);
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
                                        var kvpType = current.GetType();
                                        var keyProp = kvpType.GetProperty("Key");
                                        var valueProp = kvpType.GetProperty("Value");
                                        
                                        if (keyProp != null && valueProp != null)
                                        {
                                            var skillId = keyProp.GetValue(current);
                                            var skillInfo = valueProp.GetValue(current);
                                            
                                            if (skillInfo != null)
                                            {
                                                // Extract skill name safely
                                                var skillInfoType = skillInfo.GetType();
                                                var nameProp = skillInfoType.GetProperty("Name") ?? 
                                                              skillInfoType.GetProperty("name") ?? 
                                                              skillInfoType.GetProperty("SkillName");
                                                
                                                var skillName = nameProp?.GetValue(skillInfo)?.ToString() ?? "Unknown";
                                                
                                                foundSkills.Add(((int)skillId, skillName));
                                                MelonLogger.Msg($"[SKILL_DISCOVERED] ID:{skillId} -> \"{skillName}\"");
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
                    MelonLogger.Error($"Error enumerating SkillDic: {ex.Message}");
                }
                
                MelonLogger.Msg($"=== SKILL DISCOVERY COMPLETE ===");
                MelonLogger.Msg($"📋 Found {foundSkills.Count} skills in current SkillDic");
                MelonLogger.Msg($"💡 This is DISCOVERY ONLY - no skills were added");
                
                if (foundSkills.Any())
                {
                    MelonLogger.Msg("\n📋 Discovered skills by name:");
                    var skillGroups = foundSkills.GroupBy(s => s.name).OrderBy(g => g.Key);
                    foreach (var group in skillGroups)
                    {
                        var ids = string.Join(", ", group.Select(s => s.id).OrderBy(x => x));
                        MelonLogger.Msg($"   \"{group.Key}\" -> IDs: {ids}");
                    }
                }
                else
                {
                    MelonLogger.Warning("No skills found - SkillDic might be empty. Try after learning some skills in-game.");
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error in DiscoverSkillsLogOnly: {ex.Message}");
            }
        }

        public void DiscoverItemsLogOnly()
        {
            if (_backPackInstance == null)
            {
                MelonLogger.Error("BackPackManager not available for item discovery");
                return;
            }
            
            try
            {
                MelonLogger.Msg("=== ITEM DISCOVERY (LOGGING ONLY) ===");
                MelonLogger.Msg("🔍 Discovering item IDs and names WITHOUT adding to inventory...");
                
                // Use the existing ItemDic to get item names safely
                var itemDicProperty = _backPackManagerType!.GetProperty("ItemDic", BindingFlags.Public | BindingFlags.Instance);
                if (itemDicProperty == null)
                {
                    MelonLogger.Error("ItemDic property not found");
                    return;
                }
                
                var itemDic = itemDicProperty.GetValue(_backPackInstance);
                if (itemDic == null)
                {
                    MelonLogger.Warning("ItemDic is null - might be empty early in game");
                    return;
                }
                
                MelonLogger.Msg($"✅ Found ItemDic with type: {itemDic.GetType().FullName}");
                
                // Try to get dictionary count safely
                var dicType = itemDic.GetType();
                var countProperty = dicType.GetProperty("Count");
                if (countProperty != null)
                {
                    var count = countProperty.GetValue(itemDic);
                    MelonLogger.Msg($"📦 ItemDic contains {count} items");
                }
                
                // Now let's safely enumerate what's actually in the dictionary
                var foundItems = new List<(int id, string name)>();
                
                try
                {
                    // Use reflection to safely enumerate the dictionary
                    var getEnumeratorMethod = dicType.GetMethod("GetEnumerator", Type.EmptyTypes);
                    if (getEnumeratorMethod != null)
                    {
                        var enumerator = getEnumeratorMethod.Invoke(itemDic, null);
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
                                        var kvpType = current.GetType();
                                        var keyProp = kvpType.GetProperty("Key");
                                        var valueProp = kvpType.GetProperty("Value");
                                        
                                        if (keyProp != null && valueProp != null)
                                        {
                                            var itemId = keyProp.GetValue(current);
                                            var itemInfo = valueProp.GetValue(current);
                                            
                                            if (itemInfo != null)
                                            {
                                                // Extract item name safely
                                                var itemInfoType = itemInfo.GetType();
                                                var nameProp = itemInfoType.GetProperty("Name") ?? 
                                                              itemInfoType.GetProperty("name") ?? 
                                                              itemInfoType.GetProperty("ItemName");
                                                
                                                var itemName = nameProp?.GetValue(itemInfo)?.ToString() ?? "Unknown";
                                                
                                                foundItems.Add(((int)itemId, itemName));
                                                MelonLogger.Msg($"[ITEM_DISCOVERED] ID:{itemId} -> \"{itemName}\"");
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
                    MelonLogger.Error($"Error enumerating ItemDic: {ex.Message}");
                }
                
                MelonLogger.Msg($"=== ITEM DISCOVERY COMPLETE ===");
                MelonLogger.Msg($"📋 Found {foundItems.Count} items in current ItemDic");
                MelonLogger.Msg($"💡 This is DISCOVERY ONLY - no items were added to inventory");
                
                if (foundItems.Any())
                {
                    MelonLogger.Msg("\n📋 Discovered items by name:");
                    var itemGroups = foundItems.GroupBy(i => i.name).OrderBy(g => g.Key);
                    foreach (var group in itemGroups)
                    {
                        var ids = string.Join(", ", group.Select(i => i.id).OrderBy(x => x));
                        MelonLogger.Msg($"   \"{group.Key}\" -> IDs: {ids}");
                    }
                }
                else
                {
                    MelonLogger.Warning("No items found - ItemDic might be empty. Try after collecting some items in-game.");
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error in DiscoverItemsWithPickUpInfo: {ex.Message}");
            }
        }

        public void DiscoverAllMagic()
        {
            if (_backPackInstance == null)
            {
                MelonLogger.Error("BackPackManager not available for DiscoverAllMagic");
                return;
            }
            
            try
            {
                MelonLogger.Msg("=== COMPREHENSIVE MAGIC DISCOVERY ===");
                MelonLogger.Msg("🔮 Scanning magic IDs 1-500 to find ALL magic spells...");
                
                var addMagicMethod = _backPackManagerType?.GetMethod("AddMagic", new[] { typeof(int) });
                if (addMagicMethod == null)
                {
                    MelonLogger.Error("AddMagic method not found");
                    return;
                }
                
                int foundCount = 0;
                var foundMagic = new List<(int id, string name)>();
                
                for (int id = 1; id <= 500; id++)
                {
                    try
                    {
                        var result = addMagicMethod.Invoke(_backPackInstance, new object[] { id });
                        if (result != null)
                        {
                            foundCount++;
                            
                            // Extract magic name
                            try
                            {
                                var resultType = result.GetType();
                                var nameProp = resultType.GetProperty("Name") ?? 
                                              resultType.GetProperty("name") ?? 
                                              resultType.GetProperty("MagicName");
                                var name = nameProp?.GetValue(result)?.ToString() ?? "Unknown";
                                
                                foundMagic.Add((id, name));
                                MelonLogger.Msg($"[MAGIC_FOUND] ID:{id} -> \"{name}\"");
                            }
                            catch
                            {
                                foundMagic.Add((id, "Unknown"));
                                MelonLogger.Msg($"[MAGIC_FOUND] ID:{id} -> Name extraction failed");
                            }
                        }
                    }
                    catch
                    {
                        // Silently continue for invalid IDs
                    }
                }
                
                MelonLogger.Msg($"=== COMPREHENSIVE MAGIC DISCOVERY COMPLETE ===");
                MelonLogger.Msg($"🔮 Found {foundCount} total magic IDs in range 1-500");
                MelonLogger.Msg($"📋 Wiki shows 18 magic spells - let's see if we found them all!");
                
                // Group magic by name to see upgrade patterns
                var magicGroups = foundMagic.GroupBy(m => m.name).OrderBy(g => g.Key);
                foreach (var group in magicGroups)
                {
                    var ids = string.Join(", ", group.Select(m => m.id).OrderBy(x => x));
                    MelonLogger.Msg($"[MAGIC_GROUP] \"{group.Key}\" -> IDs: {ids}");
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error in DiscoverAllMagic: {ex.Message}");
            }
        }

        public void DiscoverAllWeapons()
        {
            if (_backPackInstance == null)
            {
                MelonLogger.Error("BackPackManager not available for DiscoverAllWeapons");
                return;
            }
            
            try
            {
                MelonLogger.Msg("=== COMPREHENSIVE WEAPON DISCOVERY ===");
                MelonLogger.Msg("🔍 Scanning weapon IDs 1-1000 to find ALL weapons...");
                
                var addWeaponMethod = _backPackManagerType?.GetMethod("AddWeaponWithSkill", new[] { typeof(int) });
                if (addWeaponMethod == null)
                {
                    MelonLogger.Error("AddWeaponWithSkill method not found");
                    return;
                }
                
                int foundCount = 0;
                var foundWeapons = new List<(int id, string name)>();
                
                for (int id = 1; id <= 1000; id++)
                {
                    try
                    {
                        var result = addWeaponMethod.Invoke(_backPackInstance, new object[] { id });
                        if (result != null)
                        {
                            foundCount++;
                            
                            // Extract weapon name
                            try
                            {
                                var resultType = result.GetType();
                                var nameProp = resultType.GetProperty("Name") ?? 
                                              resultType.GetProperty("name") ?? 
                                              resultType.GetProperty("ItemName");
                                var name = nameProp?.GetValue(result)?.ToString() ?? "Unknown";
                                
                                foundWeapons.Add((id, name));
                                MelonLogger.Msg($"[WEAPON_FOUND] ID:{id} -> \"{name}\"");
                            }
                            catch
                            {
                                foundWeapons.Add((id, "Unknown"));
                                MelonLogger.Msg($"[WEAPON_FOUND] ID:{id} -> Name extraction failed");
                            }
                        }
                    }
                    catch
                    {
                        // Silently continue for invalid IDs
                    }
                }
                
                MelonLogger.Msg($"=== COMPREHENSIVE WEAPON DISCOVERY COMPLETE ===");
                MelonLogger.Msg($"⚔️ Found {foundCount} total weapon IDs in range 1-1000");
                MelonLogger.Msg($"📋 Wiki shows 32 weapons - let's see if we found them all!");
                
                // Group weapons by name to see upgrade patterns
                var weaponGroups = foundWeapons.GroupBy(w => w.name).OrderBy(g => g.Key);
                foreach (var group in weaponGroups)
                {
                    var ids = string.Join(", ", group.Select(w => w.id).OrderBy(x => x));
                    MelonLogger.Msg($"[WEAPON_GROUP] \"{group.Key}\" -> IDs: {ids}");
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error in DiscoverAllWeapons: {ex.Message}");
            }
        }

        public void UnlockAllMaxLevelWeapons()
        {
                // Max level weapons (highest ID for each weapon type - ALL 32 from wiki!)
                int[] maxLevelWeaponIds = {
                    // Original 19 weapons (1-200 range)
                    11,   // Blader Longsword
                    22,   // Blader Swords  
                    33,   // Blader Greatsword
                    44,   // Red Deer
                    55,   // Rusty Pipe
                    66,   // Serrated Halberd
                    77,   // Pickaxe
                    88,   // Reapers
                    99,   // Arbiter
                    110,  // Dawnfrost
                    121,  // Stygian Touch
                    132,  // Scrap Lance
                    143,  // Steel Axes
                    154,  // Pardoner
                    165,  // Bonecrackers
                    176,  // Materialism
                    187,  // Mercy
                    198,  // Impact Drill
                    209,  // Holy Embrace (corrected - goes to 209, not 200)
                    
                    // Additional 13 weapons found in extended range (210-352)
                    220,  // Knight's Lance
                    231,  // Holy Ritual
                    242,  // Corrupted Blader Longsword
                    253,  // Corrupted Blader Swords
                    264,  // Wilted Foliage
                    275,  // Forged Steel Blade
                    286,  // Envenomed Blade
                    297,  // Opossums Sais
                    308,  // Hunter's Blades
                    319,  // Road Sign
                    330,  // Corrupted Blader Greatsword
                    341,  // Rusty Longsword
                    352   // Cast Iron Greatsword
                };
                
            ExecuteUnlockOperation("Unlock All Max Level Weapons", () =>
                UnlockSpecificItems(maxLevelWeaponIds, AddWeaponWithSkill, "max level weapons")
            );
        }
        
        #endregion

        #region Hardcoded Armor Lists (Based on Debug Output)

        /// <summary>
        /// Normal Quality Armor - Standard game progression armor (19 pieces)
        /// Based on F1 debug output from ArmorDic - matches official wiki
        /// Excludes secret items and deluxe-exclusive content
        /// </summary>
        public static readonly Dictionary<int, string> NormalArmorList = new Dictionary<int, string>
        {
            // UniqueId -> Name mapping for Standard progression armor
            { 0, "Ragged Clothes" },           // DefineId: 1 - Starting armor
            { 5, "Blader Armor" },             // DefineId: 3 - Standard armor
            { 6, "Enterprise Investigator" },  // DefineId: 4 - Standard armor
            { 7, "Traveler's Coat" },          // DefineId: 5 - Standard armor
            { 8, "Scavenger's Clothing" },     // DefineId: 6 - Standard armor
            { 9, "Guardian Armor" },           // DefineId: 7 - Standard armor
            { 10, "Blader Huntress Attire" },  // DefineId: 8 - Standard armor
            { 11, "The Child's Attire" },      // DefineId: 9 - Standard armor
            { 12, "Traveler's Outfit" },       // DefineId: 10 - Standard armor
            { 13, "Clergy Robe" },             // DefineId: 11 - Standard armor
            { 14, "Raincoat" },                // DefineId: 12 - Standard armor
            { 15, "Fisherman's Suit" },        // DefineId: 13 - Standard armor
            { 16, "Hunter's Armor" },          // DefineId: 14 - Standard armor
            { 17, "Listener Guild Uniform" },  // DefineId: 15 - Standard armor
            { 18, "Rabbit Set" },              // DefineId: 16 - Standard armor
            { 19, "Maid Outfit" },             // DefineId: 17 - Standard armor
            { 20, "Corrupted Blader Armor" },  // DefineId: 18 - Standard armor
            { 21, "Researcher's Robe" },       // DefineId: 19 - Standard armor
            { 22, "Patient's Clothing" }       // DefineId: 20 - Standard armor
        };

        /// <summary>
        /// Deluxe Quality Armor - Enhanced versions + Special/Secret items (20 pieces)
        /// Based on F1 debug output from ArmorDic
        /// 
        /// Includes:
        /// - Enhanced versions of standard armor (DefineId: 101-118) 
        /// - Casual Blader Suit: SECRET/UNDOCUMENTED content
        /// - White Sparrow's Coat: Digital Deluxe Edition exclusive
        /// </summary>
        public static readonly Dictionary<int, string> DeluxeArmorList = new Dictionary<int, string>
        {
            // Special/Secret Items
            { 4, "Casual Blader Suit" },        // DefineId: 2 - SECRET/UNDOCUMENTED
            { 23, "White Sparrow's Coat" },     // DefineId: 44 - DIGITAL DELUXE EXCLUSIVE
            
            // Enhanced/Premium Quality armor
            { 24, "Blader Armor" },             // DefineId: 101 (Enhanced)
            { 25, "Enterprise Investigator" },  // DefineId: 102 (Enhanced)
            { 26, "Traveler's Coat" },          // DefineId: 103 (Enhanced)
            { 27, "Scavenger's Clothing" },     // DefineId: 104 (Enhanced)
            { 28, "Guardian Armor" },           // DefineId: 105 (Enhanced)
            { 29, "Blader Huntress Attire" },   // DefineId: 106 (Enhanced)
            { 30, "The Child's Attire" },       // DefineId: 107 (Enhanced)
            { 31, "Traveler's Outfit" },        // DefineId: 108 (Enhanced)
            { 32, "Clergy Robe" },              // DefineId: 109 (Enhanced)
            { 33, "Raincoat" },                 // DefineId: 110 (Enhanced)
            { 34, "Fisherman's Suit" },         // DefineId: 111 (Enhanced)
            { 35, "Hunter's Armor" },           // DefineId: 112 (Enhanced)
            { 36, "Listener Guild Uniform" },   // DefineId: 113 (Enhanced)
            { 37, "Rabbit Set" },               // DefineId: 114 (Enhanced)
            { 38, "Maid Outfit" },              // DefineId: 115 (Enhanced)
            { 39, "Corrupted Blader Armor" },   // DefineId: 116 (Enhanced)
            { 40, "Researcher's Robe" },        // DefineId: 117 (Enhanced)
            { 41, "Patient's Clothing" }        // DefineId: 118 (Enhanced)
        };

        /// <summary>
        /// Complete armor list combining both Normal and Deluxe quality
        /// Total: 39 armor pieces (19 Normal + 20 Deluxe)
        /// </summary>
        public static readonly Dictionary<int, string> AllArmorList = new Dictionary<int, string>();

        static BackPackService()
        {
            // Combine Normal and Deluxe armor lists
            foreach (var kvp in NormalArmorList)
                AllArmorList[kvp.Key] = kvp.Value;
            
            foreach (var kvp in DeluxeArmorList)
                AllArmorList[kvp.Key] = kvp.Value;
        }

        /// <summary>
        /// Public accessor for Normal Armor list for GUI dropdowns
        /// </summary>
        public Dictionary<int, string> GetNormalArmorList() => NormalArmorList;

        /// <summary>
        /// Public accessor for Deluxe Armor list for GUI dropdowns  
        /// </summary>
        public Dictionary<int, string> GetDeluxeArmorList() => DeluxeArmorList;

        /// <summary>
        /// Public accessor for All Armor list for GUI dropdowns
        /// </summary>
        public Dictionary<int, string> GetAllArmorList() => AllArmorList;

        /// <summary>
        /// Add specific normal quality armor by UniqueId
        /// </summary>
        public void AddNormalArmor(int uniqueId)
        {
            if (NormalArmorList.ContainsKey(uniqueId))
            {
                bool success = AddArmor(uniqueId);
                MelonLogger.Msg($"Added Normal Armor: {NormalArmorList[uniqueId]} (UniqueId: {uniqueId}) - Success: {success}");
            }
            else
            {
                MelonLogger.Error($"Normal armor UniqueId {uniqueId} not found in catalog");
            }
        }

        /// <summary>
        /// Add specific deluxe quality armor by UniqueId
        /// </summary>
        public void AddDeluxeArmor(int uniqueId)
        {
            if (DeluxeArmorList.ContainsKey(uniqueId))
            {
                bool success = AddArmor(uniqueId);
                MelonLogger.Msg($"Added Deluxe Armor: {DeluxeArmorList[uniqueId]} (UniqueId: {uniqueId}) - Success: {success}");
            }
            else
            {
                MelonLogger.Error($"Deluxe armor UniqueId {uniqueId} not found in catalog");
            }
        }

        /// <summary>
        /// Unlock all normal quality armor (21 pieces)
        /// </summary>
        public void UnlockAllNormalArmor()
        {
            ExecuteUnlockOperation("Unlock All Normal Armor", () =>
                UnlockDictionaryItems(NormalArmorList, AddArmorWrapper, "normal armor")
            );
        }

        /// <summary>
        /// Unlock secret armor - specifically the Casual Blader Suit (ID:2)
        /// Hidden/undocumented content discovered through modding
        /// </summary>
        public void UnlockSecretArmor()
        {
            ExecuteUnlockOperation("Unlock Secret Armor", () =>
            {
                // Add the secret Casual Blader Suit (ID:2)
                bool success = AddArmor(2, "Casual Blader Suit");
                if (success)
                {
                    MelonLogger.Msg("🔐 SECRET UNLOCKED: Casual Blader Suit added to inventory!");
                    MelonLogger.Msg("📖 Lore: Symbol of Bladers' transformation from unstable Void form to stable human form");
                    MelonLogger.Msg("⚡ Stats: Enhanced starting gear (+20 to all defenses vs Ragged Clothes)");
                }
                return new UnlockResult(success, success ? 1 : 0, "Secret armor unlock");
            });
        }
        
        /// <summary>
        /// Unlock all deluxe quality armor using range-based approach (like successful UnlockAllArmor)
        /// Focuses on enhanced armor range (100-200) plus secrets
        /// </summary>
        public void UnlockAllDeluxeArmor()
        {
            if (_backPackInstance == null)
            {
                MelonLogger.Error("BackPackManager not available for UnlockAllDeluxeArmor");
                return;
            }

            MelonLogger.Msg("=== UNLOCKING DELUXE + SECRET ARMOR ===");
            
            try
            {
                // Get current armor to track progress
                var getArmorListMethod = _backPackManagerType?.GetMethod("GetArmorList");
                var initialArmor = getArmorListMethod?.Invoke(_backPackInstance, null) as System.Collections.IList;
                int initialCount = initialArmor?.Count ?? 0;
                
                // Priority targets: Secret items first
                var priorityTargets = new[] { 4, 23 }; // Casual Blader Suit, White Sparrow's Coat
                int secretsAdded = 0;
                
                foreach (var id in priorityTargets)
                {
                    try
                    {
                        var addArmorMethod = _backPackManagerType?.GetMethod("AddArmor", new[] { typeof(int) });
                        if (addArmorMethod != null)
                        {
                            var result = addArmorMethod.Invoke(_backPackInstance, new object[] { id });
                            if (result != null)
                            {
                                secretsAdded++;
                                
                                // Extract detailed ArmorInfo for secret items
                                try
                                {
                                    var resultType = result.GetType();
                                    var props = resultType.GetProperties();
                                    MelonLogger.Msg($"[SECRET_DEBUG] ID:{id} -> Type: {resultType.Name}, Props: {string.Join(", ", props.Select(p => p.Name))}");
                                    
                                    // Try various property name variations
                                    var uniqueIdProp = resultType.GetProperty("UniqueId") ?? 
                                                      resultType.GetProperty("UniqueID") ?? 
                                                      resultType.GetProperty("uniqueId") ?? 
                                                      resultType.GetProperty("ID") ?? 
                                                      resultType.GetProperty("Id");
                                                      
                                    var defineIdProp = resultType.GetProperty("DefineId") ?? 
                                                      resultType.GetProperty("DefineID") ?? 
                                                      resultType.GetProperty("defineId");
                                                      
                                    var nameProp = resultType.GetProperty("Name") ?? 
                                                  resultType.GetProperty("name") ?? 
                                                  resultType.GetProperty("ItemName");
                                    
                                    var uniqueId = uniqueIdProp?.GetValue(result) ?? "null";
                                    var defineId = defineIdProp?.GetValue(result) ?? "null";
                                    var name = nameProp?.GetValue(result) ?? "null";
                                    
                                    MelonLogger.Msg($"[SECRET_CATALOG] ID:{id} -> UniqueId:{uniqueId}, DefineId:{defineId}, Name:\"{name}\"");
                                }
                                catch (Exception ex)
                                {
                                    var fallbackName = DeluxeArmorList.ContainsKey(id) ? DeluxeArmorList[id] : $"Secret Item {id}";
                                    MelonLogger.Msg($"🎯 SECRET: Added {fallbackName} (ID: {id}) - property extraction failed: {ex.Message}");
                                }
                            }
                        }
                    }
                    catch { }
                }
                
                // Range-based unlock for enhanced armor (focus on 100-200 range)
                int enhancedAdded = 0;
                for (int i = 100; i <= 200; i++)
                {
                    try
                    {
                        var addArmorMethod = _backPackManagerType?.GetMethod("AddArmor", new[] { typeof(int) });
                        if (addArmorMethod != null)
                        {
                            var result = addArmorMethod.Invoke(_backPackInstance, new object[] { i });
                            if (result != null)
                            {
                                enhancedAdded++;
                                
                                // Extract detailed ArmorInfo for hardcoding  
                                try
                                {
                                    var resultType = result.GetType();
                                    var props = resultType.GetProperties();
                                    
                                    // Only log properties for first few items to avoid spam
                                    if (enhancedAdded <= 3)
                                    {
                                        MelonLogger.Msg($"[DELUXE_DEBUG] ID:{i} -> Type: {resultType.Name}, Props: {string.Join(", ", props.Select(p => p.Name))}");
                                    }
                                    
                                    // Try various property name variations
                                    var uniqueIdProp = resultType.GetProperty("UniqueId") ?? 
                                                      resultType.GetProperty("UniqueID") ?? 
                                                      resultType.GetProperty("uniqueId") ?? 
                                                      resultType.GetProperty("ID") ?? 
                                                      resultType.GetProperty("Id");
                                                      
                                    var defineIdProp = resultType.GetProperty("DefineId") ?? 
                                                      resultType.GetProperty("DefineID") ?? 
                                                      resultType.GetProperty("defineId");
                                                      
                                    var nameProp = resultType.GetProperty("Name") ?? 
                                                  resultType.GetProperty("name") ?? 
                                                  resultType.GetProperty("ItemName");
                                    
                                    var uniqueId = uniqueIdProp?.GetValue(result) ?? "null";
                                    var defineId = defineIdProp?.GetValue(result) ?? "null";
                                    var name = nameProp?.GetValue(result) ?? "null";
                                    
                                    MelonLogger.Msg($"[DELUXE_CATALOG] ID:{i} -> UniqueId:{uniqueId}, DefineId:{defineId}, Name:\"{name}\"");
                                }
                                catch (Exception ex)
                                {
                                    MelonLogger.Msg($"[DELUXE_CATALOG] ID:{i} -> Added successfully (property extraction failed: {ex.Message})");
                                }
                                
                                if (enhancedAdded % 5 == 0)
                                {
                                    MelonLogger.Msg($"Progress: {enhancedAdded} enhanced armor pieces unlocked...");
                                }
                            }
                        }
                    }
                    catch { }
                }
                
                // Final count
                var finalArmor = getArmorListMethod?.Invoke(_backPackInstance, null) as System.Collections.IList;
                int finalCount = finalArmor?.Count ?? 0;
                int totalAdded = finalCount - initialCount;
                
                MelonLogger.Msg($"=== DELUXE UNLOCK COMPLETE ===");
                MelonLogger.Msg($"🎯 Secrets added: {secretsAdded}/2");
                MelonLogger.Msg($"✨ Enhanced added: {enhancedAdded}");
                MelonLogger.Msg($"🚀 Total new armor: {totalAdded}");
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error in UnlockAllDeluxeArmor: {ex.Message}");
            }
        }

        /// <summary>
        /// Unlock key items in specified range (2000+ for regular, 10000+ for dev items)
        /// </summary>
        public void UnlockKeyItems(int startRange, int endRange)
        {
            try
            {
                MelonLogger.Msg($"🔑 === UNLOCKING KEY ITEMS ({startRange}-{endRange}) ===");
                
                // Use the unfiltered method to access key items (2000+)
                var items = ItemDatabaseService.GetAllItemsIncludingKeyItems();
                var keyItems = items.Where(item => item.id >= startRange && item.id <= endRange).ToList();
                
                if (keyItems.Count == 0)
                {
                    MelonLogger.Msg($"❌ No key items found in range {startRange}-{endRange}");
                    return;
                }
                
                MelonLogger.Msg($"🔍 Found {keyItems.Count} key items to unlock in range {startRange}-{endRange}");
                
                int successCount = 0;
                int totalCount = keyItems.Count;
                
                foreach (var item in keyItems)
                {
                    if (AddItem(item.id, 1, item.name, suppressLogging: true)) // Key items usually quantity 1
                    {
                        successCount++;
                    }
                    
                    // Progress update every 10 items
                    if (successCount % 10 == 0)
                    {
                        MelonLogger.Msg($"🔑 Progress: {successCount}/{totalCount} key items unlocked...");
                    }
                }
                
                MelonLogger.Msg($"✅ Key items unlock complete! Successfully unlocked {successCount}/{totalCount} items");
                
                if (startRange >= 10000)
                {
                    MelonLogger.Msg("⚠️ Developer items unlocked - use with caution!");
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error unlocking key items: {ex.Message}");
            }
        }

        #endregion

        #region Item Database Access (Complete Game Database)

        
        /// <summary>
        /// F1 Discovery method - Systematic approach to find item database
        /// Tests multiple possible sources: Config.Instance, ItemBase, ItemInfo, BackpackManager
        /// </summary>
        public void LogItemDiscoveryFromDatabase()
        {
            MelonLogger.Msg("F1 - Systematic Item Database Discovery");
            
            // Method 1: Try GameDef.Config.Instance approach
            MelonLogger.Msg("🔍 Method 1: Testing GameDef.Config.Instance...");
            ItemDatabaseService.LogAllItemsFromDatabase();
            
    
        }
        
        /// <summary>
        /// Test if ItemInfo or ItemBase classes have static item collections
        /// </summary>
        private void TestItemInfoStaticCollections()
        {
            try
            {
                var assemblies = new[] { "Il2CppSenseGame.Logic", "SenseGame.Logic", "Assembly-CSharp" };
                
                foreach (var assemblyName in assemblies)
                {
                    try
                    {
                        var assembly = System.AppDomain.CurrentDomain.GetAssemblies()
                            .FirstOrDefault(a => a.GetName().Name == assemblyName);
                            
                        if (assembly != null)
                        {
                            // Look for ItemInfo class
                            var itemInfoType = assembly.GetType("ItemInfo") ?? 
                                             assembly.GetType("Il2Cpp.ItemInfo") ??
                                             assembly.GetType("ArchiveDef.ItemInfo");
                            
                            if (itemInfoType != null)
                            {
                                MelonLogger.Msg($"✅ Found ItemInfo type: {itemInfoType.FullName}");
                                
                                // Check for static fields/properties
                                var staticMembers = itemInfoType.GetMembers(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                                foreach (var member in staticMembers)
                                {
                                    MelonLogger.Msg($"[ItemInfo_Static] {member.MemberType}: {member.Name}");
                                }
                            }
                            
                            // Look for ItemBase class  
                            var itemBaseType = assembly.GetType("ItemBase") ?? 
                                             assembly.GetType("Il2Cpp.ItemBase");
                            
                            if (itemBaseType != null)
                            {
                                MelonLogger.Msg($"✅ Found ItemBase type: {itemBaseType.FullName}");
                                
                                // Check for static fields/properties
                                var staticMembers = itemBaseType.GetMembers(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                                foreach (var member in staticMembers)
                                {
                                    MelonLogger.Msg($"[ItemBase_Static] {member.MemberType}: {member.Name}");
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        MelonLogger.Msg($"Error checking assembly {assemblyName}: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error in TestItemInfoStaticCollections: {ex.Message}");
            }
        }
        
        /// <summary>
        /// Test if BackPackManager itself has access to complete item database
        /// </summary>
        private void TestBackPackManagerItemDatabase()
        {
            if (_backPackInstance == null) 
            {
                MelonLogger.Warning("BackPackManager not available");
                return;
            }
            
            try
            {
                MelonLogger.Msg("🔍 Examining BackPackManager for item database access...");
                
                // Look for any methods that might return complete item lists
                var methods = _backPackManagerType!.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .Where(m => m.Name.Contains("Item") && m.GetParameters().Length == 0);
                
                foreach (var method in methods)
                {
                    MelonLogger.Msg($"[BackPack_Method] {method.Name} -> Returns: {method.ReturnType.Name}");
                }
                
                // Look for properties that might contain item databases
                var properties = _backPackManagerType.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                    .Where(p => p.Name.Contains("Item") || p.Name.Contains("Database") || p.Name.Contains("Config"));
                
                foreach (var prop in properties)
                {
                    MelonLogger.Msg($"[BackPack_Property] {prop.Name} -> Type: {prop.PropertyType.Name}");
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error in TestBackPackManagerItemDatabase: {ex.Message}");
            }
        }
        
        /// <summary>
        /// Log current player inventory for comparison with database approaches
        /// </summary>
        private void LogCurrentPlayerInventory()
        {
            try
            {
                EnsureItemsDiscovered(); // Use existing working method
                var items = GetItems();
                
                MelonLogger.Msg($"📋 Current player inventory: {items.Count} items");
                foreach (var item in items)
                {
                    MelonLogger.Msg($"[Player_Item] ID:{item.id} -> {item.name}");
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error logging current inventory: {ex.Message}");
            }
        }
        
        #endregion
        
        #region Crystal (RoguelikeUpgradeMoney) System
        
        /// <summary>
        /// Get the current crystal count (RoguelikeUpgradeMoney)
        /// </summary>
        public int GetCurrentCrystals()
        {
            try
            {
                var roguelikeManager = GetRoguelikeManager();
                if (roguelikeManager == null)
                {
                    MelonLogger.Warning("❌ RoguelikeManager not available for crystal access");
                    return -1;
                }
                
                var crystalProperty = roguelikeManager.GetType().GetProperty("RoguelikeUpgradeMoney");
                if (crystalProperty == null)
                {
                    MelonLogger.Error("❌ RoguelikeUpgradeMoney property not found");
                    return -1;
                }
                
                var currentCrystals = (int)crystalProperty.GetValue(roguelikeManager);
                return currentCrystals;
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error getting crystals: {ex.Message}");
                return -1;
            }
        }
        
        /// <summary>
        /// Set crystal count to specific value
        /// </summary>
        public bool SetCrystals(int amount)
        {
            try
            {
                var roguelikeManager = GetRoguelikeManager();
                if (roguelikeManager == null)
                {
                    MelonLogger.Warning("❌ RoguelikeManager not available for crystal modification");
                    return false;
                }
                
                var crystalProperty = roguelikeManager.GetType().GetProperty("RoguelikeUpgradeMoney");
                if (crystalProperty == null || !crystalProperty.CanWrite)
                {
                    MelonLogger.Error("❌ RoguelikeUpgradeMoney property not writable");
                    return false;
                }
                
                crystalProperty.SetValue(roguelikeManager, amount);
                MelonLogger.Msg($"💎 Set crystals to: {amount}");
                return true;
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error setting crystals: {ex.Message}");
                return false;
            }
        }
        
        /// <summary>
        /// Add crystals to current amount
        /// </summary>
        public bool AddCrystals(int amount)
        {
            try
            {
                var currentCrystals = GetCurrentCrystals();
                if (currentCrystals == -1) return false;
                
                var newAmount = currentCrystals + amount;
                return SetCrystals(newAmount);
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error adding crystals: {ex.Message}");
                return false;
            }
        }
        
        /// <summary>
        /// Add Cash using the hidden developer cheat command (F3)
        /// </summary>
        public void AddCashCheat()
        {
            try
            {
                MelonLogger.Msg("💰 F3 - Adding Cash (show me the money!)");
                
                var assembly = System.AppDomain.CurrentDomain.GetAssemblies()
                    .FirstOrDefault(a => a.GetName().Name == "Il2CppSenseGame.Logic" || a.GetName().Name == "SenseGame.Logic");
                
                if (assembly == null)
                {
                    MelonLogger.Error("❌ Could not find game assembly");
                    return;
                }
                
                // Find the CustomCommands type - this is where AddCash lives
                var customCommandsType = assembly.GetType("Il2CppCommandTerminal.CustomCommands") ?? 
                                        assembly.GetType("CommandTerminal.CustomCommands");
                
                if (customCommandsType == null)
                {
                    MelonLogger.Error("❌ CustomCommands type not found");
                    return;
                }
                
                MelonLogger.Msg($"✅ Found CustomCommands type: {customCommandsType.FullName}");
                
                // Find the AddCash method - it's static and takes CommandArg[]
                var addCashMethod = customCommandsType.GetMethod("AddCash", BindingFlags.Public | BindingFlags.Static);
                if (addCashMethod == null)
                {
                    MelonLogger.Error("❌ AddCash method not found");
                    return;
                }
                
                MelonLogger.Msg("✅ Found AddCash method");
                
                // Need to find CommandArg type to create the array
                var commandArgType = assembly.GetType("Il2CppCommandTerminal.CommandArg") ?? 
                                   assembly.GetType("CommandTerminal.CommandArg");
                
                if (commandArgType == null)
                {
                    MelonLogger.Error("❌ CommandArg type not found");
                    return;
                }
                
                MelonLogger.Msg($"✅ Found CommandArg type: {commandArgType.FullName}");
                
                // 🎯 THE BIG TEST: Try to call AddCash directly
                MelonLogger.Msg("🎮 Attempting to call AddCash with amount 1000...");
                
                // Create IL2CPP array type - Il2CppReferenceArray<CommandArg>
                var il2cppArrayType = typeof(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<>).MakeGenericType(commandArgType);
                
                // Try to create a CommandArg with the amount
                try
                {
                    var commandArg = Activator.CreateInstance(commandArgType);
                    // Set the string value if there's a String property
                    var stringProperty = commandArgType.GetProperty("String", BindingFlags.Public | BindingFlags.Instance);
                    if (stringProperty != null && stringProperty.CanWrite)
                    {
                        stringProperty.SetValue(commandArg, "100000");
                        MelonLogger.Msg("✅ Set CommandArg.String to '100000'");
                    }
                    
                    // Create IL2CPP array with 1 element
                    var commandArgsArray = Activator.CreateInstance(il2cppArrayType, 1);
                    
                    // Set the element using indexer
                    var indexerProperty = il2cppArrayType.GetProperty("Item", new[] { typeof(int) });
                    if (indexerProperty != null)
                    {
                        indexerProperty.SetValue(commandArgsArray, commandArg, new object[] { 0 });
                        MelonLogger.Msg("✅ Set IL2CPP array element");
                    }
                    
                    var result = addCashMethod.Invoke(null, new object[] { commandArgsArray });
                    
                    MelonLogger.Msg($"🎮 AddCash result: {result}");
                    MelonLogger.Msg("🎮 Check your money! If it increased, the hidden command works!");
                }
                catch (Exception ex)
                {
                    MelonLogger.Warning($"⚠️ Could not create IL2CPP CommandArg array: {ex.Message}");
                    MelonLogger.Msg("🔄 Trying with empty array fallback...");
                    
                    // Fallback: try with empty array
                    try
                    {
                        var emptyArray = Activator.CreateInstance(il2cppArrayType, 0);
                        var result = addCashMethod.Invoke(null, new object[] { emptyArray });
                        MelonLogger.Msg($"🎮 AddCash result (empty args): {result}");
                    }
                    catch (Exception ex2)
                    {
                        MelonLogger.Error($"❌ Even empty array failed: {ex2.Message}");
                    }
                }
                
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error testing CommandShell: {ex.Message}");
            }
        }
        
        /// <summary>
        /// Get RoguelikeManager.Instance for crystal operations
        /// </summary>
        private object? GetRoguelikeManager()
        {
            try
            {
                // Find the RoguelikeManager type using the exact namespace from decompiled code
                var assembly = System.AppDomain.CurrentDomain.GetAssemblies()
                    .FirstOrDefault(a => a.GetName().Name == "Il2CppSenseGame.Logic" || a.GetName().Name == "SenseGame.Logic");
                
                if (assembly == null)
                {
                    MelonLogger.Error("❌ Could not find SenseGame.Logic assembly");
                    return null;
                }
                
                // Use the exact class name from decompiled code
                var roguelikeManagerType = assembly.GetType("Il2CppLogic.RoguelikeAbility.RoguelikeManager");
                if (roguelikeManagerType == null)
                {
                    // Try alternate namespace
                    roguelikeManagerType = assembly.GetType("Logic.RoguelikeAbility.RoguelikeManager");
                }
                
                if (roguelikeManagerType == null)
                {
                    MelonLogger.Error("❌ RoguelikeManager type not found");
                    return null;
                }
                
                // Get the static Instance property
                var instanceProperty = roguelikeManagerType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
                if (instanceProperty == null)
                {
                    MelonLogger.Error("❌ RoguelikeManager.Instance property not found");
                    return null;
                }
                
                var instance = instanceProperty.GetValue(null);
                if (instance == null)
                {
                    MelonLogger.Warning("⚠️ RoguelikeManager.Instance is null (may not be in roguelike mode)");
                    return null;
                }
                
                return instance;
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error getting RoguelikeManager: {ex.Message}");
                return null;
            }
        }
        
        #endregion
    }
}