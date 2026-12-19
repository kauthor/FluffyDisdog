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
        private StageTable _stageTable;
        
        private Dictionary<string, PackData> packDataDic;
        private Dictionary<string, ShopItemData> shopItemDataDic;
        private Dictionary<int, ShopData> shopDataDic;
        private Dictionary<int, MapData> mapDataDic;
        private Dictionary<int, StageData> stageDataDic = new Dictionary<int, StageData>();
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

        /// <summary>
        /// Addressables에 등록돼 있을 때만 불러온다. 없으면 경고만 남기고 null.
        /// </summary>
        private async UniTask<T> LoadOptionalTableAsset<T>(string address) where T : UnityEngine.Object
        {
            var locations = Addressables.LoadResourceLocationsAsync(address, typeof(T));
            await locations.Task;
            bool exists = locations.Status == AsyncOperationStatus.Succeeded && locations.Result != null && locations.Result.Count > 0;
            Addressables.Release(locations);

            if (!exists)
            {
                Debug.LogWarning($"[ExcelManager] '{address}'가 Addressables에 없습니다. 임포트 후 다시 실행하세요.");
                return null;
            }
            return await LoadTableAsset<T>(address);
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
            // 15.StageData: 임포트(Window/Excel Importer/Stage Data) 전에는 없을 수 있다. 없으면 기존 목표 점수 계산을 쓴다.
            _stageTable = await LoadOptionalTableAsset<StageTable>("StageTable");
            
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
            if (_stageTable != null)
                stageDataDic = _stageTable.TryCache();
            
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

        /// <summary>
        /// 맵 번호와 상점 칸 번호로 상점 데이터를 찾는다. (09.ShopData의 map_key, slot_index)
        /// 해당 맵에 그 칸이 없으면 1번 맵의 같은 칸을 쓴다.
        /// </summary>
        public ShopData GetShopDataBySlot(int mapKey, int slotIndex)
        {
            ShopData fallback = null;
            foreach (var shop in shopDataDic.Values)
            {
                if (shop.slotIndex != slotIndex)
                    continue;
                if (shop.mapKey == mapKey)
                    return shop;
                if (shop.mapKey == 1)
                    fallback = shop;
            }
            return fallback;
        }

        /// <summary>
        /// 확률표 번호(Gatch_Key)로 카드팩 데이터를 찾는다. 없으면 null.
        /// </summary>
        public PackData GetPackDataByGachaKey(int gachaKey)
        {
            if (packDataDic == null)
                return null;
            foreach (var pack in packDataDic.Values)
            {
                if (pack.gachaKey == gachaKey)
                    return pack;
            }
            return null;
        }

        /// <summary>
        /// 스테이지 요구 점수 (15.StageData). 테이블에 없는 스테이지는
        /// 마지막 행 값에 마지막 증가폭(마지막 - 그 앞)을 스테이지마다 더한다. (요청서 4.4 임시 안전장치)
        /// 테이블이 아예 없으면 false.
        /// </summary>
        public bool TryGetStageGoal(int stage, out int goal)
        {
            goal = 0;
            if (stageDataDic == null || stageDataDic.Count == 0)
                return false;

            if (stageDataDic.TryGetValue(stage, out var row))
            {
                goal = row.goalScore;
                return true;
            }

            int lastStage = int.MinValue;
            foreach (var key in stageDataDic.Keys)
                lastStage = Mathf.Max(lastStage, key);

            int last = stageDataDic[lastStage].goalScore;
            int prev = stageDataDic.TryGetValue(lastStage - 1, out var prevRow) ? prevRow.goalScore : last;
            int step = Mathf.Max(0, last - prev);

            if (stage < lastStage)
            {
                // 중간에 빠진 스테이지: 가장 가까운 아래 스테이지 값
                for (int s = stage; s >= 1; s--)
                {
                    if (stageDataDic.TryGetValue(s, out var lower))
                    {
                        goal = lower.goalScore;
                        return true;
                    }
                }
                return false;
            }

            goal = last + step * (stage - lastStage);
            return true;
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

        /// <summary>
        /// 확률표가 어떤 종류의 보상을 주는지 (첫 행의 Reward_Type). 2 카드, 3 유물 등. 없으면 -1.
        /// 뽑지 않고 확인만 하므로 난수를 쓰지 않는다.
        /// </summary>
        public int PeekGachaRewardType(int gachaId)
        {
            if (gacheInGameDataDic == null || !gacheInGameDataDic.TryGetValue(gachaId, out var gacha) || gacha.key == null || gacha.key.Length == 0)
                return -1;
            return gachaDataDic.TryGetValue(gacha.key[0], out var row) ? row.rewardType : -1;
        }

        public Dictionary<string, RequestWeightData> GetRequestWeightData(int key)
        {
            return requestWeightDataDic[key];
        }
    }
}