# 🔧 AI Limit Mod - Refactoring Roadmap

> **Philosophy**: Ship working code first, refactor for maintainability later.  
> **Inspiration**: Silksong mod (30k downloads) - users care about functionality, not code beauty.  
> **Goal**: Clean up tech debt when energy/time allows, prioritized by impact vs effort.

---

## 📊 Current Status: **6.5/10 Code Quality**
- **Functional**: ✅ Mod works perfectly, users are happy
- **Maintainable**: ⚠️ Some tech debt, but manageable
- **Extensible**: ✅ Good architecture foundation exists

---

## 🚀 Quick Wins (High Impact, Low Effort)

### ⚡ 5-Minute Fixes
- [ ] **Rename `Class1.cs` → `AILimitMod.cs`**
  - Impact: Professional appearance, easier navigation
  - Effort: File rename + namespace update

- [ ] **Delete dead code files** (save ~500 lines)
  - `Core/ConfirmationSystem.cs` (177 lines) - DISABLED, replaced by React-style UI
  - `Core/ToastSystem.cs` (99 lines) - DISABLED, not used
  - `Core/RuntimeInitSearchProvider.cs` (225 lines) - Legacy discovery code
  - Impact: Cleaner repo, less confusion for contributors

### ⚡ 15-Minute Fixes
- [ ] **Create `Constants.cs` for magic numbers**
  ```csharp
  public static class ModConstants
  {
      public const int DEFAULT_CASH_AMOUNT = 9999999;
      public const float MODAL_WIDTH = 450f;
      public const float MODAL_HEIGHT = 220f;
      public const string GAME_ASSEMBLY_NAME = "Il2CppSenseGame.Logic";
  }
  ```

- [ ] **Standardize logging patterns**
  ```csharp
  // Current: Mixed styles
  MelonLogger.Msg("✅ Success");
  LoggerInstance.Msg("Different style");
  
  // Target: Consistent style with emojis
  ModLogger.Success("Operation completed");
  ModLogger.Error("Operation failed", ex);
  ```

### ⚡ 30-Minute Fixes
- [ ] **Extract `ReflectionHelper.cs` utility**
  ```csharp
  public static class ReflectionHelper
  {
      public static Assembly? FindGameAssembly() { /* Centralized logic */ }
      public static Type? FindCustomCommandsType() { /* Reusable pattern */ }
      public static object? CreateIL2CPPArray<T>(params T[] items) { /* Generic helper */ }
  }
  ```

---

## 🏗️ Architecture Improvements (Medium Effort, High Long-term Value)

### 🔄 Service Splitting (2-3 hours when motivated)
**Current**: `BackPackService.cs` (2,730 lines) - does everything
**Target**: Split into focused services

```
Services/
├── ItemUnlockService.cs      // All unlock operations (armor, weapons, etc.)
├── InventoryService.cs       // Item management, adding items
├── GameStateService.cs       // Manager discovery, game state
└── ReflectionService.cs      // All reflection utilities
```

**Benefits**:
- Easier to find specific functionality
- Reduced merge conflicts if multiple people contribute
- Cleaner separation of concerns

### 🔄 Configuration Management (1 hour)
**Current**: Settings scattered throughout code
**Target**: Centralized configuration

```csharp
public class ModConfig
{
    public static class Amounts
    {
        public const int DEFAULT_CASH = 9999999;
        public const int DEFAULT_ITEM_QUANTITY = 999;
    }
    
    public static class UI
    {
        public const float MODAL_WIDTH = 450f;
        public const string WINDOW_TITLE = "AI Limit Cheats";
    }
    
    public static class Hotkeys
    {
        public const KeyCode INFINITE_USE = KeyCode.F1;
        public const KeyCode GOD_MODE = KeyCode.F4;
        public const KeyCode TOGGLE_GUI = KeyCode.F8;
    }
}
```

---

## 🎨 Polish & Professional Touches (Low Priority, High Satisfaction)

### 📚 Documentation (When feeling productive)
- [ ] **Add XML documentation to public methods**
  ```csharp
  /// <summary>
  /// Unlocks all armor pieces in the specified range using smart discovery.
  /// </summary>
  /// <param name="startId">Starting armor ID (inclusive)</param>
  /// <param name="endId">Ending armor ID (inclusive)</param>
  /// <returns>True if at least one armor piece was unlocked successfully</returns>
  public bool UnlockArmorRange(int startId, int endId)
  ```

- [ ] **Create proper README.md for GitHub**
  - Installation instructions
  - Feature list with screenshots
  - Hotkey reference
  - Troubleshooting section

### 🧪 Testing Infrastructure (Future expansion)
- [ ] **Unit tests for reflection utilities** (when adding new features)
- [ ] **Integration tests for cheat commands** (if bugs appear)
- [ ] **Performance benchmarks** (if users report slowdowns)

---

## 🚫 Things We WON'T Refactor (Ain't Broke, Don't Fix)

### ✅ Keep As-Is (Working Well)
- **Unity Explorer integration** - Professional, battle-tested
- **Service singleton pattern** - Clean, appropriate for mod architecture  
- **Reflection-heavy approach** - Necessary for IL2CPP reverse engineering
- **GUI confirmation system** - Users love it, works perfectly
- **Hotkey synchronization** - Complex but functional

### ✅ Technical Debt We Can Live With
- **Large methods in GUI construction** - UI code is naturally verbose
- **Complex reflection patterns** - IL2CPP interop is inherently complex
- **Hardcoded item mappings** - Game-specific data, changes rarely
- **Exception handling variations** - Different scenarios need different approaches

---

## 📅 Refactoring Schedule (Energy-Based)

### 🔋 High Energy Days
- Tackle architecture improvements
- Split large services
- Add comprehensive documentation

### 🔋 Medium Energy Days  
- Extract utilities and constants
- Standardize patterns
- Clean up dead code

### 🔋 Low Energy Days
- Fix naming conventions
- Add XML docs to individual methods
- Update comments

### 🔋 No Energy Days
- Ship the working mod! 🚀
- Users don't care about code quality, they want features

---

## 🎯 Success Metrics

### Code Quality Goals
- [ ] **7.5/10** - Good enough for open source contribution
- [ ] **8.5/10** - Professional portfolio quality
- [ ] **9.0/10** - Industry standard (probably overkill for a mod)

### Practical Goals
- [ ] **New contributor can understand the codebase in 30 minutes**
- [ ] **Adding a new cheat command takes < 15 minutes**
- [ ] **No more "where is this functionality?" moments**

---

## 💡 Refactoring Philosophy

### ✅ Do Refactor When:
- Adding new major features
- Fixing bugs in messy areas
- Feeling motivated and energetic
- Getting contributions from others

### ❌ Don't Refactor When:
- Mod is working fine for users
- Low energy / busy with other projects
- Just for the sake of "perfect code"
- Before shipping working features

---

## 🏆 Inspiration

> **"Perfect is the enemy of good"** - Your Silksong mod proves this  
> **30k downloads** with similar "messy" code that works flawlessly  
> **Users care about functionality, not code beauty**  
> **Ship first, refactor when motivated**

---

## 📝 Notes for Future Self

- This mod already has **solid architecture foundations**
- The **reflection complexity is unavoidable** for IL2CPP reverse engineering
- **Recent refactoring eliminated 800+ lines** of duplication - good progress!
- **Focus on user-facing features** over internal code beauty
- **Refactor incrementally** when energy allows, don't feel pressured

---

*Remember: Code quality is for maintainers, not users. Your users just want their cheats to work! 🎮*
