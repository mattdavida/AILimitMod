using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using MelonLoader;
using UnityEngine;

namespace AILimitMod.Core
{
    public static class RuntimeInitSearchProvider
    {

        public static object? FindPlayerModel()
        {
            try
            {
                MelonLogger.Msg("=== Searching for PlayerModel ===");
                return FindManagerByTypeName("PlayerModel");
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error finding PlayerModel: {ex.Message}");
                return null;
            }
        }

        public static object? FindBackPackManager()
        {
            try
            {
                MelonLogger.Msg("=== Searching for BackPackManager ===");
                return FindManagerByTypeName("BackPackManager");
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error finding BackPackManager: {ex.Message}");
                return null;
            }
        }

        public static List<object> FindPickUpItems()
        {
            List<object> items = new List<object>();
            try
            {
                MelonLogger.Msg("=== Searching for PickUpItemInfo instances ===");
                
                // Try to find PickUpItemInfo type
                Type? pickUpItemType = FindTypeByName("PickUpItemInfo");
                if (pickUpItemType == null)
                {
                    MelonLogger.Warning("PickUpItemInfo type not found!");
                    return items;
                }

                MelonLogger.Msg($"Found PickUpItemInfo type: {pickUpItemType.FullName}");

                // Look for instances in scene GameObjects and components
                GameObject[] allObjects = UnityEngine.Object.FindObjectsOfType<GameObject>();
                foreach (GameObject obj in allObjects)
                {
                    Component[] components = obj.GetComponents<Component>();
                    foreach (Component comp in components)
                    {
                        if (comp != null)
                        {
                            // Use reflection to find PickUpItemInfo fields/properties
                            Type compType = comp.GetType();
                            FieldInfo[] fields = compType.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                            
                            foreach (FieldInfo field in fields)
                            {
                                try
                                {
                                    if (field.FieldType == pickUpItemType)
                                    {
                                        object? value = field.GetValue(comp);
                                        if (value != null)
                                        {
                                            items.Add(value);
                                            MelonLogger.Msg($"Found PickUpItemInfo in {comp.GetType().Name}.{field.Name}");
                                        }
                                    }
                                    else if (field.FieldType.IsArray && field.FieldType.GetElementType() == pickUpItemType)
                                    {
                                        Array? array = field.GetValue(comp) as Array;
                                        if (array != null)
                                        {
                                            foreach (object item in array)
                                            {
                                                if (item != null)
                                                {
                                                    items.Add(item);
                                                    MelonLogger.Msg($"Found PickUpItemInfo in array {comp.GetType().Name}.{field.Name}");
                                                }
                                            }
                                        }
                                    }
                                }
                                catch { }
                            }
                        }
                    }
                }

                MelonLogger.Msg($"Found {items.Count} PickUpItemInfo instances");
                return items;
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"Error finding PickUpItemInfo: {ex.Message}");
                return items;
            }
        }

        private static object? FindManagerByTypeName(string typeName)
        {
            // Try to find type first
            Type? managerType = FindTypeByName(typeName);
            if (managerType == null)
            {
                MelonLogger.Warning($"{typeName} type not found!");
                return null;
            }

            MelonLogger.Msg($"Found {typeName} type: {managerType.FullName}");

            // Look for singleton instance
            object? instance = TryGetSingletonInstance(managerType);
            if (instance != null)
            {
                MelonLogger.Msg($"✓ Found {typeName} singleton instance!");
                return instance;
            }

            // Look for instances in scene GameObjects
            GameObject[] allObjects = UnityEngine.Object.FindObjectsOfType<GameObject>();
            foreach (GameObject obj in allObjects)
            {
                Component[] components = obj.GetComponents<Component>();
                foreach (Component comp in components)
                {
                    if (comp != null && comp.GetType() == managerType)
                    {
                        MelonLogger.Msg($"✓ Found {typeName} on GameObject: {obj.name}");
                        return comp;
                    }
                }
            }

            MelonLogger.Warning($"No {typeName} instance found!");
            return null;
        }


        private static object? TryGetSingletonInstance(Type type)
        {
            try
            {
                BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
                
                string[] instanceNames = {
                    "Instance", "instance", "s_Instance", "m_Instance", 
                    "_instance", "Current", "Main", "Default"
                };

                foreach (string instanceName in instanceNames)
                {
                    try
                    {
                        FieldInfo? field = type.GetField(instanceName, flags);
                        if (field != null && field.IsStatic)
                        {
                            object? value = field.GetValue(null);
                            if (value != null) return value;
                        }

                        PropertyInfo? property = type.GetProperty(instanceName, flags);
                        if (property != null && property.GetMethod?.IsStatic == true)
                        {
                            object? value = property.GetValue(null);
                            if (value != null) return value;
                        }
                    }
                    catch
                    {
                        // Continue to next instance name
                    }
                }
            }
            catch { }
            return null;
        }

        public static Type? FindTypeByName(string typeName)
        {
            try
            {
                foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    try
                    {
                        // Try exact match first
                        Type? type = assembly.GetType(typeName);
                        if (type != null) return type;

                        // Try to find by simple name
                        foreach (Type t in assembly.GetTypes())
                        {
                            if (t.Name.Equals(typeName, StringComparison.OrdinalIgnoreCase) ||
                                (t.FullName?.Equals(typeName, StringComparison.OrdinalIgnoreCase) == true))
                            {
                                return t;
                            }
                        }
                    }
                    catch { }
                }
            }
            catch { }
            return null;
        }
    }
}
