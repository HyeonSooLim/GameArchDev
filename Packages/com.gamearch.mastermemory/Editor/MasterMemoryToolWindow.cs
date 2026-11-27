using System.Collections.Generic;
using System.IO;
using GameArch.Editor;
using GameArch.Editor.UIToolkit;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace GameArch.MasterMemory.Editor
{
    public class MasterMemoryToolWindow : EditorWindow
    {
        private MasterMemoryExporterSettings _settings;
        private ListView _excelListView;
        private readonly List<ExcelItem> _excelItems = new();

        private sealed class ExcelItem
        {
            public string FileName;
            public string FullPath;
            public bool Selected;
        }

        [MenuItem("Tools/GameArch/MasterMemory Exporter")]
        public static void ShowWindow()
        {
            var wnd = GetWindow<MasterMemoryToolWindow>();
            wnd.titleContent = new GUIContent("MasterMemory Exporter");
            wnd.minSize = new Vector2(680, 440);
        }

        public void CreateGUI()
        {
            _settings ??= EditorToolHelper.FindAsset<MasterMemoryExporterSettings>();
            DrawUI();
        }

        private void DrawUI()
        {
            rootVisualElement.Clear();
            rootVisualElement.style.paddingLeft = 10;
            rootVisualElement.style.paddingRight = 10;
            rootVisualElement.style.paddingTop = 10;

            rootVisualElement.Add(UtilityUIElement.CreateObjectField(_settings, "Exporter Settings", evt =>
            {
                _settings = evt.newValue as MasterMemoryExporterSettings;
                DrawUI();
            }));

            if (_settings == null)
            {
                rootVisualElement.Add(UtilityUIElement.CreateLabel("Create > GameArch > MasterMemory > Exporter Settings 로 설정 에셋을 생성 후 할당해 주세요."));
                return;
            }

            var splitView = new SplitView { fixedPaneInitialDimension = 360 };
            var leftPanel = new VisualElement();
            var rightPanel = new VisualElement();
            splitView.Add(leftPanel);
            splitView.Add(rightPanel);
            rootVisualElement.Add(splitView);

            var discovered = MasterMemoryDatabaseExporter.DiscoverMemoryTables();
            leftPanel.Add(UtilityUIElement.CreateLabel($"감지된 [MemoryTable] 클래스: {discovered.Count}개\n"));

            leftPanel.Add(UtilityUIElement.CreateTextField(_settings.localExcelPath, "로컬 엑셀 폴더", evt =>
            {
                _settings.localExcelPath = evt.newValue;
                EditorUtility.SetDirty(_settings);
                ReloadExcelFiles();
            }));

            leftPanel.Add(UtilityUIElement.CreateTextField(_settings.databaseOutputPath, "DB 출력 파일 (.bytes)", evt =>
            {
                _settings.databaseOutputPath = evt.newValue;
                EditorUtility.SetDirty(_settings);
            }));

            leftPanel.Add(UtilityUIElement.CreateToggle(_settings.exportDebugJson, "디버그 JSON 함께 출력", evt =>
            {
                _settings.exportDebugJson = evt.newValue;
                EditorUtility.SetDirty(_settings);
            }));

            leftPanel.Add(UtilityUIElement.CreateButton("전체 선택", () => SetAllSelected(true)));
            leftPanel.Add(UtilityUIElement.CreateButton("전체 해제", () => SetAllSelected(false)));
            leftPanel.Add(UtilityUIElement.CreateButton("MasterMemory DB 빌드 (.bytes)", OnClickBuildDatabase));

            _excelListView = new ListView
            {
                fixedItemHeight = 22,
                itemsSource = _excelItems,
                makeItem = () =>
                {
                    var toggle = new Toggle();
                    toggle.RegisterValueChangedCallback(evt =>
                    {
                        if (toggle.userData is int idx && idx >= 0 && idx < _excelItems.Count)
                            _excelItems[idx].Selected = evt.newValue;
                    });
                    return toggle;
                },
                bindItem = (e, i) =>
                {
                    var toggle = (Toggle)e;
                    toggle.userData = i;
                    toggle.label = _excelItems[i].FileName;
                    toggle.SetValueWithoutNotify(_excelItems[i].Selected);
                }
            };

            rightPanel.Add(_excelListView);
            ReloadExcelFiles();
        }

        private void ReloadExcelFiles()
        {
            _excelItems.Clear();
            if (!string.IsNullOrWhiteSpace(_settings.localExcelPath) && Directory.Exists(_settings.localExcelPath))
            {
                foreach (var file in new DirectoryInfo(_settings.localExcelPath).GetFiles("*.xlsx"))
                {
                    if (file.Name.StartsWith("~$")) continue;
                    _excelItems.Add(new ExcelItem
                    {
                        FileName = Path.GetFileNameWithoutExtension(file.Name),
                        FullPath = file.FullName,
                        Selected = true
                    });
                }
            }
            _excelListView?.RefreshItems();
        }

        private void SetAllSelected(bool selected)
        {
            for (int i = 0; i < _excelItems.Count; i++)
                _excelItems[i].Selected = selected;
            _excelListView?.RefreshItems();
        }

        private void OnClickBuildDatabase()
        {
            var paths = new List<string>();
            foreach (var item in _excelItems)
            {
                if (item.Selected) paths.Add(item.FullPath);
            }

            if (paths.Count == 0)
            {
                EditorUtility.DisplayDialog("안내", "빌드할 엑셀 파일을 선택해 주세요.", "확인");
                return;
            }

            try
            {
                EditorUtility.DisplayProgressBar("MasterMemory Exporter", "MasterMemory DB를 빌드 중입니다...", 0.5f);
                MasterMemoryDatabaseExporter.ExportDatabase(paths, _settings);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }
    }
}
