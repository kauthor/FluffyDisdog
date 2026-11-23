using System;
using System.Threading;
using FluffyDisdog.Data;
using Script.FluffyDisdog.Managers;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FluffyDisdog.UI
{
    public class CardPart:MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,IPointerMoveHandler
    {
        [SerializeField] private Text txtType;
        [SerializeField] private Text txtNameShadow;
        [SerializeField] private Button btnClickArea;
        [SerializeField] private Image imgSelected;
        [SerializeField] private Image imgUnselected;
        [SerializeField] private Image imgBackward;
        [SerializeField] private GameObject tagAndIconArea;
        [SerializeField] private Image cardImage;
        [SerializeField] private Image cardGridImage;
        [SerializeField] private Image cardRarityIcon;


        [SerializeField] private Image[] tagIcons;
        [SerializeField] private GameObject[] tags;
        
        [FoldoutGroup("local")] [SerializeField]
        private TextMeshProUGUI txtDesc;
        
        private int ID;
        private ToolType _toolType;
        public ToolType ToolType => _toolType;
        private Action<int, ToolType> onClickedCb;
        private Action onClickCanceledCb;
        private Action<int> onHoverCb;
        private Action<bool> onExitCb;
        private bool isSelected = false;
        public bool IsSelected => isSelected;

        private bool onDrawing = true;

        private void Awake()
        {
            btnClickArea.onClick.RemoveAllListeners();
            btnClickArea.onClick.AddListener(() =>
            {
                SoundManager.I.PlaySFX(SoundDesc.CardSfx1);
                if (!isSelected)
                {
                    Select(true);
                    DescShowing();
                    onClickedCb?.Invoke(ID, _toolType);
                }
                else
                {
                    Select(false);
                    onClickCanceledCb?.Invoke();
                }
            });
        }

        private void Start()
        {
            //ResourceLoadManager.I.LoadSprite(" ", sprite => cardImage.sprite = sprite).Forget() ;
        }

        public void Init(int id, ToolType type, Action<int, ToolType> cb, Action onCancelCb, ToolExcelData data=null)
        {
            txtType.text = type.ToString();
            txtNameShadow.text = type.ToString();
            onClickedCb = cb;
            _toolType = type;
            ID = id;
            gameObject.SetActive(true);
            onClickCanceledCb = onCancelCb;
            Select(false);
            Flip(false);
            onDrawing = true;

            if (data != null)
            {
                var localDesc = ExcelManager.I.GetLocalizeData(data.CardDescKeyLocal);
                var localName = ExcelManager.I.GetLocalizeData(data.CardNameKeyLocal);
                txtType.text = localName.kor;
                txtNameShadow.text = localName.kor;
                string link = "<link=\"gold\"><sprite=1></link>";
                txtDesc.SetText(localDesc.kor + link);
            }
            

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
            
        }

        public void Flip(bool front)
        {
            imgBackward?.gameObject.SetActive(!front);
            tagAndIconArea?.SetActive(front);
        }

        public bool OnDrawing() => onDrawing;
        public void CompleteDraw() => onDrawing = false;

        public void Select(bool sel)
        {
            isSelected = sel;
            imgSelected?.gameObject.SetActive(sel);
            imgUnselected?.gameObject.SetActive(!sel);
            if(sel)
                Hovered();
            else
            {
                Exited();
            }
        }

        bool ignoreHover = false;
        public void DescShowing()
        {
            //todo : 이거 fsm 으로 바꿔야한다.
            var localPosition = transform.localPosition;
            localPosition = new Vector3( localPosition.x,200, 0);
            transform.localPosition = localPosition;
            
            ignoreHover = true;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            Hovered();
        }

        private void Hovered()
        {
            if (ignoreHover)
                return;
            
            var localPosition = transform.localPosition;
            localPosition = new Vector3( localPosition.x,-140, 0);
            transform.localPosition = localPosition;
            
            onHoverCb?.Invoke(ID);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if(!ignoreHover)
              Exited();
        }

        private void Exited()
        {
            if (!isSelected)
            {
                ignoreHover = false;
                var localPosition = transform.localPosition;
                localPosition = new Vector3( localPosition.x,-250, 0);
                transform.localPosition = localPosition;
                onExitCb?.Invoke(false);
            }
        }

        public void InitHandler(Action<int> onHover, Action<bool> onExit)
        {
            onHoverCb = onHover;
            onExitCb = onExit;
        }

        public void OnPointerMove(PointerEventData eventData)
        {
            int linkIndex = TMP_TextUtilities.FindIntersectingLink(txtDesc, eventData.position, null);

            if (linkIndex != -1)
            {
                TMP_LinkInfo linkInfo = txtDesc.textInfo.linkInfo[linkIndex];
                string linkID = linkInfo.GetLinkID();
                Debug.Log(linkID);
            }
        }
    }
}