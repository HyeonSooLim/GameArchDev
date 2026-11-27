using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using GameArch.Editor;
using UnityEditor;
using UnityEngine;
#if GAMEARCH_MASTERMEMORY
using MasterMemory;
#endif
#if GAMEARCH_MINIEXCEL
using MiniExcelLibs;
#endif
#if GAMEARCH_NEWTONSOFT_JSON
using Newtonsoft.Json;
#endif
#if GAMEARCH_ADDRESSABLES
using Object = UnityEngine.Object;
#endif

namespace GameArch.MasterMemory.Editor
{
    /// <summary>
    /// Optional project-level hook if you want custom DatabaseBuilder population logic.
    /// If not implemented, MasterMemoryDatabaseExporter auto-discovers your generated DatabaseBuilder.
    /// </summary>
    public interface IMasterMemoryBuildPipeline
    {
        byte[] BuildDatabase(IReadOnlyDictionary<Type, Array> tableData);
    }

    public static class MasterMemoryDatabaseExporter
    {
        public const char SheetCommandSeparator = '@';

        /// <summary>
        /// Discovers all types decorated with [MasterMemory.MemoryTable].
        /// </summary>
        public static Dictionary<string, Type> DiscoverMemoryTables()
        {
            var map = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase);

#if GAMEARCH_MASTERMEMORY
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try { types = assembly.GetTypes(); }
                catch (ReflectionTypeLoadException ex) { types = ex.Types.Where(t => t != null).ToArray(); }

                foreach (var type in types)
                {
                    if (type == null || type.IsAbstract || type.IsGenericType) continue;
                    var attr = type.GetCustomAttribute<MemoryTableAttribute>();
                    if (attr == null) continue;

                    string tableName = string.IsNullOrWhiteSpace(attr.TableName) ? type.Name : attr.TableName;
                    map[tableName] = type;
                }
            }
#endif
            return map;
        }

        public static bool ExportDatabase(
            IReadOnlyList<string> excelFilePaths,
            MasterMemoryExporterSettings settings,
            IMasterMemoryBuildPipeline customPipeline = null)
        {
            if (settings == null)
            {
                Debug.LogError("[MasterMemoryExporter] Settings is null.");
                return false;
            }

#if !GAMEARCH_MASTERMEMORY
            Debug.LogError("[MasterMemoryExporter] MasterMemory package (com.cysharp.mastermemory) is not installed.");
            return false;
#elif !GAMEARCH_MINIEXCEL
            Debug.LogError("[MasterMemoryExporter] MiniExcel is not enabled. Install MiniExcel and add 'GAMEARCH_MINIEXCEL' to Scripting Define Symbols.");
            return false;
#else
            var memoryTables = DiscoverMemoryTables();
            if (memoryTables.Count == 0)
            {
                Debug.LogWarning("[MasterMemoryExporter] No [MemoryTable] classes found in project assemblies.");
                return false;
            }

            var tableData = new Dictionary<Type, Array>();

            foreach (string excelPath in excelFilePaths)
            {
                if (string.IsNullOrWhiteSpace(excelPath) || !File.Exists(excelPath))
                    continue;

                var sheetNames = MiniExcel.GetSheetNames(excelPath);
                foreach (string rawSheetName in sheetNames)
                {
                    string tableName = rawSheetName.Split(SheetCommandSeparator)[0].Trim();
                    if (!memoryTables.TryGetValue(tableName, out var recordType))
                        continue;

                    var rows = MiniExcel.Query(excelPath, sheetName: rawSheetName, useHeaderRow: true)
                        .OfType<IDictionary<string, object>>()
                        .ToList();

                    Array converted = TableConverter.ConvertTableTo(recordType, rows, IsMasterMemoryPrimaryKey);
                    tableData[recordType] = converted;

#if GAMEARCH_NEWTONSOFT_JSON
                    if (settings.exportDebugJson && !string.IsNullOrWhiteSpace(settings.debugJsonOutputFolder))
                    {
                        string json = JsonConvert.SerializeObject(converted, Formatting.Indented);
                        SheetExporter.WriteJsonFile(tableName, settings.debugJsonOutputFolder, json, out _);
                    }
#endif
                }
            }

            if (tableData.Count == 0)
            {
                Debug.LogWarning("[MasterMemoryExporter] No matching sheets were converted.");
                return false;
            }

            byte[] databaseBytes = customPipeline != null
                ? customPipeline.BuildDatabase(tableData)
                : BuildWithReflectedDatabaseBuilder(tableData, settings.databaseBuilderTypeName);

            if (databaseBytes == null || databaseBytes.Length == 0)
            {
                Debug.LogError("[MasterMemoryExporter] DatabaseBuilder produced empty bytes.");
                return false;
            }

            string outputDir = Path.GetDirectoryName(settings.databaseOutputPath);
            if (!string.IsNullOrEmpty(outputDir))
                Directory.CreateDirectory(outputDir);

            File.WriteAllBytes(settings.databaseOutputPath, databaseBytes);
            AssetDatabase.Refresh();
            Debug.Log($"[MasterMemoryExporter] Built MasterMemory database ({tableData.Count} tables, {databaseBytes.Length} bytes) -> {settings.databaseOutputPath}");

#if GAMEARCH_ADDRESSABLES
            if (settings.autoRegisterAddressables)
            {
                var dbAsset = AssetDatabase.LoadAssetAtPath<Object>(settings.databaseOutputPath);
                if (dbAsset != null)
                {
                    var entry = AddressableHelper.CreateAssetEntry(dbAsset, settings.addressablesGroupName);
                    if (entry != null)
                    {
                        if (!string.IsNullOrWhiteSpace(settings.databaseAddress))
                            entry.address = settings.databaseAddress;
                        if (!string.IsNullOrWhiteSpace(settings.addressablesLabelName))
                            entry.SetLabel(settings.addressablesLabelName, true, true);
                        AssetDatabase.SaveAssets();
                    }
                }
            }
#endif
            return true;
#endif
        }

#if GAMEARCH_MASTERMEMORY
        private static bool IsMasterMemoryPrimaryKey(PropertyInfo prop)
            => prop.GetCustomAttribute<PrimaryKeyAttribute>() != null;

        private static byte[] BuildWithReflectedDatabaseBuilder(Dictionary<Type, Array> tableData, string explicitBuilderTypeName)
        {
            Type builderType = FindDatabaseBuilderType(explicitBuilderTypeName);
            if (builderType == null)
            {
                Debug.LogError("[MasterMemoryExporter] Could not find generated 'DatabaseBuilder' type. Ensure MasterMemory code generation has run.");
                return null;
            }

            object builder = Activator.CreateInstance(builderType);
            var appendMethods = builderType
                .GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Where(m => m.Name == "Append" && m.GetParameters().Length == 1)
                .ToList();

            foreach (var kvp in tableData)
            {
                Type enumerableType = typeof(IEnumerable<>).MakeGenericType(kvp.Key);
                MethodInfo appendMethod = appendMethods.FirstOrDefault(m => m.GetParameters()[0].ParameterType.IsAssignableFrom(enumerableType));
                if (appendMethod == null)
                {
                    Debug.LogWarning($"[MasterMemoryExporter] DatabaseBuilder.Append not found for table type '{kvp.Key.Name}'.");
                    continue;
                }

                appendMethod.Invoke(builder, new object[] { kvp.Value });
            }

            MethodInfo buildMethod = builderType.GetMethod("Build", BindingFlags.Public | BindingFlags.Instance, null, Type.EmptyTypes, null);
            if (buildMethod == null)
            {
                Debug.LogError($"[MasterMemoryExporter] Build() method not found on '{builderType.FullName}'.");
                return null;
            }

            return (byte[])buildMethod.Invoke(builder, null);
        }

        private static Type FindDatabaseBuilderType(string explicitTypeName)
        {
            var baseType = typeof(DatabaseBuilderBase);
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try { types = assembly.GetTypes(); }
                catch (ReflectionTypeLoadException ex) { types = ex.Types.Where(t => t != null).ToArray(); }

                foreach (var t in types)
                {
                    if (t == null || t.IsAbstract || !baseType.IsAssignableFrom(t))
                        continue;

                    if (!string.IsNullOrWhiteSpace(explicitTypeName))
                    {
                        if (t.FullName == explicitTypeName || t.Name == explicitTypeName)
                            return t;
                    }
                    else if (t.Name == "DatabaseBuilder")
                    {
                        return t;
                    }
                }
            }

            return null;
        }
#endif
    }
}
