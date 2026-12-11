using System.IO;
using ExcelDataReader;
using FluffyDisdog.Data;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEngine;

namespace Editor
{
    public class TagDataImport :EditorWindow
    {
        [MenuItem("Window/Excel Importer/Tag Data")]
        public static void ShowWindow()
        {
            //Show existing window instance. If one doesn't exist, make one.
            EditorWindow.GetWindow(typeof(TagDataImport));
        }

        private static int ParseInt(System.Data.DataRow row, int index, int columns)
        {
            if (index >= columns)
                return 0;
            var text = row[index]?.ToString();
            if (string.IsNullOrWhiteSpace(text))
                return 0;
            return double.TryParse(text, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var d) ? (int)d : 0;
        }

        private static float ParseFloat(System.Data.DataRow row, int index, int columns)
        {
            if (index >= columns)
                return 0f;
            var text = row[index]?.ToString();
            if (string.IsNullOrWhiteSpace(text))
                return 0f;
            return float.TryParse(text, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var f) ? f : 0f;
        }

        private void OnGUI()
        {
            
            if (GUILayout.Button("Tag Table Export"))
            {
                string assetPath = "Assets/DataTable/TagTable.asset";
                string pathProj = Application.dataPath.Replace("FluffyDisdog/Assets", ""); 
                string excelPath = "/Plan/Table/LiveData/05.TagData.xlsx";

                TagTable tableAsset = AssetDatabase.LoadAssetAtPath<TagTable>(assetPath);

                if (tableAsset == null)
                {
                    tableAsset = ScriptableObject.CreateInstance<TagTable>();
                    AssetDatabase.CreateAsset(tableAsset, assetPath);
                    Debug.Log("새 TagTable.asset 생성됨");
                }
                else
                {
                    Debug.Log("기존 TagTable.asset 불러와 덮어씀");
                }

                // 엑셀 파일 읽기
                using (var stream = File.Open(pathProj + excelPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (var reader = ExcelReaderFactory.CreateReader(stream))
                {
                    var result = reader.AsDataSet();
                    for (int i = 0; i < result.Tables.Count; i++)
                    {
                        var rows = result.Tables[i].Rows;
                        TagData[] baseArr = new TagData[rows.Count - 1];

                        for (int j = 1; j < rows.Count; j++)
                        {
                            var row = rows[j];
                            int columns = row.ItemArray.Length;

                            string data1 = row[0].ToString();
                            string data2 = row[1].ToString();
                            string data3 = row[2].ToString();
                            string data4 = row[3].ToString();
                            // 이미지 이름은 확장자 없이 저장 (아틀라스 스프라이트 이름과 맞춤)
                            string data5 = Path.GetFileNameWithoutExtension(row[4].ToString());

                            int relicId = int.Parse(data1);
                            int bit = int.Parse(data2);

                            // Value_1 ~ Value_10 (열 5~14). 기존 코드는 Value_1만 3번 넣고 있었다.
                            const int valueStart = 5;
                            const int valueCount = 10;
                            int[] values = new int[valueCount];
                            for (int v = 0; v < valueCount; v++)
                                values[v] = ParseInt(row, valueStart + v, columns);

                            // Score_Base(열 15), Score_Multi(열 16): 점수 정보표 태그 점수. 없으면 0
                            int scoreBase = ParseInt(row, 15, columns);
                            float scoreMulti = ParseFloat(row, 16, columns);

                            baseArr[j - 1] = new TagData(relicId, bit, data3, data4, data5, values, scoreBase, scoreMulti);
                        }

                        tableAsset.SetTagData(baseArr);
                    }
                }

                // 에셋 저장
                EditorUtility.SetDirty(tableAsset);
                AssetDatabase.SaveAssets();

        #if UNITY_EDITOR
                // Addressables 자동 등록 (중복 확인 포함)
                var settings = AddressableAssetSettingsDefaultObject.Settings;
                var group = settings.DefaultGroup;
                string guid = AssetDatabase.AssetPathToGUID(assetPath);
                var entry = settings.FindAssetEntry(guid);

                if (entry == null)
                {
                    entry = settings.CreateOrMoveEntry(guid, group);
                    entry.address = "TagTable";
                    Debug.Log("Addressables에 TagTable 등록됨");
                }
                else
                {
                    Debug.Log("Addressables 이미 등록됨");
                }

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
        #endif

                Debug.Log("TagTable 임포트 완료");
            }
        }
    }
}