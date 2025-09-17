using MelonLoader;
using UnityEngine;

namespace AILimitMod.Services
{
    public class PlayerMeshService
    {
        private static PlayerMeshService? _instance;
        public static PlayerMeshService Instance => _instance ??= new PlayerMeshService();
        
        private PlayerMeshService() { }
        
        /// <summary>
        /// Find and log the main player character with detailed location info for Unity Inspector
        /// </summary>
        public void FindMainPlayer()
        {
            MelonLogger.Msg("=== Player Discovery for Unity Inspector ===");
            
            var allObjects = UnityEngine.Object.FindObjectsOfType<GameObject>();
            
            foreach (var obj in allObjects)
            {
                // Look for the main player character specifically
                if (obj.name == "0__1:Arrisa" && obj.tag == "Player")
                {
                    MelonLogger.Msg($"🎯 FOUND PLAYER: '{obj.name}'");
                    MelonLogger.Msg($"📍 UNITY INSPECTOR SEARCH TIPS:");
                    MelonLogger.Msg($"   - Scene Explorer → Search: '0__1'");
                    MelonLogger.Msg($"   - Scene Explorer → Search: 'Arrisa'");
                    MelonLogger.Msg($"   - Object Search → Filter by Tag: 'Player'");
                    MelonLogger.Msg($"   - Full GameObject Name: '{obj.name}'");
                    
                    MelonLogger.Msg($"📊 OBJECT DETAILS:");
                    MelonLogger.Msg($"   - Tag: {obj.tag}");
                    MelonLogger.Msg($"   - Active: {obj.activeInHierarchy}");
                    MelonLogger.Msg($"   - Instance ID: {obj.GetInstanceID()}");
                    
                    // Get parent info for hierarchy navigation
                    if (obj.transform.parent != null)
                    {
                        MelonLogger.Msg($"   - Parent: '{obj.transform.parent.name}'");
                        MelonLogger.Msg($"   - 📍 HIERARCHY PATH: {obj.transform.parent.name} → {obj.name}");
                    }
                    else
                    {
                        MelonLogger.Msg($"   - Parent: ROOT (top-level object)");
                        MelonLogger.Msg($"   - 📍 HIERARCHY PATH: ROOT → {obj.name}");
                    }
                    
                    MelonLogger.Msg($"   - Components: {obj.GetComponents<Component>().Length} total");
                    
                    // Log children using Unity Explorer's pattern
                    LogPlayerChildren(obj);
                    
                    MelonLogger.Msg($"✅ Use these search terms in Unity Inspector to locate this object!");
                    return;
                }
            }
            
            MelonLogger.Warning("❌ Main player '0__1:Arrisa' not found!");
            MelonLogger.Msg("=== Player discovery complete ===");
        }
        
        /// <summary>
        /// Log all children of the player GameObject using Unity Explorer's pattern
        /// </summary>
        private void LogPlayerChildren(GameObject playerObj)
        {
            MelonLogger.Msg($"👶 CHILDREN ({playerObj.transform.childCount} total):");
            
            if (playerObj.transform.childCount == 0)
            {
                MelonLogger.Msg($"   - No children found");
                return;
            }
            
            // Use Unity Explorer's exact pattern for getting children
            for (int i = 0; i < playerObj.transform.childCount; i++)
            {
                GameObject child = playerObj.transform.GetChild(i).gameObject;
                
                MelonLogger.Msg($"   [{i}] '{child.name}'");
                MelonLogger.Msg($"       - Tag: {child.tag}");
                MelonLogger.Msg($"       - Active: {child.activeInHierarchy}");
                MelonLogger.Msg($"       - Components: {child.GetComponents<Component>().Length}");
                
                // Show child's children count for deeper hierarchy understanding
                if (child.transform.childCount > 0)
                {
                    MelonLogger.Msg($"       - Has {child.transform.childCount} sub-children");
                }
            }
        }
    }
}
