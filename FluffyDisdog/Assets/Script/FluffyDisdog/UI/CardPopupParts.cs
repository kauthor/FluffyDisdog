using System;
using FluffyDisdog.Data;
using FluffyDisdog.UI.Part;
using Script.FluffyDisdog.Managers;
using Sirenix.OdinInspector;
using Sirenix.Utilities;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FluffyDisdog.UI
{
    public enum CardSelectType
    {
        NONE=0,
        Selectable=1
    }
    public class CardPopupParts:MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,ISelectableUiPart
    {
        [SerializeField] private Text txtType;
        [SerializeField] private Text txtShadow;
        [SerializeField] private Button btnClickArea;
        //[SerializeField] private Image imgSelected;
        [SerializeField] private Image imgUnselected;
        [SerializeField] private Image imgBackward;
        [SerializeField] private GameObject tagAndIconArea;
        [SerializeField] private Image cardImage;
        [SerializeField] private Image cardGridImage;
        [SerializeField] private Image cardRarityIcon;
        [SerializeField] private Text txtAmount;
        [SerializeField] private Image[] tagIcons;
        [SerializeField] private GameObject[] tags;
        [SerializeField] private GameObject soldOut;
        [Tooltip("선택: 고를 수 없을 때 덮는 어두운 이미지. 비워 두면 카드 전체를 반투명하게 한다")]
        [SerializeField] private GameObject dimOverlay;
        [Range(0f, 1f)]
        [SerializeField] private float dimAlpha = 0.45f;
        private CanvasGroup dimGroup;

        [SerializeField] private GameObject pnlUpgradeDismiss;

        [FoldoutGroup("Selectable")] [SerializeField]
        private GameObject hoverArea;

        [FoldoutGroup("Selectable")] [SerializeField]
        private GameObject txtCancel;
        
        [FoldoutGroup("Selectable")] [SerializeField]
        private GameObject txtSelect;
        
        [FoldoutGroup("Selectable")] [SerializeField]
        private GameObject imgSelected;
        
        [FoldoutGroup("Selectable")] [SerializeField]
        private OutlinedText txtSelectTMP;

        [FoldoutGroup("Color Field")] [SerializeField]
        private Color selectableColor;
        
        [FoldoutGroup("Color Field")] [SerializeField]
        private Color selectableOutlineColor;
        
        [FoldoutGroup("Color Field")] [SerializeField]
        private Color unselectableColor;
        
        [FoldoutGroup("Color Field")] [SerializeField]
        private Color unselectableOutlineColor;

        private Func<bool> selectable;

        [FoldoutGroup("local")] [SerializeField]
        private TextMeshProUGUI txtDesc;

        private bool selected = false;
        public bool Selected => selected;
        
        private int ID;
        private ToolType _toolType;
        public ToolType ToolType => _toolType;

        private Action<ToolType, CardPopupParts>  OnCLicked;
        
        private CardSelectType _selectType=CardSelectType.NONE;

        private Action<bool> onHoveredGlobal;

        private void Awake()
        {
            btnClickArea.onClick.RemoveAllListeners();
            btnClickArea.onClick.AddListener(() =>
            {
                if(OnCLicked!=null)
                   SoundManager.I.PlaySFX(SoundDesc.CardSfx1);
                if (_selectType == CardSelectType.Selectable)
                {
                    if (selected || selectable())
                    {
                        selected = !selected;
                        txtSelect.gameObject.SetActive(!selected);
                        txtCancel.gameObject.SetActive(selected);
                        imgSelected.gameObject.SetActive(selected);
                        
                    }
                }
                OnCLicked?.Invoke(_toolType, this);
                if (selectable != null)
                {
                    txtSelectTMP?.SetColor(selectable() ? selectableColor : unselectableColor);
                    txtSelectTMP?.SetOutlineColor(selectable() ? selectableOutlineColor : unselectableOutlineColor);
                }
                //imgSelected?.gameObject.SetActive(true);
                //imgUnselected?.gameObject.SetActive(false);
            });
            soldOut.SetActive(false);
        }

        private ToolExcelData rawData;

        public void Init(ToolType type, int amount, bool showTag=true)
        {
            selected = false;
            txtType.text = type.ToString();
            txtShadow.text = type.ToString();
            _toolType = type;
            if(amount<=1)
                txtAmount.gameObject.SetActive(false);
            else txtAmount.text = $"x{amount}";
            gameObject.SetActive(true);
            soldOut.SetActive(false);
            SetDimmed(false);

            var data = ExcelManager.I.GetToolExcelData(type);
            rawData = data;
            var localDesc = ExcelManager.I.GetLocalizeData(data.CardDescKeyLocal);
            var localName = ExcelManager.I.GetLocalizeData(data.CardNameKeyLocal);
            txtType.text = localName.kor;
            txtShadow.text = localName.kor;
            if (localDesc == null)
            {
                Debug.LogError($"{type} 의 로컬라이제이션 설명이 없습니다.");
            }
            else
               txtDesc.SetText(localDesc.kor);
            
            if (data != null)
            {
                ResourceLoadManager.I.LoadSpriteAtlasResource(ResourceAddress.CardIllust, data.CardImgId, _ =>
                {
                    cardImage.sprite = _;
                }).Forget();
                ResourceLoadManager.I.LoadSpriteAtlasResource(ResourceAddress.CardEffect, data.CardGridId, _ =>
                {
                    cardGridImage.sprite = _;
                }).Forget();
                ResourceLoadManager.I.LoadSpriteAtlasResource(ResourceAddress.CardRarity, $"Card_Rarity_{data.RarityKey}",
                    _ =>
                    {
                        cardRarityIcon.sprite = _;
                    }).Forget();
                
                if (showTag)
                {
                    ResourceLoadManager.I.LoadTagIconWithData(data.CarBit, _ =>
                    {
                        for (int i = 0; i < tagIcons.Length; i++)
                        {
                            if (i >= _.Count)
                            {
                                tags[i].gameObject.SetActive(false);
                                continue;
                            }
                            tags[i].gameObject.SetActive(true);
                            tagIcons[i].sprite = _[i].icon;
                            // 태그 아이콘 마우스오버 시 태그 이름·설명 표시
                            tagIcons[i].raycastTarget = true;
                            UIHoverInfoTarget.GetOrAdd(tags[i]).SetTag(_[i].tag);
                        }
                    }).Forget();
                }
                else
                {
                    tags.ForEach(_=>_.gameObject.SetActive(false));
                }
            }
            hoverArea.SetActive(false);
            imgSelected.SetActive(false);
            if(pnlUpgradeDismiss!=null)
               pnlUpgradeDismiss?.gameObject.SetActive(false);
        }


        public void InitAsUpgradeHandler()
        {
            if (rawData != null)
            {
                rawData = ExcelManager.I.GetToolExcelData(_toolType);
            }

            if (rawData != null && rawData.UpgradeTypeId != 1)
            {
                btnClickArea.interactable = false;
                pnlUpgradeDismiss.gameObject.SetActive(true);
            }
            else
            {
                btnClickArea.interactable = true;
                pnlUpgradeDismiss.gameObject.SetActive(false);
            }
        }

        public void InitAsSelectable(Func<bool> indicator)
        {
            _selectType = CardSelectType.Selectable;
            selectable = indicator;
        }
        //private Action<bool> onHoveredGlobal;
        //public void BindHoverHandler(Action<bool> cb) => onHoveredGlobal = cb;

        public void BindHandler(Action<ToolType, CardPopupParts> cb)
        {
            OnCLicked = cb;
        }
        
        public void BindHoverHandler(Action<bool> cb) => onHoveredGlobal = cb;

        public void Unselect()
        {
            //imgSelected?.gameObject.SetActive(false);
            imgUnselected?.gameObject.SetActive(true);
        }
        
        public void AfterBuy() => soldOut.SetActive(true);

        public bool SoldOut => soldOut != null && soldOut.activeSelf;

        /// <summary>
        /// 고를 수 없는 카드를 어둡게 표시한다. (보상에서 최대 수를 다 골랐을 때 등)
        /// </summary>
        public void SetDimmed(bool dim)
        {
            if (dimOverlay != null)
            {
                dimOverlay.SetActive(dim);
                return;
            }
            if (dimGroup == null)
            {
                dimGroup = GetComponent<CanvasGroup>();
                if (dimGroup == null)
                    dimGroup = gameObject.AddComponent<CanvasGroup>();
            }
            dimGroup.alpha = dim ? dimAlpha : 1f;
        }
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_selectType == CardSelectType.Selectable)
            {
                hoverArea.SetActive(true);
                txtSelect.gameObject.SetActive(!selected);
                txtCancel.gameObject.SetActive(selected);
                
                txtSelectTMP?.SetColor(selectable() ? selectableColor : unselectableColor);
                txtSelectTMP?.SetOutlineColor(selectable() ? selectableOutlineColor : unselectableOutlineColor);
            }
            onHoveredGlobal?.Invoke(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hoverArea.SetActive(false);
            onHoveredGlobal?.Invoke(false);
        }

        public SelectableUiType Type => SelectableUiType.Card;
    }
}