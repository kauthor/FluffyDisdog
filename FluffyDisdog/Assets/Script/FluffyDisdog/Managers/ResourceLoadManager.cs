using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using FluffyDisdog;
using FluffyDisdog.Data;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.U2D;

namespace Script.FluffyDisdog.Managers
{
    public static class ResourceAddress
    {
        public static string RelicIcon => "Atlas/RelicIcon";
        public static string CardEffect => "Atlas/CardEffect";
        public static string CardIllust => "Atlas/CardIllust";
        public static string CardRarity => "Atlas/CardRarity";
        public static string CardTag => "Atlas/CardTag";
    }
    public class ResourceLoadManager:CustomSingleton<ResourceLoadManager>
    {
        private Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();
        private Dictionary<string, SpriteAtlas> atlasCache = new Dictionary<string, SpriteAtlas>();

        // 캐시에 들고 있는 에셋은 핸들을 유지해야 빌드에서 언로드되지 않는다. 앱 종료 시 해제한다. (DEV-09)
        private readonly List<AsyncOperationHandle> heldHandles = new List<AsyncOperationHandle>();

        private void OnApplicationQuit()
        {
            foreach (var handle in heldHandles)
            {
                if (handle.IsValid())
                    Addressables.Release(handle);
            }
            heldHandles.Clear();
        }

        private async UniTask<SpriteAtlas> LoadAtlas(string address)
        {
            if (atlasCache.TryGetValue(address, out var cached))
                return cached;

            var loader = Addressables.LoadAssetAsync<SpriteAtlas>(address);
            await loader.Task;
            heldHandles.Add(loader);

            if (atlasCache.TryGetValue(address, out cached)) // 로드 중 다른 호출이 먼저 캐시한 경우
                return cached;
            atlasCache.Add(address, loader.Result);
            return loader.Result;
        }

        protected override void Awake()
        {
            base.Awake();
            cache = new Dictionary<string, GameObject>();
            atlasCache = new Dictionary<string, SpriteAtlas>();
        }

        private async void Start()
        {
            string[] group = new string[5]
            {
                ResourceAddress.RelicIcon, ResourceAddress.CardEffect, ResourceAddress.CardIllust,
                ResourceAddress.CardRarity, ResourceAddress.CardTag
            };

            foreach (var address in group)
            {
                await LoadAtlas(address);
            }
            
        }


        public async UniTaskVoid LoadGameObjectResource(string key, Action<GameObject> loadEnd) 
        {
            if (cache.TryGetValue(key, out var value))
            {
                var obj = GameObject.Instantiate(value);
                loadEnd?.Invoke(obj);
                return;
            }
            
            var loader = Addressables.LoadAssetAsync<GameObject>(key);
            await loader.Task;
            heldHandles.Add(loader);
            cache.TryAdd(key, loader.Result);
            
            var ob = GameObject.Instantiate(cache[key]);
            loadEnd?.Invoke(ob);
        }

        public async UniTaskVoid LoadSpriteAtlasResource(string address, string key, Action<Sprite> loadEnd)
        {
            if (key == "0" || key == "")
                return;
            
            SpriteAtlas ret = await LoadAtlas(address);
            
            var sprite = ret.GetSprite(key);
            if(sprite!=null)
               sprite.texture.filterMode = FilterMode.Point;
            loadEnd?.Invoke(sprite);
        }

        public async UniTaskVoid LoadTagIcon(int key, Action<List<Sprite>> loadEnd)
        {
            var list = await LoadTagIconEntries(key);
            var sprites = new List<Sprite>(list.Count);
            foreach (var entry in list)
                sprites.Add(entry.icon);
            loadEnd?.Invoke(sprites);
        }

        /// <summary>
        /// LoadTagIcon과 같은 순서로 (태그 데이터, 아이콘) 쌍을 돌려준다. 태그 마우스오버 정보창용.
        /// </summary>
        public async UniTaskVoid LoadTagIconWithData(int key, Action<List<(TagData tag, Sprite icon)>> loadEnd)
        {
            var list = await LoadTagIconEntries(key);
            loadEnd?.Invoke(list);
        }

        private async UniTask<List<(TagData tag, Sprite icon)>> LoadTagIconEntries(int key)
        {
            SpriteAtlas ret = await LoadAtlas(ResourceAddress.CardTag);

            int current = key;
            var onEnd = new List<(TagData tag, Sprite icon)>();

            for (int i = 0; current > 0; i++)
            {
                int bit = current % 2;
                current = current / 2;
                if (bit > 0)
                {
                    // TagData id = 비트 위치 + 1 (32 → id6 도구, 128 → id8 소각). 기존에는 bit(항상 1)를 넘겨 모두 id1로 표시됐다. (DEV-05)
                    var rawData = ExcelManager.I.GetTagData(i + 1);
                    if (rawData == null || string.IsNullOrEmpty(rawData.tagImage) || rawData.tagImage == "0")
                        continue; // 아이콘이 없는 태그(예: id2, id7)는 건너뛴다.

                    // 테이블에 확장자(.png)가 붙어 있어도 찾을 수 있게 뗀다.
                    var spriteName = System.IO.Path.GetFileNameWithoutExtension(rawData.tagImage);
                    var fil = ret != null ? ret.GetSprite(spriteName) : null;
                    if (fil == null)
                    {
                        Debug.LogWarning($"[ResourceLoadManager] 태그 아이콘 '{rawData.tagImage}'을 아틀라스에서 찾지 못했습니다. (TagData id {i + 1})");
                        continue;
                    }
                    fil.texture.filterMode = FilterMode.Point;
                    onEnd.Add((rawData, fil));
                }
            }
            return onEnd;
        }
        
    }
}