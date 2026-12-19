using System;
using FluffyDisdog.Data;
using UnityEngine;
using UnityEngine.UI;

namespace FluffyDisdog.UI
{
    public class UICardPackSelectPart:MonoBehaviour
    {
        [SerializeField] private Image cardPackImage;
        [SerializeField] private Button btnPackOpen;
        [SerializeField] private GameObject pnlPurchase;

        [SerializeField] private OutlinedText txtCardPackPrice;

        [SerializeField] private Sprite[] packResources;
        //[SerializeField] private Text txtRelicName;
        
        private event Action<int, int, UICardPackSelectPart> onCardPackOpen;
        private bool purchased=false;
        public bool Purchased => purchased;
        private void Start()
        {
            btnPackOpen.onClick.RemoveAllListeners();
            btnPackOpen.onClick.AddListener(OpenPack);
        }

        private int cost;
        private int gachaType;

        public void Init(int cost, int gachaType, Action<int, int, UICardPackSelectPart> onCardPackOpen)
        {
            this.cost = cost;
            this.gachaType = gachaType;
            this.onCardPackOpen -= onCardPackOpen;
            this.onCardPackOpen += onCardPackOpen;
            purchased=false;
            pnlPurchase.SetActive(false);
            txtCardPackPrice.SetText(cost.ToString() +" G");
        }

        public void Reroll(int cost, int gachaType, Action<int, int, UICardPackSelectPart> onCardPackOpen)
        {
            if (purchased)
                return;
            Init(cost, gachaType, onCardPackOpen);
        }
        
        
        private void OpenPack()
        {
            if (purchased)
                return;
            onCardPackOpen?.Invoke(cost,gachaType, this);
        }
        
        public void AfterBuy()
        {
            pnlPurchase.SetActive(true);
            purchased = true;
        }

        public void SetPackResource(int num)
        {
            if (packResources == null || num < 0 || num >= packResources.Length)
            {
                Debug.LogWarning($"[UICardPackSelectPart] 카드팩 그림 {num}번이 없습니다.");
                return;
            }
            cardPackImage.sprite = packResources[num];
        }

        /// <summary>
        /// 06.PackData의 Pack_Resource(그림 파일 이름)로 packResources에서 같은 이름의 그림을 찾는다. (E-4)
        /// 이름이 없거나 못 찾으면 예전 방식(Gatch_Key - 100 순서)으로 고른다.
        /// </summary>
        public void SetPackResource(PackData pack)
        {
            if (pack == null)
                return;

            var name = string.IsNullOrEmpty(pack.packResource) || pack.packResource == "0"
                ? null
                : System.IO.Path.GetFileNameWithoutExtension(pack.packResource);

            if (name != null && packResources != null)
            {
                foreach (var sprite in packResources)
                {
                    if (sprite != null && sprite.name == name)
                    {
                        cardPackImage.sprite = sprite;
                        return;
                    }
                }
            }

            SetPackResource(pack.gachaKey - 100);
        }
        
    }
}