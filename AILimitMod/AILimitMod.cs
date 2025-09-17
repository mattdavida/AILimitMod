using MelonLoader;
using UnityEngine;
using Il2CppInterop.Runtime.Injection;
using AILimitMod.GUI;
using AILimitMod.Core;
using AILimitMod.Services;
using System;
using Il2Cpp;
using Il2CppArchiveDef;
using GameDef;
using CommandTerminal;
using UniverseLib;
using UniverseLib.Config;

[assembly: MelonInfo(typeof(AILimitMod.AILimitMod), "AI Limit Mod", "1.0.0", "YourName")]
[assembly: MelonGame("SenseGames", "AILIMIT")]

namespace AILimitMod
{
    public class AILimitMod : MelonMod
    {
        private BackPackService _backPackService = BackPackService.Instance;
        private CheatCommandService _cheatService = CheatCommandService.Instance;
        private PlayerMeshService _playerMeshService = PlayerMeshService.Instance;
        private GUIManager? _guiManager;

        public override void OnInitializeMelon()
        {
            LoggerInstance.Msg("AI Limit Mod initialized!");
            
            // Initialize UniverseLib immediately to avoid GUI delays (Unity Explorer approach)
            LoggerInstance.Msg("Initializing UniverseLib early...");
            Universe.Init(1.0f, OnUniverseLibInitialized, (msg, logType) => {
                LoggerInstance.Msg($"[UniverseLib] {msg}");
            }, new UniverseLibConfig()
            {
                Disable_EventSystem_Override = false,  // Keep Unity Explorer defaults
                Force_Unlock_Mouse = true,             // Enable mouse unlock like Unity Explorer
                Unhollowed_Modules_Folder = ""         // Empty string for standalone (like Unity Explorer fallback)
            });
        }
        
        private void OnUniverseLibInitialized()
        {
            LoggerInstance.Msg("UniverseLib initialization complete!");
        }

        public override void OnUpdate()
        {
            // Cache the BackPackManager reference (like heroController in Silksong)
            if (!_backPackService.IsBackPackManagerAvailable)
            {
                _backPackService.TryFindBackPackManager();
            }
            
            // Initialize GUI only after BackPackService is ready
            if (_guiManager == null && _backPackService.IsBackPackManagerAvailable)
            {
                LoggerInstance.Msg($"Initializing GUI with BackPackService: {_backPackService.GetHashCode()}");
                _guiManager = new GUIManager(_backPackService);
            }
            
            // === FINAL HOTKEY SETUP ===
            // F1: Toggle Infinite Use (syncs with GUI toggle)
            if (Input.GetKeyDown(KeyCode.F1))
            {
                Services.ItemDatabaseService.EnableInfiniteUse = !Services.ItemDatabaseService.EnableInfiniteUse;
                if (Services.ItemDatabaseService.EnableInfiniteUse)
                {
                    MelonLogger.Msg("🎯 Infinite Use: ENABLED - All consumables are now infinite!");
                    Services.ItemDatabaseService.SetInfiniteUseForAllItems(enableInfinite: true);
                }
                else
                {
                    MelonLogger.Msg("🔄 Infinite Use: DISABLED - Items restored to normal consumption");
                    Services.ItemDatabaseService.SetInfiniteUseForAllItems(enableInfinite: false);
                }
                
                // Sync the GUI toggle to match hotkey change
                if (_guiManager != null)
                {
                    _guiManager.SyncInfiniteUseToggle();
                }
            }
            
            // F3: Add Cash Cheat (show me the money!)
            if (Input.GetKeyDown(KeyCode.F3))
            {
                _cheatService.AddCashCheat();
            }
            
            // F4: God Mode Toggle (WhosYourDaddySecond) - syncs with GUI toggle
            if (Input.GetKeyDown(KeyCode.F4))
            {
                _cheatService.ToggleGodMode();
                
                // Sync the GUI toggle to match hotkey change
                if (_guiManager != null)
                {
                    _guiManager.SyncGodModeToggle();
                }
            }
        
            
            // F6: Lock Sync Rate at 100% (LockPlayerConfidence) - syncs with GUI toggle
            if (Input.GetKeyDown(KeyCode.F6))
            {
                _cheatService.LockSyncRate();
                
                // Sync the GUI toggle to match hotkey change
                if (_guiManager != null)
                {
                    _guiManager.SyncLockSyncRateToggle();
                }
            }

            
            // F8: Toggle GUI (main interface)
            if (Input.GetKeyDown(KeyCode.F8) && _guiManager != null)
            {
                _guiManager.TogglePlayerPanel();
            }
        
            
            // TODO - THINK ABOUT ADDING CUSTOM ARMOR SWITCHING
            // F10: Find Main Player (for future armor switching development)
            if (Input.GetKeyDown(KeyCode.F10))
            {
                _playerMeshService.FindMainPlayer();
            }
            
            // All equipment unlock functions are now available through the GUI!
        }
        
        /// <summary>
        /// Called when a scene is loaded - reapply god mode if toggle is still on
        /// </summary>
        public override void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
            MelonLogger.Msg($"🌍 Scene loaded: {sceneName} (Index: {buildIndex})");
            
            // Re-apply god mode if our toggle thinks it's on
            if (_guiManager != null)
            {
                _guiManager.ReapplyGodModeIfNeeded();
            }
        }

        public override void OnGUI()
        {
            // Only render GUI if it's initialized
            if (_guiManager != null)
            {
                _guiManager.OnGUI();
            }
        }
    }
}