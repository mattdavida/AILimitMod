using UnityEngine;
using UnityEngine.UI;
using MelonLoader;
using UniverseLib;
using UniverseLib.UI;
using UniverseLib.UI.Models;
using UniverseLib.UI.Panels;
using UniverseLib.Utility;
using UniverseLib.Input;
using AILimitMod.Services;
using System;
using System.Collections.Generic;
using System.Linq;

namespace AILimitMod.GUI
{
    /// <summary>
    /// Unity Explorer-style GUI Manager with proper UIFactory patterns
    /// </summary>
    public class GUIManager
    {
        private BackPackService _backPackService;
        
        // Unity Explorer pattern - UIBase and panels
        private UIBase? _uiBase;
        private AILimitPanel? _mainPanel;
        private bool _universeLibInitialized = false;
        private bool _showGUI = false;

        public GUIManager(BackPackService backPackService)
        {
            _backPackService = backPackService;
            MelonLogger.Msg($"[AILimitGUI] GUIManager initialized with BackPackService: {_backPackService.GetHashCode()}");
        }

        public void TogglePlayerPanel()
        {
            _showGUI = !_showGUI;
            
            MelonLogger.Msg($"[AILimitGUI] TogglePlayerPanel - showGUI: {_showGUI}, _mainPanel null: {_mainPanel == null}");
            
            // Unity Explorer pattern - early exit if UI state already matches
            if (_universeLibInitialized && _uiBase != null && _uiBase.Enabled == _showGUI)
            {
                MelonLogger.Msg($"[AILimitGUI] UI already in desired state ({_showGUI}), skipping");
                return;
            }
            
            // Refresh data when opening GUI
            if (_showGUI && _mainPanel != null)
            {
                MelonLogger.Msg($"[AILimitGUI] About to refresh - BackPackService items: {_backPackService.GetItems().Count}, armor: {_backPackService.GetArmor().Count}");
                _mainPanel.RefreshLists();
            }
            else if (_showGUI && _mainPanel == null)
            {
                MelonLogger.Error("[AILimitGUI] _mainPanel is NULL - cannot refresh lists!");
            }
            
            // Initialize UniverseLib on first GUI open (Unity Explorer pattern)
            if (_showGUI && !_universeLibInitialized)
            {
                try
                {
                    var config = new UniverseLib.Config.UniverseLibConfig()
                    {
                        Disable_EventSystem_Override = false,
                        Force_Unlock_Mouse = true
                    };

                    Universe.Init(1f, OnUniverseLibInitialized, LogHandler, config);
                    MelonLogger.Msg("[AILimitGUI] UniverseLib initialization started...");
                    return; // Exit early - GUI will show after initialization completes
                }
                catch (Exception e)
                {
                    MelonLogger.Error($"[AILimitGUI] Failed to initialize UniverseLib: {e.Message}");
                    // Fallback
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
            }

            // Use UniversalUI like Silksong mod - simple pattern
            if (_universeLibInitialized && _uiBase != null)
            {
                UniversalUI.SetUIActive("AILimitGUI", _showGUI);
            }
        }

        public void OnGUI()
        {
            // OnGUI handled by UniverseLib like Unity Explorer
        }
        
        private void OnUniverseLibInitialized()
        {
            try
            {
                MelonLogger.Msg("[AILimitGUI] UniverseLib initialized successfully!");
                _universeLibInitialized = true;
                
                CreateUI();
                
                MelonLogger.Msg("[AILimitGUI] AI Limit GUI created successfully!");
            }
            catch (Exception e)
            {
                MelonLogger.Error($"[AILimitGUI] Failed to create UI: {e.Message}");
            }
        }
        
        private void LogHandler(string message, UnityEngine.LogType logType)
        {
            switch (logType)
            {
                case UnityEngine.LogType.Error:
                case UnityEngine.LogType.Exception:
                    MelonLogger.Error($"[UniverseLib] {message}");
                    break;
                case UnityEngine.LogType.Warning:
                    MelonLogger.Warning($"[UniverseLib] {message}");
                    break;
                default:
                    MelonLogger.Msg($"[UniverseLib] {message}");
                    break;
            }
        }
        
        private void CreateUI()
        {
            try
            {
                // Create UI Base like Unity Explorer
                _uiBase = UniversalUI.RegisterUI("AILimitGUI", UpdateUI);
                
                // Create our main panel (Silksong pattern - let UniversalUI handle visibility)
                _mainPanel = new AILimitPanel(_uiBase, _backPackService);
                
                // Auto-refresh data immediately after panel creation
                if (_mainPanel != null)
                {
                    MelonLogger.Msg($"[AILimitGUI] Auto-refreshing data - BackPackService items: {_backPackService.GetItems().Count}, armor: {_backPackService.GetArmor().Count}");
                    _mainPanel.RefreshLists();
                }
                
                MelonLogger.Msg("[AILimitGUI] UI components created successfully!");
            }
            catch (Exception e)
            {
                MelonLogger.Error($"[AILimitGUI] Error creating UI: {e.Message}");
            }
        }
        
        private void UpdateUI()
        {
            // Called every frame when UI is active
            if (_mainPanel != null)
            {
                _mainPanel.SetActive(_showGUI);
            }
        }
        
        /// <summary>
        /// Sync the infinite use toggle with external changes (like F1 hotkey)
        /// </summary>
        public void SyncInfiniteUseToggle()
        {
            _mainPanel?.SyncInfiniteUseToggle();
        }
        
        /// <summary>
        /// Sync the God Mode toggle with external changes (like F4 hotkey)
        /// </summary>
        public void SyncGodModeToggle()
        {
            _mainPanel?.SyncGodModeToggle();
        }
        
        /// <summary>
        /// Sync the Lock Sync Rate toggle with external changes (like F6 hotkey)
        /// </summary>
        public void SyncLockSyncRateToggle()
        {
            _mainPanel?.SyncLockSyncRateToggle();
        }
        
        /// <summary>
        /// Reapply god mode if the toggle is still on (called on scene changes)
        /// </summary>
        public void ReapplyGodModeIfNeeded()
        {
            _mainPanel?.ReapplyGodModeIfNeeded();
        }
    }
    
    /// <summary>
    /// Unity Explorer-style panel for AI Limit mod
    /// </summary>
    public class AILimitPanel : PanelBase
    {
        private BackPackService _backPackService;
        private CheatCommandService _cheatService;
        
        // UI Controls
        private Dropdown? _itemDropdown;
        private ButtonRef? _unlockAllItemsBtn;
        private ButtonRef? _unlockKeyItemsBtn;
        
        // F1 Infinite Use Toggle - syncs with hotkey
        private Toggle? _infiniteUseToggle;
        private Text? _infiniteUseText;
        private bool _isUpdatingToggleFromCode = false; // Prevent event loops
        
        // F4 God Mode Toggle - syncs with hotkey
        private Toggle? _godModeToggle;
        private Text? _godModeText;
        private bool _isUpdatingGodModeFromCode = false; // Prevent event loops
        
        // F6 Lock Sync Rate Toggle - syncs with hotkey
        private Toggle? _lockSyncRateToggle;
        private Text? _lockSyncRateText;
        private bool _isUpdatingLockSyncFromCode = false; // Prevent event loops
        
        
        // Confirmation system - simple state-based UI swapping
        private bool _showingConfirmation = false;
        private string _confirmationMessage = "";
        private System.Action? _pendingAction = null;
        private GameObject? _normalUIRoot = null;
        private GameObject? _confirmationUIRoot = null;
        private Text? _confirmationMessageText = null;
        
        // Data list for items
        private List<(int id, string name)> _items = new();
        
        public override string Name => "AI Limit Cheats";
        public override int MinWidth => 350;
        public override int MinHeight => 400;
        // Right-aligned positioning with 98% height like Unity Explorer/Silksong
        public override Vector2 DefaultAnchorMin => new(0.7f, 0.01f);   // Right-aligned, 1% from bottom  
        public override Vector2 DefaultAnchorMax => new(0.99f, 0.99f);  // Right edge, 1% from top
        
        // Unity Explorer pattern - prevent flicker by starting hidden and positioned correctly
        // Note: ShowByDefault and ShouldSaveActiveState not available in this UniverseLib version

        public AILimitPanel(UIBase owner, BackPackService backPackService) : base(owner)
        {
            _backPackService = backPackService;
            _cheatService = CheatCommandService.Instance;
        }
        
        // Override to prevent Unity Explorer from resetting our position
        public override void EnsureValidPosition()
        {
            // Force our custom positioning instead of letting base class reset it
            if (Rect != null)
            {
                Rect.anchorMin = DefaultAnchorMin;
                Rect.anchorMax = DefaultAnchorMax;
                Rect.anchoredPosition = Vector2.zero;
                Rect.sizeDelta = Vector2.zero;
            }
        }

        protected override void ConstructPanelContent()
        {
            try
            {
                // Create both UI states - normal and confirmation
                CreateNormalUI();
                CreateConfirmationUI();
                
                // Show normal UI by default
                ShowNormalUI();
            }
            catch (Exception e)
            {
                MelonLogger.Error($"[AILimitGUI] Error constructing panel: {e.Message}");
            }
        }
        
        private void CreateNormalUI()
        {
            // Create container for normal UI
            _normalUIRoot = UIFactory.CreateVerticalGroup(ContentRoot, "NormalUI", false, false, true, true, 5, new Vector4(5, 5, 5, 5));
            UIFactory.SetLayoutElement(_normalUIRoot, flexibleWidth: 9999, flexibleHeight: 9999);
            
                // Professional UI styling will be handled by UniverseLib defaults
                
                // Title
            Text titleLabel = UIFactory.CreateLabel(_normalUIRoot, "Title", "AI LIMIT MOD", TextAnchor.MiddleCenter);
                UIFactory.SetLayoutElement(titleLabel.gameObject, minHeight: 30, flexibleHeight: 0);
                
                // === TOGGLE CONTROLS SECTION (Top) ===
                Text togglesLabel = UIFactory.CreateLabel(_normalUIRoot, "TogglesLabel", "⚙️ MOD CONTROLS", TextAnchor.MiddleLeft);
                UIFactory.SetLayoutElement(togglesLabel.gameObject, minHeight: 25, flexibleHeight: 0);
                
                // F1 Infinite Use Toggle Row
                GameObject infiniteUseRow = UIFactory.CreateHorizontalGroup(_normalUIRoot, "InfiniteUseRow", false, true, true, true, 5, new Vector4(2, 2, 2, 2));
                UIFactory.SetLayoutElement(infiniteUseRow, minHeight: 30, flexibleHeight: 0);
                
                GameObject infiniteUseToggleObj = UIFactory.CreateToggle(infiniteUseRow, "InfiniteUseToggle", out _infiniteUseToggle, out _infiniteUseText);
                UIFactory.SetLayoutElement(infiniteUseToggleObj, minWidth: 25, minHeight: 25, flexibleWidth: 0);
                _infiniteUseText.text = "Infinite Use (F1)";
                _infiniteUseText.color = Color.cyan;
                _infiniteUseToggle.onValueChanged.AddListener(OnInfiniteUseToggled);
                
                // Set initial state from current service value (without triggering events)
                _infiniteUseToggle.SetIsOnWithoutNotify(Services.ItemDatabaseService.EnableInfiniteUse);
                UpdateInfiniteUseVisuals();
                
                // F4 God Mode Toggle Row
                GameObject godModeRow = UIFactory.CreateHorizontalGroup(_normalUIRoot, "GodModeRow", false, true, true, true, 5, new Vector4(2, 2, 2, 2));
                UIFactory.SetLayoutElement(godModeRow, minHeight: 30, flexibleHeight: 0);
                
                GameObject godModeToggleObj = UIFactory.CreateToggle(godModeRow, "GodModeToggle", out _godModeToggle, out _godModeText);
                UIFactory.SetLayoutElement(godModeToggleObj, minWidth: 25, minHeight: 25, flexibleWidth: 0);
                _godModeText.text = "God Mode (F4)";
                _godModeText.color = Color.yellow;
                _godModeToggle.onValueChanged.AddListener(OnGodModeToggled);
                
                // Set initial state (God Mode doesn't have a persistent state, so default to false)
                _godModeToggle.SetIsOnWithoutNotify(false);
                UpdateGodModeVisuals();
                
                // F6 Lock Sync Rate Toggle Row
                GameObject lockSyncRow = UIFactory.CreateHorizontalGroup(_normalUIRoot, "LockSyncRow", false, true, true, true, 5, new Vector4(2, 2, 2, 2));
                UIFactory.SetLayoutElement(lockSyncRow, minHeight: 30, flexibleHeight: 0);
                
                GameObject lockSyncToggleObj = UIFactory.CreateToggle(lockSyncRow, "LockSyncToggle", out _lockSyncRateToggle, out _lockSyncRateText);
                UIFactory.SetLayoutElement(lockSyncToggleObj, minWidth: 25, minHeight: 25, flexibleWidth: 0);
                _lockSyncRateText.text = "Lock Sync Rate (F6)";
                _lockSyncRateText.color = Color.magenta;
                _lockSyncRateToggle.onValueChanged.AddListener(OnLockSyncRateToggled);
                
                // Set initial state (Lock Sync Rate doesn't have a persistent state, so default to false)
                _lockSyncRateToggle.SetIsOnWithoutNotify(false);
                UpdateLockSyncRateVisuals();
                
                // Space after toggles
                UIFactory.CreateVerticalGroup(_normalUIRoot, "TogglesSpacer", false, false, true, true, 0, new Vector4(0, 10, 0, 10));
                
                // Add Crystals Button Row (following the established pattern)
                GameObject crystalsRow = UIFactory.CreateHorizontalGroup(_normalUIRoot, "CrystalsRow", false, true, true, true, 2, new Vector4(2, 2, 2, 2));
                UIFactory.SetLayoutElement(crystalsRow, minHeight: 30, flexibleHeight: 0);
                
                ButtonRef crystalsButton = UIFactory.CreateButton(crystalsRow, "AddCrystalsButton", "💎 Add Crystals");
                UIFactory.SetLayoutElement(crystalsButton.Component.gameObject, minWidth: 300, minHeight: 25, flexibleWidth: 1);
                crystalsButton.OnClick += OnAddCrystalsClicked;
                
                // Space after button
                UIFactory.CreateVerticalGroup(_normalUIRoot, "ButtonSpacer", false, false, true, true, 0, new Vector4(0, 10, 0, 10));
                
                // CURRENT INVENTORY ITEMS section header
                Text itemsLabel = UIFactory.CreateLabel(_normalUIRoot, "ItemsLabel", "📦 CURRENT INVENTORY ITEMS", TextAnchor.MiddleLeft);
                UIFactory.SetLayoutElement(itemsLabel.gameObject, minHeight: 25, flexibleHeight: 0);
                
                // Restore working item dropdown row
                GameObject itemRow = UIFactory.CreateHorizontalGroup(_normalUIRoot, "ItemRow", false, true, true, true, 2, new Vector4(2, 2, 2, 2));
                UIFactory.SetLayoutElement(itemRow, minHeight: 30, flexibleHeight: 0);
                
                Text itemDropLabel = UIFactory.CreateLabel(itemRow, "ItemDropLabel", "Item:");
                UIFactory.SetLayoutElement(itemDropLabel.gameObject, minWidth: 50, minHeight: 25);
                
                try
                {
                    GameObject itemDropdownObj = UIFactory.CreateDropdown(itemRow, "ItemDropdown", out _itemDropdown, "Select Item...", 14, null);
                    UIFactory.SetLayoutElement(itemDropdownObj, minWidth: 200, minHeight: 25, flexibleWidth: 1);
                }
                catch (Exception ex)
                {
                    MelonLogger.Error($"[AILimitGUI] Error creating item dropdown: {ex.Message}");
                    // Create a simple label as fallback
                    Text fallbackLabel = UIFactory.CreateLabel(itemRow, "ItemFallback", "Dropdown creation failed");
                    UIFactory.SetLayoutElement(fallbackLabel.gameObject, minWidth: 200, minHeight: 25, flexibleWidth: 1);
                }
                
                ButtonRef addItemBtn = UIFactory.CreateButton(itemRow, "AddItemBtn", "Add x999");
                UIFactory.SetLayoutElement(addItemBtn.Component.gameObject, minWidth: 70, minHeight: 25);
                addItemBtn.OnClick += AddSelectedItem;
                
                // Unlock All Items button row
                GameObject unlockItemsRow = UIFactory.CreateHorizontalGroup(_normalUIRoot, "UnlockItemsRow", false, true, true, true, 2, new Vector4(2, 2, 2, 2));
                UIFactory.SetLayoutElement(unlockItemsRow, minHeight: 30, flexibleHeight: 0);
                
                _unlockAllItemsBtn = UIFactory.CreateButton(unlockItemsRow, "UnlockAllItemsBtn", "🎁 UNLOCK ALL ITEMS (Loading...) - Adds 999x Each");
                UIFactory.SetLayoutElement(_unlockAllItemsBtn.Component.gameObject, minWidth: 350, minHeight: 25, flexibleWidth: 1);
                _unlockAllItemsBtn.OnClick += () => { 
                    ShowConfirmation(
                        "This will unlock ALL items in your inventory.\n\nAre you sure you want to continue?", 
                        UnlockAllItemsFromDatabase
                    ); 
                };
                
                // Key Items button row (below unlock all items)
                GameObject keyItemsRow = UIFactory.CreateHorizontalGroup(_normalUIRoot, "KeyItemsRow", false, true, true, true, 2, new Vector4(2, 2, 2, 2));
                UIFactory.SetLayoutElement(keyItemsRow, minHeight: 30, flexibleHeight: 0);
                
                _unlockKeyItemsBtn = UIFactory.CreateButton(keyItemsRow, "UnlockKeyItemsBtn", "🔑 UNLOCK KEY ITEMS (Loading...)");
                UIFactory.SetLayoutElement(_unlockKeyItemsBtn.Component.gameObject, minWidth: 350, minHeight: 25, flexibleWidth: 1);
                _unlockKeyItemsBtn.OnClick += () => { 
                    ShowConfirmation(
                        "This will unlock all key items (2000-9999 range).\n\n⚠️ WARNING: This may affect quest progression!\n\nThis cannot be undone.\n\nAre you sure?", 
                        () => _backPackService?.UnlockKeyItems(2000, 9999)
                    ); 
                };
                
                // Space
                UIFactory.CreateVerticalGroup(_normalUIRoot, "Spacer2", false, false, true, true, 0, new Vector4(0, 10, 0, 10));
                
                // ARMOR section  
                Text armorLabel = UIFactory.CreateLabel(_normalUIRoot, "ArmorLabel", "🛡️ ARMOR", TextAnchor.MiddleLeft);
                UIFactory.SetLayoutElement(armorLabel.gameObject, minHeight: 25, flexibleHeight: 0);
                
                // First armor row - Normal, Deluxe, and Secret
                GameObject armorRow1 = UIFactory.CreateHorizontalGroup(_normalUIRoot, "ArmorRow1", false, true, true, true, 2, new Vector4(2, 2, 2, 2));
                UIFactory.SetLayoutElement(armorRow1, minHeight: 30, flexibleHeight: 0);
                
                ButtonRef unlockNormalArmorBtn = UIFactory.CreateButton(armorRow1, "UnlockNormalArmorBtn", "🛡️ STANDARD (19)");
                UIFactory.SetLayoutElement(unlockNormalArmorBtn.Component.gameObject, minWidth: 100, minHeight: 25, flexibleWidth: 1);
                unlockNormalArmorBtn.OnClick += () => { 
                    ShowConfirmation(
                        "This will unlock all 19 STANDARD armor pieces.\n\nAre you sure you want to continue?", 
                        () => _backPackService?.UnlockAllNormalArmor()
                    ); 
                };
                
                ButtonRef unlockDeluxeArmorBtn = UIFactory.CreateButton(armorRow1, "UnlockDeluxeArmorBtn", "✨ DELUXE (19)");
                UIFactory.SetLayoutElement(unlockDeluxeArmorBtn.Component.gameObject, minWidth: 100, minHeight: 25, flexibleWidth: 1);
                unlockDeluxeArmorBtn.OnClick += () => { 
                    ShowConfirmation(
                        "This will unlock all 19 DELUXE armor pieces.\n\nAre you sure you want to continue?", 
                        () => _backPackService?.UnlockAllDeluxeArmor()
                    ); 
                };
                
                ButtonRef unlockSecretArmorBtn = UIFactory.CreateButton(armorRow1, "UnlockSecretArmorBtn", "🔐 SECRET (1)");
                UIFactory.SetLayoutElement(unlockSecretArmorBtn.Component.gameObject, minWidth: 100, minHeight: 25, flexibleWidth: 1);
                unlockSecretArmorBtn.OnClick += () => { 
                    ShowConfirmation(
                        "This will unlock the SECRET armor piece.\n\nAre you sure you want to continue?", 
                        () => _backPackService?.UnlockSecretArmor()
                    ); 
                };
                
                // Second armor row - Combined option
                GameObject armorRow2 = UIFactory.CreateHorizontalGroup(_normalUIRoot, "ArmorRow2", false, true, true, true, 2, new Vector4(2, 2, 2, 2));
                UIFactory.SetLayoutElement(armorRow2, minHeight: 30, flexibleHeight: 0);
                
                ButtonRef unlockAllArmorBtn = UIFactory.CreateButton(armorRow2, "UnlockAllArmorBtn", "🚀 ALL ARMOR (39 Total - Smart Discovery)");
                UIFactory.SetLayoutElement(unlockAllArmorBtn.Component.gameObject, minWidth: 300, minHeight: 25, flexibleWidth: 1);
                unlockAllArmorBtn.OnClick += () => { 
                    ShowConfirmation(
                        "This will unlock ALL 39 armor pieces using Smart Discovery.\n\nAre you sure you want to continue?", 
                        () => _backPackService?.UnlockAllArmor()
                    ); 
                };
                
                // Space
                UIFactory.CreateVerticalGroup(_normalUIRoot, "Spacer3", false, false, true, true, 0, new Vector4(0, 10, 0, 10));
                
                // HEADWEAR section  
                Text headwearLabel = UIFactory.CreateLabel(_normalUIRoot, "HeadwearLabel", "🎩 HEADWEAR", TextAnchor.MiddleLeft);
                UIFactory.SetLayoutElement(headwearLabel.gameObject, minHeight: 25, flexibleHeight: 0);
                
                // First headwear row - Normal and Enhanced
                GameObject headwearRow1 = UIFactory.CreateHorizontalGroup(_normalUIRoot, "HeadwearRow1", false, true, true, true, 2, new Vector4(2, 2, 2, 2));
                UIFactory.SetLayoutElement(headwearRow1, minHeight: 30, flexibleHeight: 0);
                
                ButtonRef unlockNormalHeadwearBtn = UIFactory.CreateButton(headwearRow1, "UnlockNormalHeadwearBtn", "🎩 STANDARD (26)");
                UIFactory.SetLayoutElement(unlockNormalHeadwearBtn.Component.gameObject, minWidth: 145, minHeight: 25, flexibleWidth: 1);
                unlockNormalHeadwearBtn.OnClick += () => { 
                    ShowConfirmation(
                        "This will unlock all 26 STANDARD headwear pieces.\n\nAre you sure you want to continue?", 
                        () => _backPackService?.UnlockAllNormalHeadwear()
                    ); 
                };
                
                ButtonRef unlockEnhancedHeadwearBtn = UIFactory.CreateButton(headwearRow1, "UnlockEnhancedHeadwearBtn", "✨ ENHANCED (24)");
                UIFactory.SetLayoutElement(unlockEnhancedHeadwearBtn.Component.gameObject, minWidth: 145, minHeight: 25, flexibleWidth: 1);
                unlockEnhancedHeadwearBtn.OnClick += () => { 
                    ShowConfirmation(
                        "This will unlock all 24 ENHANCED headwear pieces.\n\nAre you sure you want to continue?", 
                        () => _backPackService?.UnlockAllEnhancedHeadwear()
                    ); 
                };
                
                // Second headwear row - Combined option
                GameObject headwearRow2 = UIFactory.CreateHorizontalGroup(_normalUIRoot, "HeadwearRow2", false, true, true, true, 2, new Vector4(2, 2, 2, 2));
                UIFactory.SetLayoutElement(headwearRow2, minHeight: 30, flexibleHeight: 0);
                
                ButtonRef unlockAllHeadwearBtn = UIFactory.CreateButton(headwearRow2, "UnlockAllHeadwearBtn", "🚀 ALL HEADWEAR (50 Total - Smart Discovery)");
                UIFactory.SetLayoutElement(unlockAllHeadwearBtn.Component.gameObject, minWidth: 300, minHeight: 25, flexibleWidth: 1);
                unlockAllHeadwearBtn.OnClick += () => { 
                    ShowConfirmation(
                        "This will unlock ALL 50 headwear pieces using Smart Discovery.\n\nAre you sure you want to continue?", 
                        () => _backPackService?.UnlockAllHeadwear()
                    ); 
                };
                
                // Space
                UIFactory.CreateVerticalGroup(_normalUIRoot, "Spacer4", false, false, true, true, 0, new Vector4(0, 10, 0, 10));
                
                // WEAPONS section  
                Text weaponsLabel = UIFactory.CreateLabel(_normalUIRoot, "WeaponsLabel", "⚔️ WEAPONS", TextAnchor.MiddleLeft);
                UIFactory.SetLayoutElement(weaponsLabel.gameObject, minHeight: 25, flexibleHeight: 0);
                
                // Weapons buttons row - two buttons for comparison
                GameObject weaponsRow = UIFactory.CreateHorizontalGroup(_normalUIRoot, "WeaponsRow", false, true, true, true, 2, new Vector4(2, 2, 2, 2));
                UIFactory.SetLayoutElement(weaponsRow, minHeight: 30, flexibleHeight: 0);
                //  think about re-enabling this button later - it gives you an instance of each wepon for each level
                // ButtonRef unlockAllWeaponsBtn = UIFactory.CreateButton(weaponsRow, "UnlockAllWeaponsBtn", "⚔️ ALL WEAPONS (1-500)");
                // UIFactory.SetLayoutElement(unlockAllWeaponsBtn.Component.gameObject, minWidth: 145, minHeight: 25, flexibleWidth: 1);
                // unlockAllWeaponsBtn.OnClick += () => { _backPackService?.UnlockAllWeapons(); };
                
                ButtonRef unlockMaxWeaponsBtn = UIFactory.CreateButton(weaponsRow, "UnlockMaxWeaponsBtn", "✨ MAX LEVEL (32/32)");
                UIFactory.SetLayoutElement(unlockMaxWeaponsBtn.Component.gameObject, minWidth: 145, minHeight: 25, flexibleWidth: 1);
                unlockMaxWeaponsBtn.OnClick += () => { 
                    ShowConfirmation(
                        "This will unlock all 32 MAX LEVEL weapons.\n\nAre you sure you want to continue?", 
                        () => _backPackService?.UnlockAllMaxLevelWeapons()
                    ); 
                };
                
                // Space
                UIFactory.CreateVerticalGroup(_normalUIRoot, "Spacer5", false, false, true, true, 0, new Vector4(0, 10, 0, 10));
                
                // MAGIC section  
                Text magicLabel = UIFactory.CreateLabel(_normalUIRoot, "MagicLabel", "🪄 MAGIC", TextAnchor.MiddleLeft);
                UIFactory.SetLayoutElement(magicLabel.gameObject, minHeight: 25, flexibleHeight: 0);
                
                // Simple magic buttons row
                GameObject magicRow = UIFactory.CreateHorizontalGroup(_normalUIRoot, "MagicRow", false, true, true, true, 2, new Vector4(2, 2, 2, 2));
                UIFactory.SetLayoutElement(magicRow, minHeight: 30, flexibleHeight: 0);
                
                ButtonRef unlockAllMagicBtn = UIFactory.CreateButton(magicRow, "UnlockAllMagicBtn", "🔮 UNLOCK ALL MAGIC (18/18)");
                UIFactory.SetLayoutElement(unlockAllMagicBtn.Component.gameObject, minWidth: 300, minHeight: 25, flexibleWidth: 1);
                unlockAllMagicBtn.OnClick += () => { 
                    ShowConfirmation(
                        "This will unlock all 18 magic spells.\n\nAre you sure you want to continue?", 
                        () => _backPackService?.UnlockAllMaxLevelMagic()
                    ); 
                };
                
                // Space
                UIFactory.CreateVerticalGroup(_normalUIRoot, "Spacer6", false, false, true, true, 0, new Vector4(0, 10, 0, 10));
                
                // NUCLEUS section  
                Text nucleusLabel = UIFactory.CreateLabel(_normalUIRoot, "NucleusLabel", "💎 NUCLEUS", TextAnchor.MiddleLeft);
                UIFactory.SetLayoutElement(nucleusLabel.gameObject, minHeight: 25, flexibleHeight: 0);
                
                // Simple nucleus buttons row
                GameObject nucleusRow = UIFactory.CreateHorizontalGroup(_normalUIRoot, "NucleusRow", false, true, true, true, 2, new Vector4(2, 2, 2, 2));
                UIFactory.SetLayoutElement(nucleusRow, minHeight: 30, flexibleHeight: 0);
                
                ButtonRef unlockAllNucleusBtn = UIFactory.CreateButton(nucleusRow, "UnlockAllNucleusBtn", "💎 UNLOCK ALL NUCLEUS (13/13)");
                UIFactory.SetLayoutElement(unlockAllNucleusBtn.Component.gameObject, minWidth: 300, minHeight: 25, flexibleWidth: 1);
                unlockAllNucleusBtn.OnClick += () => { 
                    ShowConfirmation(
                        "This will unlock all 13 nucleus items.\n\nAre you sure you want to continue?", 
                        () => _backPackService?.UnlockAllNucleus()
                    ); 
                };
                
                // Space
                UIFactory.CreateVerticalGroup(_normalUIRoot, "Spacer7", false, false, true, true, 0, new Vector4(0, 10, 0, 10));
                
                // FAST TRAVEL section  
                Text fastTravelLabel = UIFactory.CreateLabel(_normalUIRoot, "FastTravelLabel", "🚀 FAST TRAVEL", TextAnchor.MiddleLeft);
                UIFactory.SetLayoutElement(fastTravelLabel.gameObject, minHeight: 25, flexibleHeight: 0);
                
                // Fast travel button row
                GameObject fastTravelRow = UIFactory.CreateHorizontalGroup(_normalUIRoot, "FastTravelRow", false, true, true, true, 2, new Vector4(2, 2, 2, 2));
                UIFactory.SetLayoutElement(fastTravelRow, minHeight: 30, flexibleHeight: 0);
                
                ButtonRef unlockAllTransferBtn = UIFactory.CreateButton(fastTravelRow, "UnlockAllTransferBtn", "🚀 UNLOCK ALL FAST TRAVEL");
                UIFactory.SetLayoutElement(unlockAllTransferBtn.Component.gameObject, minWidth: 300, minHeight: 25, flexibleWidth: 1);
                unlockAllTransferBtn.OnClick += () => { 
                    ShowConfirmation(
                        "This will unlock ALL fast travel points including DLC/test areas.\n\n⚠️ WARNING: DLC areas may cause black screens or crashes!\n\nAre you sure you want to continue?", 
                        () => _cheatService?.UnlockAllTransfer()
                    ); 
                };
                
                // Space
                UIFactory.CreateVerticalGroup(_normalUIRoot, "Spacer8", false, false, true, true, 0, new Vector4(0, 10, 0, 10));
                
                // Space
                UIFactory.CreateVerticalGroup(_normalUIRoot, "Spacer9", false, false, true, true, 0, new Vector4(0, 10, 0, 10));
                
                // SEALS section - COMMENTED OUT (destructive to inventory UI)
                /*
                Text sealsLabel = UIFactory.CreateLabel(_normalUIRoot, "SealsLabel", "🏺 SEALS", TextAnchor.MiddleLeft);
                UIFactory.SetLayoutElement(sealsLabel.gameObject, minHeight: 25, flexibleHeight: 0);
                
                // Simple seals buttons row
                GameObject sealsRow = UIFactory.CreateHorizontalGroup(_normalUIRoot, "SealsRow", false, true, true, true, 2, new Vector4(2, 2, 2, 2));
                UIFactory.SetLayoutElement(sealsRow, minHeight: 30, flexibleHeight: 0);
                
                ButtonRef unlockAllSealsBtn = UIFactory.CreateButton(sealsRow, "UnlockAllSealsBtn", "🏺 UNLOCK ALL SEALS (1-300 Range)");
                UIFactory.SetLayoutElement(unlockAllSealsBtn.Component.gameObject, minWidth: 300, minHeight: 25, flexibleWidth: 1);
                unlockAllSealsBtn.OnClick += () => { _backPackService?.UnlockAllSeals(); };
                
                // Space
                UIFactory.CreateVerticalGroup(_normalUIRoot, "Spacer8", false, false, true, true, 0, new Vector4(0, 20, 0, 20));
                */
                
                // Quick actions section removed - all actions are quick access via organized sections above
                
                // Set active by default first
                this.SetActive(true);
                
                // Don't call RefreshLists() here - constructor timing issue
                // RefreshLists() will be called when refresh button is clicked or GUI is opened
                
                MelonLogger.Msg("[AILimitGUI] Normal UI constructed successfully!");
        }
        
        private void CreateConfirmationUI()
        {
            // Create container for confirmation UI (initially hidden)
            _confirmationUIRoot = UIFactory.CreateVerticalGroup(ContentRoot, "ConfirmationUI", false, false, true, true, 20, new Vector4(20, 20, 20, 20));
            UIFactory.SetLayoutElement(_confirmationUIRoot, flexibleWidth: 9999, flexibleHeight: 9999);
            
            // Center the confirmation content
            GameObject centerContainer = UIFactory.CreateVerticalGroup(_confirmationUIRoot, "CenterContainer", false, false, true, true, 20, new Vector4(50, 50, 50, 50));
            UIFactory.SetLayoutElement(centerContainer, flexibleWidth: 9999, flexibleHeight: 9999);
            
            // Add flexible space at top to center content
            UIFactory.CreateVerticalGroup(centerContainer, "TopSpacer", false, false, true, true, 0, new Vector4(0, 0, 0, 0));
            
            // Confirmation message
            Text confirmMessage = UIFactory.CreateLabel(centerContainer, "ConfirmMessage", "Are you sure?", TextAnchor.MiddleCenter, Color.white, true, 18);
            UIFactory.SetLayoutElement(confirmMessage.gameObject, minHeight: 60, flexibleWidth: 9999);
            
            // Store reference to update text later
            _confirmationMessageText = confirmMessage;
            
            // Danger warning text
            Text dangerWarning = UIFactory.CreateLabel(centerContainer, "DangerWarning", "⚠️ This Cannot be undone", TextAnchor.MiddleCenter, Color.red, true, 14);
            UIFactory.SetLayoutElement(dangerWarning.gameObject, minHeight: 30, flexibleWidth: 9999);
            
            // Button row - centered with proper spacing
            GameObject buttonRow = UIFactory.CreateHorizontalGroup(centerContainer, "ButtonRow", false, false, true, true, 15, new Vector4(0, 20, 0, 20));
            UIFactory.SetLayoutElement(buttonRow, minHeight: 50, flexibleWidth: 9999);
            
            // Add flexible space to center buttons
            GameObject leftSpacer = UIFactory.CreateUIObject("LeftSpacer", buttonRow);
            UIFactory.SetLayoutElement(leftSpacer, flexibleWidth: 9999);
            
            // Yes button (darker green for better contrast) - fixed width, no stretching
            ButtonRef yesButton = UIFactory.CreateButton(buttonRow, "YesButton", "Yes", new Color(0.1f, 0.6f, 0.1f)); // Darker green
            UIFactory.SetLayoutElement(yesButton.Component.gameObject, minWidth: 120, minHeight: 40, flexibleWidth: 0);
            yesButton.OnClick += OnConfirmYes;
            
            // No button (default UniverseLib style to match unlock buttons) - fixed width, no stretching  
            ButtonRef noButton = UIFactory.CreateButton(buttonRow, "NoButton", "No");
            UIFactory.SetLayoutElement(noButton.Component.gameObject, minWidth: 120, minHeight: 40, flexibleWidth: 0);
            noButton.OnClick += OnConfirmNo;
            
            // Add flexible space to center buttons
            GameObject rightSpacer = UIFactory.CreateUIObject("RightSpacer", buttonRow);
            UIFactory.SetLayoutElement(rightSpacer, flexibleWidth: 9999);
            
            // Add flexible space at bottom to center content
            UIFactory.CreateVerticalGroup(centerContainer, "BottomSpacer", false, false, true, true, 0, new Vector4(0, 0, 0, 0));
            
            // Hide confirmation UI by default
            _confirmationUIRoot.SetActive(false);
            
            MelonLogger.Msg("[AILimitGUI] Confirmation UI constructed successfully!");
        }
        
        private void ShowConfirmation(string message, System.Action action)
        {
            _confirmationMessage = message;
            _pendingAction = action;
            _showingConfirmation = true;
            
            // Update message text
            if (_confirmationMessageText != null)
            {
                _confirmationMessageText.text = message;
            }
            
            // Swap UI visibility - React-style conditional rendering!
            _normalUIRoot?.SetActive(false);
            _confirmationUIRoot?.SetActive(true);
            
            MelonLogger.Msg($"[AILimitGUI] Showing confirmation: {message}");
        }
        
        private void ShowNormalUI()
        {
            _showingConfirmation = false;
            _pendingAction = null;
            _confirmationMessage = "";
            
            // Swap UI visibility back to normal
            _confirmationUIRoot?.SetActive(false);
            _normalUIRoot?.SetActive(true);
            
            MelonLogger.Msg("[AILimitGUI] Showing normal UI");
        }
        
        private void OnConfirmYes()
        {
            // Unity Explorer pattern: Clear UI focus
            EventSystemHelper.SetSelectedGameObject(null);
            
            MelonLogger.Msg("[AILimitGUI] User confirmed action");
            
            // Execute the pending action
            _pendingAction?.Invoke();
            
            // Return to normal UI
            ShowNormalUI();
        }
        
        private void OnConfirmNo()
        {
            // Unity Explorer pattern: Clear UI focus
            EventSystemHelper.SetSelectedGameObject(null);
            
            MelonLogger.Msg("[AILimitGUI] User cancelled action");
            
            // Just return to normal UI without executing action
            ShowNormalUI();
        }
        
        public void RefreshLists()
        {
            try
            {
                MelonLogger.Msg("[AILimitGUI] RefreshLists() - Entry point");
                
                if (_backPackService == null)
                {
                    MelonLogger.Error("[AILimitGUI] _backPackService is NULL!");
                    return;
                }
                
                // Check if BackPackManager is available
                if (!_backPackService.IsBackPackManagerAvailable)
                {
                    _backPackService.TryFindBackPackManager();
                    
                    if (!_backPackService.IsBackPackManagerAvailable)
                    {
                        MelonLogger.Msg("[AILimitGUI] BackPackManager not available yet - will retry when opened");
                        _items.Clear();
                        UpdateItemDropdown();
                        return;
                    }
                }
                
                // Get items from BackPackService
                var discoveredItems = _backPackService.GetItems();
                _items = discoveredItems.ToList();
                
                // Update item dropdown
                UpdateItemDropdown();
                
                MelonLogger.Msg($"[AILimitGUI] Refreshed: {_items.Count} items");
            }
            catch (Exception e)
            {
                MelonLogger.Error($"[AILimitGUI] Error refreshing lists: {e.Message}");
                _items.Clear();
                UpdateItemDropdown();
            }
        }
        
        private void UpdateItemDropdown()
        {
            if (_itemDropdown == null) 
            {
                MelonLogger.Error("[AILimitGUI] _itemDropdown is NULL!");
                return;
            }
            
            _itemDropdown.options.Clear();
            
            // Get items from database, filtering out key items (2000+) and debug variants (10000+)
            var allDatabaseItems = Services.ItemDatabaseService.GetAllItemsFromDatabase()
                .Where(item => item.id < 2000) // Filter out key items (2000+) and debug variants (10000+) - prevents quest breaking
                .OrderBy(item => item.id) // Sort by ID for better organization
                .ToList();
            
            if (allDatabaseItems.Count > 0)
            {
                foreach (var item in allDatabaseItems)
                {
                    _itemDropdown.options.Add(new Dropdown.OptionData($"{item.name} (ID: {item.id})"));
                }
                _itemDropdown.value = 0;
                _itemDropdown.RefreshShownValue();
                
                // Update the unlock all button text with actual count
                if (_unlockAllItemsBtn != null)
                {
                    _unlockAllItemsBtn.ButtonText.text = $"🎁 UNLOCK ALL ITEMS ({allDatabaseItems.Count} Real Items) - Adds 999x Each";
                }
                
                MelonLogger.Msg($"[AILimitGUI] Added {allDatabaseItems.Count} items from complete database to dropdown");
            }
            else
            {
                _itemDropdown.options.Add(new Dropdown.OptionData($"Database unavailable - BackPackManager: {_backPackService.IsBackPackManagerAvailable}"));
                _itemDropdown.value = 0;
                _itemDropdown.RefreshShownValue();
                MelonLogger.Msg("[AILimitGUI] Database unavailable - added placeholder");
            }
            
            // Update key items button text with count
            UpdateKeyItemsButton();
        }
        
        private void UpdateKeyItemsButton()
        {
            if (_unlockKeyItemsBtn == null) return;
            
            try
            {
                // Get key items count (2000-9999 range, excluding 10k+ debug items)
                var keyItems = Services.ItemDatabaseService.GetAllItemsIncludingKeyItems()
                    .Where(item => item.id >= 2000 && item.id < 10000)
                    .ToList();
                
                _unlockKeyItemsBtn.ButtonText.text = $"🔑 UNLOCK KEY ITEMS ({keyItems.Count})";
                
                MelonLogger.Msg($"[AILimitGUI] Updated key items button: {keyItems.Count} key items found");
            }
            catch (Exception ex)
            {
                _unlockKeyItemsBtn.ButtonText.text = "🔑 UNLOCK KEY ITEMS (Error)";
                MelonLogger.Error($"[AILimitGUI] Error updating key items button: {ex.Message}");
            }
        }
        
        private void AddSelectedItem()
        {
            if (_itemDropdown == null)
            {
                MelonLogger.Warning("[AILimitGUI] Dropdown is null");
                return;
            }
            
            // Get complete database items (filtered, same as dropdown)
            var allDatabaseItems = Services.ItemDatabaseService.GetAllItemsFromDatabase()
                .Where(item => item.id < 10000) // Filter out debug/NG+ variants
                .OrderBy(item => item.id) // Sort by ID for better organization
                .ToList();
            
            if (allDatabaseItems.Count == 0)
            {
                MelonLogger.Warning("[AILimitGUI] No items in database");
                return;
            }
            
            int dropdownValue = _itemDropdown.value;
            
            if (dropdownValue < 0 || dropdownValue >= allDatabaseItems.Count)
            {
                MelonLogger.Warning($"[AILimitGUI] Invalid dropdown value {dropdownValue} for {allDatabaseItems.Count} items");
                return;
            }
            
            var selectedItem = allDatabaseItems[dropdownValue];
            MelonLogger.Msg($"[AILimitGUI] Selected item: ID {selectedItem.id}, Name '{selectedItem.name}'");
            _backPackService.AddItem(selectedItem.id, 999, selectedItem.name);
        }
        
        /// <summary>
        /// Handle toggle state change from GUI checkbox
        /// </summary>
        private void OnInfiniteUseToggled(bool isOn)
        {
            // Unity Explorer pattern: Clear UI focus to prevent input conflicts
            EventSystemHelper.SetSelectedGameObject(null);
            
            // Ignore events triggered by our own code updates
            if (_isUpdatingToggleFromCode)
            {
                MelonLogger.Msg($"[DEBUG] Ignoring toggle event from code update");
                return;
            }
            
            MelonLogger.Msg($"[DEBUG] Processing user toggle event: {isOn}");
            
            // Update the service state
            Services.ItemDatabaseService.EnableInfiniteUse = isOn;
            
            // Apply the change to all items
            Services.ItemDatabaseService.SetInfiniteUseForAllItems(isOn);
            
            // Update visual indicator
            UpdateInfiniteUseVisuals();
            
            // Log the change
            MelonLogger.Msg($"🎯 Infinite Use: {(isOn ? "ENABLED" : "DISABLED")} via GUI toggle");
        }
        
        /// <summary>
        /// Update visual indicators for infinite use state
        /// </summary>
        private void UpdateInfiniteUseVisuals()
        {
            if (_infiniteUseText == null) return;
            
            bool isEnabled = Services.ItemDatabaseService.EnableInfiniteUse;
            _infiniteUseText.color = isEnabled ? Color.green : Color.cyan;
            _infiniteUseText.text = isEnabled ? "✅ Infinite Use (F1)" : "Infinite Use (F1)";
        }
        
        /// <summary>
        /// Handle God Mode toggle state change from GUI checkbox
        /// </summary>
        private void OnGodModeToggled(bool isOn)
        {
            // Unity Explorer pattern: Clear UI focus to prevent input conflicts
            EventSystemHelper.SetSelectedGameObject(null);
            
            // Ignore events triggered by our own code updates
            if (_isUpdatingGodModeFromCode)
            {
                MelonLogger.Msg($"[DEBUG] Ignoring God Mode toggle event from code update");
                return;
            }
            
            MelonLogger.Msg($"[DEBUG] Processing user God Mode toggle event: {isOn}");
            
            // God Mode is a toggle command, so we call it regardless of current state
            // The game handles the actual toggle logic internally
            _cheatService.ToggleGodMode();
            
            // Update visual indicator
            UpdateGodModeVisuals();
            
            // Log the change
            MelonLogger.Msg($"🛡️ God Mode: {(isOn ? "ACTIVATED" : "DEACTIVATED")} via GUI toggle");
        }
        
        /// <summary>
        /// Update visual indicators for God Mode state
        /// </summary>
        private void UpdateGodModeVisuals()
        {
            if (_godModeText == null) return;
            
            bool isEnabled = _godModeToggle?.isOn ?? false;
            _godModeText.color = isEnabled ? Color.red : Color.yellow;
            _godModeText.text = isEnabled ? "🛡️ God Mode (F4)" : "God Mode (F4)";
        }
        
        /// <summary>
        /// Handle Lock Sync Rate toggle state change from GUI checkbox
        /// </summary>
        private void OnLockSyncRateToggled(bool isOn)
        {
            // Unity Explorer pattern: Clear UI focus to prevent input conflicts
            EventSystemHelper.SetSelectedGameObject(null);
            
            // Ignore events triggered by our own code updates
            if (_isUpdatingLockSyncFromCode)
            {
                MelonLogger.Msg($"[DEBUG] Ignoring Lock Sync Rate toggle event from code update");
                return;
            }
            
            MelonLogger.Msg($"[DEBUG] Processing user Lock Sync Rate toggle event: {isOn}");
            
            // Lock Sync Rate is a toggle command, so we call it regardless of current state
            // The game handles the actual toggle logic internally
            _cheatService.LockSyncRate();
            
            // Update visual indicator
            UpdateLockSyncRateVisuals();
            
            // Log the change
            MelonLogger.Msg($"⚡ Lock Sync Rate: {(isOn ? "ACTIVATED" : "DEACTIVATED")} via GUI toggle");
        }
        
        /// <summary>
        /// Update visual indicators for Lock Sync Rate state
        /// </summary>
        private void UpdateLockSyncRateVisuals()
        {
            if (_lockSyncRateText == null) return;
            
            bool isEnabled = _lockSyncRateToggle?.isOn ?? false;
            _lockSyncRateText.color = isEnabled ? Color.cyan : Color.magenta;
            _lockSyncRateText.text = isEnabled ? "⚡ Lock Sync Rate (F6)" : "Lock Sync Rate (F6)";
        }
        
        /// <summary>
        /// Call this from external code (F1 hotkey) to sync GUI with hotkey changes
        /// </summary>
        public void SyncInfiniteUseToggle()
        {
            if (_infiniteUseToggle != null)
            {
                MelonLogger.Msg($"[DEBUG] Syncing toggle from F1 hotkey to: {Services.ItemDatabaseService.EnableInfiniteUse}");
                
                // Prevent our event handler from firing during this update
                _isUpdatingToggleFromCode = true;
                
                try
                {
                    // Set toggle state without triggering the event (to avoid infinite loop)
                    _infiniteUseToggle.SetIsOnWithoutNotify(Services.ItemDatabaseService.EnableInfiniteUse);
                    UpdateInfiniteUseVisuals();
                }
                finally
                {
                    // Always reset the flag
                    _isUpdatingToggleFromCode = false;
                }
            }
        }
        
        /// <summary>
        /// Call this from external code (F4 hotkey) to sync GUI with hotkey changes
        /// </summary>
        public void SyncGodModeToggle()
        {
            if (_godModeToggle != null)
            {
                MelonLogger.Msg($"[DEBUG] Syncing God Mode toggle from F4 hotkey");
                
                // Prevent our event handler from firing during this update
                _isUpdatingGodModeFromCode = true;
                
                try
                {
                    // Toggle the current state (since God Mode is a toggle command)
                    bool newState = !_godModeToggle.isOn;
                    _godModeToggle.SetIsOnWithoutNotify(newState);
                    UpdateGodModeVisuals();
                }
                finally
                {
                    // Always reset the flag
                    _isUpdatingGodModeFromCode = false;
                }
            }
        }
        
        /// <summary>
        /// Call this from external code (F6 hotkey) to sync GUI with hotkey changes
        /// </summary>
        public void SyncLockSyncRateToggle()
        {
            if (_lockSyncRateToggle != null)
            {
                MelonLogger.Msg($"[DEBUG] Syncing Lock Sync Rate toggle from F6 hotkey");
                
                // Prevent our event handler from firing during this update
                _isUpdatingLockSyncFromCode = true;
                
                try
                {
                    // Toggle the current state (since Lock Sync Rate is a toggle command)
                    bool newState = !_lockSyncRateToggle.isOn;
                    _lockSyncRateToggle.SetIsOnWithoutNotify(newState);
                    UpdateLockSyncRateVisuals();
                }
                finally
                {
                    // Always reset the flag
                    _isUpdatingLockSyncFromCode = false;
                }
            }
        }
        
        /// <summary>
        /// Reapply god mode if the toggle is still on (called on scene changes)
        /// Simple approach: let it toggle multiple times, just keep our UI in sync
        /// </summary>
        public void ReapplyGodModeIfNeeded()
        {
            if (_godModeToggle != null && _godModeToggle.isOn)
            {
                MelonLogger.Msg("🔄 Scene changed - reapplying God Mode to maintain state");
                _cheatService.ToggleGodMode();
                
                // After calling the cheat, sync our toggle to match whatever happened
                // This ensures our UI stays in sync even if called multiple times
                SyncGodModeToggle();
            }
        }
        
        /// <summary>
        /// Handle Add Crystals button click
        /// </summary>
        private void OnAddCrystalsClicked()
        {
            // Unity Explorer pattern: Clear UI focus to prevent input conflicts
            EventSystemHelper.SetSelectedGameObject(null);
            
            MelonLogger.Msg($"[DEBUG] Processing Add Crystals button click");
            
            // Call the same method as F3 hotkey
            _cheatService.AddCashCheat();
            
            MelonLogger.Msg($"💎 Crystals added via GUI button!");
        }
        
        
        /// <summary>
        /// Unlock all items from database using the existing BackPackService instance
        /// </summary>
        private void UnlockAllItemsFromDatabase()
        {
            try
            {
                MelonLogger.Msg("🎁 === UNLOCKING ALL ITEMS FROM COMPLETE DATABASE ===");
                
                var allItems = Services.ItemDatabaseService.GetAllItemsFromDatabase(); // Discovery only
                var filteredItems = allItems.Where(item => item.id < 2000).ToList(); // Filter out key items (2000+) and debug variants - prevents quest breaking
                
                if (filteredItems.Count == 0)
                {
                    MelonLogger.Warning("❌ No items found in database");
                    return;
                }
                
                if (_backPackService == null || !_backPackService.IsBackPackManagerAvailable)
                {
                    MelonLogger.Error("BackPackManager not available for UnlockAllItemsFromDatabase");
                    return;
                }
                
                MelonLogger.Msg($"📦 Adding 999x each of {filteredItems.Count} items to inventory...");
                int successCount = 0;
                
                foreach (var item in filteredItems)
                {
                    try
                    {
                        // Use suppressLogging=true to avoid spam, we'll log summary instead
                        _backPackService.AddItem(item.id, 999, item.name, suppressLogging: true);
                        successCount++;
                        
                        // Log progress every 25 items to show it's working
                        if (successCount % 25 == 0)
                        {
                            MelonLogger.Msg($"📦 Progress: {successCount}/{filteredItems.Count} items added...");
                        }
                    }
                    catch (Exception ex)
                    {
                        MelonLogger.Warning($"Failed to add item {item.id} ({item.name}): {ex.Message}");
                    }
                }
                
                MelonLogger.Msg($"✅ Successfully added {successCount}/{filteredItems.Count} items to inventory!");
                MelonLogger.Msg("🔄 This should refresh your dropdown with all available items!");
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error in UnlockAllItemsFromDatabase: {ex.Message}");
            }
        }
    }
}
