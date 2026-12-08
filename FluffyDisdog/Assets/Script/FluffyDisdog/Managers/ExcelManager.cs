using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using FluffyDisdog;
using FluffyDisdog.Data;
using FluffyDisdog.Data.RelicData;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Script.FluffyDisdog.Managers
{
    public class ExcelManager:CustomSingleton<ExcelManager>
    {
        private ToolTable _toolTable;
        private RelicDataTable _relicDataTable;
        private ToolExcelDataTable _toolExcelDatas;
        private ToolCardOptionTable _toolCardOptionTable;
        private GachaTable _gachaTable;
        
        private TagTable _tagTable;
        private LocalizeTable _localizeTable;

        private Dictionary<ToolType, ToolData> toolDataDic;
        private Dictionary<RelicName, RelicData> relicDataDic;
        private Dictionary<ToolType, ToolExcelData> toolExcelDataDic;
        private Dictionary<int, ToolCardOpData> toolCardOpDataDic;
        private Dictionary<int, GacheInGameData> gacheInGameDataDic;
        private Dictionary<int, GachaData> gachaDataDic;
        private Dictionary<int, TagData> tagDataDic;
        private Dictionary<string, LocalizeData> localizeDataDic;
        
        /// <summary>
        /// 26.05.10
        /// </summary>
        
        private PackTable _packTable;
        private ShopItemTable _shopItemTable;
        private ShopTable _shopTable;
        private MapTable _mapTable;
        private RequestTable _requestTable;
        private BoxTable _boxTable;
        private BoxItemTable _boxItemTable;
        private RequestWeightTable _requestWeightTable;
        
        private Dictionary<string, PackData> packDataDic;
        private Dictionary<string, ShopItemData> shopItemDataDic;
        private Dictionary<int, ShopData> shopDataDic;
        private Dictionary<int, MapData> mapDataDic;
        private Dictionary<int, RequestData> requestDataDic;
        private Dictionary<int, BoxData> boxDataDic;
        private List<BoxItemData> boxItemDataDic;
        public Dictionary<int, Dictionary<string,RequestWeightData>> requestWeightDataDic;
        
        private bool initialized=false;
        public bool Initialized => initialized;

        protected override void Awake()
        {
            base.Awake();
            
            LoadTable().Forget();
            
        }

        // 로드한 테이블 에셋의 핸들. 사용 중 언로드되지 않도록 앱 종료 시점에 해제한다. (DEV-09)
        private readonly List<AsyncOperationHandle> tableHandles = new List<AsyncOperationHandle>();

        private async UniTask<T> LoadTableAsset<T>(string address) where T : UnityEngine.Object
        {
            var handle = Addressables.LoadAssetAsync<T>(address);
            await handle.Task;
            tableHandles.Add(handle);
            if (handle.Status != AsyncOperationStatus.Succeeded)
                Debug.LogError($"[ExcelManager] '{address}' 테이블 로드 실패: {handle.OperationException}");
            return handle.Result;
        }

        private void OnApplicationQuit()
        {
            foreach (var handle in tableHandles)
            {
                if (handle.IsValid())
                    Addressables.Release(handle);
            }
            tableHandles.Clear();
        }

        private async UniTaskVoid LoadTable()
        {
            // 로드 순서는 기존과 동일하게 유지한다.
            _relicDataTable = await LoadTableAsset<RelicDataTable>("RelicTable");
            _toolTable = await LoadTableAsset<ToolTable>("ToolTable");
            _toolExcelDatas = await LoadTableAsset<ToolExcelDataTable>("ToolExcelTable");
            _toolCardOptionTable = await LoadTableAsset<ToolCardOptionTable>("ToolCardOptionTable");
            _gachaTable = await LoadTableAsset<GachaTable>("GachaTable");
            _tagTable = await LoadTableAsset<TagTable>("TagTable");
            _localizeTable = await LoadTableAsset<LocalizeTable>("LocalizeTable");
            _packTable = await LoadTableAsset<PackTable>("PackTable");
            _shopItemTable = await LoadTableAsset<ShopItemTable>("ShopItemTable");
            _shopTable = await LoadTableAsset<ShopTable>("ShopTable");
            _mapTable = await LoadTableAsset<MapTable>("MapTable");
            _requestTable = await LoadTableAsset<RequestTable>("RequestTable");
            _boxTable = await LoadTableAsset<BoxTable>("BoxTable");
            _boxItemTable = await LoadTableAsset<BoxItemTable>("BoxItemTable");
            _requestWeightTable = await LoadTableAsset<RequestWeightTable>("RequestWeightTable");
            
            toolDataDic = _toolTable.TryCache();
            relicDataDic = _relicDataTable.TryCache();
            toolExcelDataDic = _toolExcelDatas.TryCache();
            toolCardOpDataDic = _toolCardOptionTable.TryCache();
            gacheInGameDataDic = _gachaTable.TryCacheGachaGroup();
            tagDataDic = _tagTable.TryCache();
            localizeDataDic = _localizeTable.TryCache();
            gachaDataDic = _gachaTable.TryCacheData();
            
            packDataDic = _packTable.TryCache();
            shopDataDic = _shopTable.TryCache();
            shopItemDataDic = _shopItemTable.TryCache();
            mapDataDic = _mapTable.TryCache();
            requestDataDic = _requestTable.TryCache();
            boxDataDic = _boxTable.TryCache();
            boxItemDataDic = _boxItemTable.TryCache();
            
            requestWeightDataDic = _requestWeightTable.TryCache();
            
            initialized=true;
        }

        public ToolData GetToolData(ToolType t)
        {
            return toolDataDic[t];
        }

        public bool TryGetToolData(ToolType t, out ToolData data)
        {
            data = null;
            return toolDataDic != null && toolDataDic.TryGetValue(t, out data);
        }

        /// <summary>
        /// 모든 태그 데이터 (id 오름차순). 점수 정보표용.
        /// </summary>
        public List<TagData> GetAllTagData()
        {
            var list = new List<TagData>();
            if (tagDataDic == null)
                return list;
            list.AddRange(tagDataDic.Values);
            list.Sort((a, b) => a.id.CompareTo(b.id));
            return list;
        }

        public RelicData GetRelicData(RelicName relicName)
        {
            return relicDataDic[relicName];
        }

        public bool TryGetRelicData(RelicName relicName, out RelicData data)
        {
            data = null;
            return relicDataDic != null && relicDataDic.TryGetValue(relicName, out data);
        }

        public ToolExcelData GetToolExcelData(ToolType t)
        {
            if (toolExcelDataDic.TryGetValue(t, out var ret))
                return ret;
            else
            {
                Debug.LogError($"{t} tool data is undefined");
                return toolExcelDataDic[ToolType.Card_Rake];
            }
        }

        public ToolCardOpData[] GetToolCardOpData(ToolType t)
        {
            // id가 99 이하인 슬롯은 옵션 없음이므로 null 슬롯을 만들지 않고 건너뛴다. (DEV-17 e)
            var data = GetToolExcelData(t);
            var ret = new List<ToolCardOpData>(data.AddedOptionIds.Length);
            foreach (var id in data.AddedOptionIds)
            {
                if (id > 99 && toolCardOpDataDic.TryGetValue(id, out var op))
                    ret.Add(op);
                else if (id > 99)
                    Debug.LogError($"[ExcelManager] {t}의 카드 옵션 id {id}가 CardAddData에 없습니다.");
            }
            return ret.ToArray();
        }

        public TagData GetTagData(int id)
        {
            tagDataDic.TryGetValue(id, out var ret);
            return ret;
        }

        public LocalizeData GetLocalizeData(string name)
        {
            localizeDataDic.TryGetValue(name, out var ret);
            return ret;
        }

        public PackData GetPackData(string name)
        {
            packDataDic.TryGetValue(name, out var ret);
            return ret;
        }

        public ShopItemData GetShopItemData(string name)
        {
            shopItemDataDic.TryGetValue(name, out var ret);
            return ret;
        }

        public int GetShopCost(string name)
        {
            var shopitem = GetShopItemData(name);
            return SeedManager.I.StoreRange(shopitem.costMin, shopitem.costMax+1);
        }

        public ShopData GetShopData(int key)
        {
            shopDataDic.TryGetValue(key, out var ret);
            return ret;
        }

        public MapData GetMapData(int key)
        {
            mapDataDic.TryGetValue(key, out var ret);
            return ret;
        }

        public RequestData GetRequestData(int key)
        {
            requestDataDic.TryGetValue(key, out var ret);
            return ret;
        }

        public BoxData GetBoxData(int key)
        {
            boxDataDic.TryGetValue(key, out var ret);
            return ret;
        }

        public BoxItemData[] GetBoxItemData(int key)
        {
            var ret = boxItemDataDic.Where(_=>_.boxId ==key);
            return ret.ToArray();
        }

        public GachaData ExecuteGacha(int gachaId)
        {
            if (gacheInGameDataDic.TryGetValue(gachaId, out var gacha))
            {
                if (gacha.rateSum <= 0)
                {
                    Debug.LogError($"[ExcelManager] 가챠 {gachaId}의 확률 합이 0입니다.");
                    return null;
                }
                
                // rateArray는 누적 합. point를 [0, rateSum)에서 뽑고 '누적합 > point'인 첫 항목을 고르면
                // 각 항목이 정확히 rate/rateSum 확률로 나오고 rate 0 항목은 절대 나오지 않는다. (DEV-15)
                int gachaPoint = SeedManager.I.StoreRange(0, gacha.rateSum);
                int result = gacha.rateArray.Length - 1;

                for (int i = 0; i < gacha.rateArray.Length; i++)
                {
                    if (gacha.rateArray[i] > gachaPoint)
                    {
                        result = i;
                        break;
                    }
                }
                int key = gacha.key[result];

                var ret = gachaDataDic[key];
                return ret;
            }
            return null;
        }

        public Dictionary<string, RequestWeightData> GetRequestWeightData(int key)
        {
            return requestWeightDataDic[key];
        }
    }
}