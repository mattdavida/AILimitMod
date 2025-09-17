# AI Limit Mod - Complete Cheat Suite

A comprehensive modding framework for **AI Limit** featuring a professional GUI interface, complete item database access, equipment unlocks, and advanced cheat functionality.

![AI Limit Mod GUI](https://img.shields.io/badge/Version-1.0.0-blue) ![Platform](https://img.shields.io/badge/Platform-PC-green) ![Framework](https://img.shields.io/badge/Framework-MelonLoader-orange)

## 🎮 Features Overview

### Core Cheats
- **🎯 Infinite Use (F1)** - All consumable items become infinite
- **🛡️ God Mode (F4)** - Complete invincibility toggle
- **💰 Add Cash (F3)** - Instant money boost
- **⚡ Lock Sync Rate (F6)** - Maximum confidence/sync rate permanently

### Equipment Systems
- **🛡️ Armor Unlocks** - Standard (19), Deluxe (19), Secret (1) armor pieces
- **🎩 Headwear Collection** - Standard (26), Enhanced (24) headpieces  
- **⚔️ Weapons** - Max level weapons (32/32 progression)
- **✨ Magic System** - Complete spell unlock (18/18)
- **🔮 Nucleus System** - All nucleus items (13/13)

### Advanced Features
- **📦 Complete Item Database** - Access to all 122+ game items
- **🚀 Fast Travel** - Unlock all travel points instantly
- **🎒 Smart Item Management** - Add specific quantities with dropdown selection
- **🔍 Equipment Discovery** - Find hidden/undocumented items like "Casual Blader Suit"

## 🚀 Installation

### Requirements
- **AI Limit** (Steam version)
- **MelonLoader** (latest version) - [Download here](https://melonloader.co/download)

### Setup Instructions
1. Install MelonLoader to your AI Limit game directory
2. Download the mod files:
   - `AILimitMod.dll`
   - `UniverseLib.Il2Cpp.Interop.dll`
3. Place both files in: `<Game Directory>/Mods/`
4. Launch the game
5. Press **F8** to open the mod GUI

## 🎮 Controls & Usage

### Hotkeys
| Key | Function | Description |
|-----|----------|-------------|
| **F1** | Infinite Use | Toggle infinite consumable items |
| **F3** | Add Cash | Instant money boost |
| **F4** | God Mode | Toggle invincibility |
| **F6** | Lock Sync Rate | Lock confidence at 100% |
| **F8** | Toggle GUI | Show/hide mod interface |

### GUI Interface
The mod features a professional Unity Explorer-style interface with:

- **Mod Controls** - Toggle core cheats with visual feedback
- **Item Management** - Dropdown selection with quantity control
- **Equipment Categories** - Organized unlock buttons for all gear types
- **Smart Discovery** - Automatic detection of available items/equipment

## 🛠️ Technical Features

### Architecture
- **Service-Based Design** - Modular services for different game systems
- **Il2Cpp Integration** - Direct game memory access for reliable functionality  
- **UniverseLib GUI** - Professional interface framework
- **Reflection-Based Discovery** - Dynamic game data exploration

### Advanced Capabilities
- **Complete Database Access** - Full Config.Item, Config.Body, Config.Headwear systems
- **Hidden Content Discovery** - Finds undocumented items and equipment
- **Safe Quest Integration** - Filters out quest-breaking items automatically
- **Scene Persistence** - Maintains cheat states across level transitions

## 📊 Discovered Content

The mod has uncovered several hidden/undocumented items:

### Secret Equipment
- **Casual Blader Suit** (DefineId: 2, UniqueId: 4)
  - 70 Physical/70 Electricity Defense
  - 50 Fire/50 Shatter Defense  
  - Complete lore description about Blader transformation
  - Not documented anywhere online

### Item Categories
- **1-999**: Consumables & Materials (player obtainable)
- **1000-1999**: Goods & Collectibles (lore items)
- **2000+**: Key Items (filtered to prevent quest breaking)

## 🔧 Development

### Project Structure
```
AILimitMod/
├── AILimitMod.cs           # Main mod entry point
├── Services/               # Game system services
│   ├── BackPackService.cs  # Inventory management
│   ├── CheatCommandService.cs # Developer commands
│   ├── ItemDatabaseService.cs # Complete item database
│   └── PlayerMeshService.cs   # Player model access
├── GUI/
│   └── GUIManager.cs       # Unity Explorer-style interface
└── Core/
    ├── RuntimeInitSearchProvider.cs
    └── ToastSystem.cs      # Notification system
```

### Key Technologies
- **MelonLoader Framework** - Mod loading and lifecycle
- **Il2CppInterop** - Native game integration
- **UniverseLib** - GUI framework and utilities
- **Reflection APIs** - Dynamic game data access

## 🎯 Usage Examples

### Basic Cheats
1. Press **F8** to open GUI
2. Click "Infinite Use (F1)" to enable infinite consumables
3. Use "God Mode (F4)" for invincibility
4. "Add Crystals" for instant currency

### Equipment Unlocks
1. Navigate to ARMOR section
2. Click "ALL ARMOR (39 Total - Smart Discovery)" 
3. All armor pieces instantly unlock
4. Repeat for HEADWEAR, WEAPONS, etc.

### Item Management
1. Use "CURRENT INVENTORY ITEMS" dropdown
2. Select specific item (e.g., "Life Dew")
3. Click "Add x999" for large quantities
4. Or use "UNLOCK ALL ITEMS" for everything

## 🔍 Advanced Features

### Smart Discovery System
The mod automatically discovers and categorizes all game content:
- Scans complete Config database
- Identifies item types and categories  
- Filters quest-critical items for safety
- Provides rich metadata for each item

### Hidden Developer Commands
Access to internal cheat commands:
- `WhosYourDaddySecond` - True invincibility
- `LockPlayerConfidence` - Maximum sync rate
- `UnlockAllTransfer` - All fast travel points
- `IHaveItAll` - Complete item collection

## 🛡️ Safety Features

- **Quest Protection** - Filters items that could break progression
- **State Persistence** - Maintains settings across scenes
- **Error Handling** - Graceful failure recovery
- **Confirmation Dialogs** - Prevents accidental operations

## 📈 Statistics

- **122+ Items** in complete database
- **39 Armor Pieces** (including 1 secret)
- **50 Headwear Items** across all categories
- **32 Weapon Levels** with max progression
- **18 Magic Spells** fully unlocked
- **13 Nucleus Items** complete collection

## 🤝 Contributing

This mod represents advanced reverse engineering of AI Limit's internal systems. The codebase demonstrates:

- Professional C# architecture patterns
- Advanced Il2Cpp interop techniques
- Complete Unity game system integration
- Comprehensive error handling and logging

## 📄 License

This project is for educational and personal use. Respect the original game's terms of service.

## 🔗 Links

- [MelonLoader Framework](https://melonloader.co/)
- [UniverseLib Documentation](https://github.com/sinai-dev/UniverseLib)
- [AI Limit on Steam](https://store.steampowered.com/app/2264050/AI_LIMIT/)

---

**Note**: This mod provides complete access to AI Limit's systems while maintaining game stability and progression safety. All features are thoroughly tested and documented.
