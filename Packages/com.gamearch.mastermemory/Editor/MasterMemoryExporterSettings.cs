using UnityEngine;

namespace GameArch.MasterMemory.Editor
{
    [CreateAssetMenu(fileName = "MasterMemoryExporterSettings", menuName = "GameArch/MasterMemory/Exporter Settings")]
    public class MasterMemoryExporterSettings : ScriptableObject
    {
        [Header("Input")]
        public string localExcelPath = "";

        [Header("MasterMemory Binary Output")]
        public string databaseOutputPath = "Assets/GameResources/MasterData/MasterDatabase.bytes";
        [Tooltip("Optional full type name of your generated DatabaseBuilder (leave empty to auto-discover).")]
        public string databaseBuilderTypeName = "";

        [Header("Optional Debug JSON Output")]
        public bool exportDebugJson = false;
        public string debugJsonOutputFolder = "Assets/GameResources/MasterData/DebugJson";

        [Header("Optional Addressables Registration")]
        public bool autoRegisterAddressables = true;
        public string addressablesGroupName = "MasterData";
        public string addressablesLabelName = "Remote";
        public string databaseAddress = "MasterDatabase";
    }
}
