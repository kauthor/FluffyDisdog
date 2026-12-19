using System.Collections.Generic;
using System.IO;
using ExcelDataReader;
using FluffyDisdog.Data;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEngine;

namespace Editor
{
    /// <summary>
    /// 15.StageData 임포터. (목표 점수 테이블화 작업 요청_2026-12-08)
    /// </summary>
    public class StageDataImport:EditorWindow
    {
        [MenuItem("Window/Excel Importer/Stage Data")]
        public static void ShowWindow()
        {
            EditorWindow.GetWindow(typeof(StageDataImport));
        }

        private void OnGUI()
        {
            if (GUILayout.Button("Stage Table Export"))
            {
                string assetPath = "Assets/DataTable/StageTable.asset";
                string pathProj = Application.dataPath.Replace("FluffyDisdog/Assets", "");
                string excelPath = "/Plan/Table/LiveData/15.StageData.xlsx";

                StageTable tableAsset = AssetDatabase.LoadAssetAtPath<StageTable>(assetPath);

                if (tableAsset == null)
                {
                    tableAsset = ScriptableObject.CreateInstance<StageTable>();
                    AssetDatabase.CreateAsset(tableAsset, assetPath);
                    Debug.Log("새 StageTable.asset 생성됨");
                }
                else
                {
                    Debug.Log("기존 StageTable.asset 불러와 덮어씀");
                }

                using (var stream = File.Open(pathProj + excelPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (var reader = ExcelReaderFactory.CreateReader(stream))
                {
                    var result = reader.AsDataSet();
                    var rows = result.Tables[0].Rows;
                    var list = new List<StageData>();

                    for (int j = 1; j < rows.Count; j++)
                    {
                        var idText = rows[j][0]?.ToString();
                        if (string.IsNullOrWhiteSpace(idText))
                            continue; // 빈 행 건너뜀

                        list.Add(new StageData()
                        {
                            id = int.Parse(idText),
                            stage = int.Parse(rows[j][1].ToString()),
                            goalScore = int.Parse(rows[j][2].ToString()),
                        });
                    }

                    tableAsset.SetData(list.ToArray());
                    Debug.Log($"StageData {list.Count}행");
                }

                EditorUtility.SetDirty(tableAsset);
                AssetDatabase.SaveAssets();

                // Addressables 자동 등록 (중복 확인 포함)
                var settings = AddressableAssetSettingsDefaultObject.Settings;
                var group = settings.DefaultGroup;
                string guid = AssetDatabase.AssetPathToGUID(assetPath);
                var entry = settings.FindAssetEntry(guid);

                if (entry == null)
                {
                    entry = settings.CreateOrMoveEntry(guid, group);
                    entry.address = "StageTable";
                    Debug.Log("Addressables에 StageTable 등록됨");
                }
                else
                {
                    Debug.Log("Addressables 이미 등록됨");
                }

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                Debug.Log("StageTable 임포트 완료");
            }
        }
    }
}
