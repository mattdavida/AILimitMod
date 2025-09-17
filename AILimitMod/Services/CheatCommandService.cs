using MelonLoader;
using System;
using System.Reflection;
using System.Linq;

namespace AILimitMod.Services
{
    /// <summary>
    /// Service for accessing hidden developer cheat commands
    /// Discovered from Il2CppCommandTerminal.CustomCommands
    /// </summary>
    public class CheatCommandService
    {
        private static CheatCommandService? _instance;
        public static CheatCommandService Instance => _instance ??= new CheatCommandService();
        
        private CheatCommandService() { }
        
        #region Hidden Developer Cheat Commands
        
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
                MelonLogger.Msg("🎮 Attempting to call AddCash with amount 9999999...");
                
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
                        stringProperty.SetValue(commandArg, "9999999");
                        MelonLogger.Msg("✅ Set CommandArg.String to '9999999'");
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
        /// Toggle God Mode using WhosYourDaddySecond command (F4)
        /// </summary>
        public void ToggleGodMode()
        {
            try
            {
                MelonLogger.Msg("🛡️ F4 - Toggling God Mode (WhosYourDaddySecond)");
                
                var assembly = System.AppDomain.CurrentDomain.GetAssemblies()
                    .FirstOrDefault(a => a.GetName().Name == "Il2CppSenseGame.Logic" || a.GetName().Name == "SenseGame.Logic");
                
                if (assembly == null)
                {
                    MelonLogger.Error("❌ Could not find game assembly");
                    return;
                }
                
                var customCommandsType = assembly.GetType("Il2CppCommandTerminal.CustomCommands") ?? 
                                        assembly.GetType("CommandTerminal.CustomCommands");
                
                if (customCommandsType == null)
                {
                    MelonLogger.Error("❌ CustomCommands type not found");
                    return;
                }
                
                // Find WhosYourDaddySecond method (no parameters - simpler)
                var godModeMethod = customCommandsType.GetMethod("WhosYourDaddySecond", BindingFlags.Public | BindingFlags.Static);
                if (godModeMethod == null)
                {
                    MelonLogger.Error("❌ WhosYourDaddySecond method not found");
                    return;
                }
                
                // Find CommandArg type
                var commandArgType = assembly.GetType("Il2CppCommandTerminal.CommandArg") ?? 
                                   assembly.GetType("CommandTerminal.CommandArg");
                
                if (commandArgType == null)
                {
                    MelonLogger.Error("❌ CommandArg type not found");
                    return;
                }
                
                // Create empty IL2CPP array (no parameters needed)
                var il2cppArrayType = typeof(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<>).MakeGenericType(commandArgType);
                var emptyArray = Activator.CreateInstance(il2cppArrayType, 0);
                
                var result = godModeMethod.Invoke(null, new object[] { emptyArray });
                
                MelonLogger.Msg("🛡️ God Mode toggled! You should now be invincible.");
                
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error toggling god mode: {ex.Message}");
            }
        }
        
        /// <summary>
        /// Give all items using IHaveItAll command (F5)
        /// </summary>
        public void GiveAllItems()
        {
            try
            {
                MelonLogger.Msg("🎒 F5 - Giving All Items (IHaveItAll)");
                
                var assembly = System.AppDomain.CurrentDomain.GetAssemblies()
                    .FirstOrDefault(a => a.GetName().Name == "Il2CppSenseGame.Logic" || a.GetName().Name == "SenseGame.Logic");
                
                if (assembly == null)
                {
                    MelonLogger.Error("❌ Could not find game assembly");
                    return;
                }
                
                var customCommandsType = assembly.GetType("Il2CppCommandTerminal.CustomCommands") ?? 
                                        assembly.GetType("CommandTerminal.CustomCommands");
                
                if (customCommandsType == null)
                {
                    MelonLogger.Error("❌ CustomCommands type not found");
                    return;
                }
                
                // Find IHaveItAll method
                var giveAllMethod = customCommandsType.GetMethod("IHaveItAll", BindingFlags.Public | BindingFlags.Static);
                if (giveAllMethod == null)
                {
                    MelonLogger.Error("❌ IHaveItAll method not found");
                    return;
                }
                
                // Find CommandArg type
                var commandArgType = assembly.GetType("Il2CppCommandTerminal.CommandArg") ?? 
                                   assembly.GetType("CommandTerminal.CommandArg");
                
                if (commandArgType == null)
                {
                    MelonLogger.Error("❌ CommandArg type not found");
                    return;
                }
                
                // Create empty IL2CPP array (no parameters = give everything)
                var il2cppArrayType = typeof(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<>).MakeGenericType(commandArgType);
                var emptyArray = Activator.CreateInstance(il2cppArrayType, 0);
                
                var result = giveAllMethod.Invoke(null, new object[] { emptyArray });
                
                MelonLogger.Msg("🎒 All items added to backpack! Check your inventory.");
                
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error giving all items: {ex.Message}");
            }
        }
        
        /// <summary>
        /// Lock Sync Rate (Confidence) at maximum using LockPlayerConfidence command (F6)
        /// </summary>
        public void LockSyncRate()
        {
            try
            {
                MelonLogger.Msg("⚡ F6 - Locking Sync Rate at 100% (LockPlayerConfidence)");
                
                var assembly = System.AppDomain.CurrentDomain.GetAssemblies()
                    .FirstOrDefault(a => a.GetName().Name == "Il2CppSenseGame.Logic" || a.GetName().Name == "SenseGame.Logic");
                
                if (assembly == null)
                {
                    MelonLogger.Error("❌ Could not find game assembly");
                    return;
                }
                
                var customCommandsType = assembly.GetType("Il2CppCommandTerminal.CustomCommands") ?? 
                                        assembly.GetType("CommandTerminal.CustomCommands");
                
                if (customCommandsType == null)
                {
                    MelonLogger.Error("❌ CustomCommands type not found");
                    return;
                }
                
                // Find LockPlayerConfidence method (no parameters)
                var lockConfidenceMethod = customCommandsType.GetMethod("LockPlayerConfidence", BindingFlags.Public | BindingFlags.Static);
                if (lockConfidenceMethod == null)
                {
                    MelonLogger.Error("❌ LockPlayerConfidence method not found");
                    return;
                }
                
                // Find CommandArg type
                var commandArgType = assembly.GetType("Il2CppCommandTerminal.CommandArg") ?? 
                                   assembly.GetType("CommandTerminal.CommandArg");
                
                if (commandArgType == null)
                {
                    MelonLogger.Error("❌ CommandArg type not found");
                    return;
                }
                
                // Create empty IL2CPP array (no parameters needed)
                var il2cppArrayType = typeof(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<>).MakeGenericType(commandArgType);
                var emptyArray = Activator.CreateInstance(il2cppArrayType, 0);
                
                var result = lockConfidenceMethod.Invoke(null, new object[] { emptyArray });
                
                MelonLogger.Msg("⚡ Sync Rate locked at maximum! Infinite confidence for maximum damage!");
                
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error locking sync rate: {ex.Message}");
            }
        }
        
        /// <summary>
        /// Find CustomCommands type for cheat commands (same as god mode)
        /// </summary>
        private (Type? customCommandsType, Type? commandArgType, System.Reflection.Assembly? assembly) FindCustomCommandsTypes()
        {
            try
            {
                var assembly = System.AppDomain.CurrentDomain.GetAssemblies()
                    .FirstOrDefault(a => a.GetName().Name == "Il2CppSenseGame.Logic" || a.GetName().Name == "SenseGame.Logic");
                
                if (assembly == null)
                {
                    MelonLogger.Error("❌ Could not find game assembly");
                    return (null, null, null);
                }
                
                var customCommandsType = assembly.GetType("Il2CppCommandTerminal.CustomCommands") ?? 
                                        assembly.GetType("CommandTerminal.CustomCommands");
                
                if (customCommandsType == null)
                {
                    MelonLogger.Error("❌ CustomCommands type not found");
                    return (null, null, null);
                }
                
                // Find CommandArg type
                var commandArgType = assembly.GetType("Il2CppCommandTerminal.CommandArg") ?? 
                                   assembly.GetType("CommandTerminal.CommandArg");
                
                if (commandArgType == null)
                {
                    MelonLogger.Error("❌ CommandArg type not found");
                    return (null, null, null);
                }
                
                return (customCommandsType, commandArgType, assembly);
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error finding CustomCommands types: {ex.Message}");
                return (null, null, null);
            }
        }
        
        
        /// <summary>
        /// Unlock all fast travel points using UnlockAllTransfer command (same pattern as god mode)
        /// </summary>
        public void UnlockAllTransfer()
        {
            try
            {
                MelonLogger.Msg("🚀 === UNLOCKING ALL FAST TRAVEL POINTS ===");
                
                // Use the same pattern as god mode
                var (customCommandsType, commandArgType, assembly) = FindCustomCommandsTypes();
                if (customCommandsType == null || commandArgType == null)
                {
                    return;
                }
                
                // Find UnlockAllTransfer method (same as god mode pattern)
                var unlockTransferMethod = customCommandsType.GetMethod("UnlockAllTransfer", BindingFlags.Public | BindingFlags.Static);
                if (unlockTransferMethod == null)
                {
                    MelonLogger.Error("❌ UnlockAllTransfer method not found");
                    return;
                }
                
                // Create empty IL2CPP array (no parameters needed) - same as god mode
                var il2cppArrayType = typeof(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<>).MakeGenericType(commandArgType);
                var emptyArray = Activator.CreateInstance(il2cppArrayType, 0);
                
                var result = unlockTransferMethod.Invoke(null, new object[] { emptyArray });
                
                MelonLogger.Msg("✅ All fast travel points unlocked! You can now travel anywhere!");
                
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error unlocking fast travel: {ex.Message}");
            }
        }
        
        #endregion
    }
}
