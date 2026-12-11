using FluffyDisdog.Data.RelicData;
using Script.FluffyDisdog.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyDisdog.UI
{
    public class UIRelicInfoPart:MonoBehaviour
    {
        [SerializeField] private Text txtRelicName;
        [SerializeField] private Image imgRelicIcon;

        private RelicName relicName;
        public RelicName RelicName => relicName;
        
        public void InitData(RelicName relic, string key="")
        {
            relicName = relic;
            //txtRelicName.text = relicName.ToString();
            txtRelicName.gameObject.SetActive(false);

            // 유물 아이콘 마우스오버 시 유물 이름·설명 표시
            imgRelicIcon.raycastTarget = true;
            UIHoverInfoTarget.GetOrAdd(gameObject).SetRelic(relic);
            
            ResourceLoadManager.I.LoadSpriteAtlasResource(ResourceAddress.RelicIcon,$"Relic{(int)relicName}", _ =>
            {
                if (_ != null)
                    imgRelicIcon.sprite = _;
            }).Forget();
        }

        public void ReturnToPool()
        {
            gameObject.SetActive(false);
        }
    }
}