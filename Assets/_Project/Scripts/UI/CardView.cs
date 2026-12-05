using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 손패에 표시되는 카드 1장의 UI 뷰 (호버 확대, 사용 가능 하이라이트, 클릭 시 카드 사용 요청)
public class CardView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [Header("UI 참조")]
    public Image BackgroundImage;
    public Image BorderImage;
    public TMP_Text CostText;
    public TMP_Text NameText;
    public TMP_Text TypeText;
    public TMP_Text DescriptionText;

    [Header("호버 연출 설정")]
    public float HoverScale = 1.12f;
    public float HoverLiftY = 28f;
    public float AnimationSpeed = 14f;

    private CardInstance cardInstance;
    private Action<CardInstance> onClickCallback;
    private bool isPlayable = true;
    private bool isHovered = false;
    private Vector3 baseScale = Vector3.one;
    private Vector2 baseAnchoredPosition = Vector2.zero;
    private bool hasBasePosition = false;
    private RectTransform rectTransform;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        baseScale = transform.localScale;
    }

    private void Update()
    {
        Vector3 targetScale = isHovered ? (baseScale * HoverScale) : baseScale;
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.unscaledDeltaTime * AnimationSpeed);

        if (hasBasePosition && rectTransform != null)
        {
            Vector2 targetPos = isHovered ? (baseAnchoredPosition + new Vector2(0f, HoverLiftY)) : baseAnchoredPosition;
            rectTransform.anchoredPosition = Vector2.Lerp(rectTransform.anchoredPosition, targetPos, Time.unscaledDeltaTime * AnimationSpeed);
        }
    }

    // 카드 데이터와 클릭 콜백을 바인딩
    public void Bind(CardInstance card, bool playable, Action<CardInstance> onClicked)
    {
        cardInstance = card;
        isPlayable = playable;
        onClickCallback = onClicked;
        isHovered = false;

        RefreshVisual();
    }

    // 정렬된 기준 위치 저장 (호버 시 위로 살짝 들어올릴 기준점)
    public void SetBaseAnchoredPosition(Vector2 pos)
    {
        baseAnchoredPosition = pos;
        hasBasePosition = true;
        if (rectTransform == null)
        {
            rectTransform = GetComponent<RectTransform>();
        }
        if (rectTransform != null)
        {
            rectTransform.anchoredPosition = pos;
        }
    }

    // 현재 바인딩된 카드 인스턴스 반환
    public CardInstance GetCardInstance()
    {
        return cardInstance;
    }

    // 에너지 변동 등에 따라 사용 가능 상태만 갱신
    public void SetPlayable(bool playable)
    {
        isPlayable = playable;
        RefreshVisual();
    }

    // 카드 텍스트 및 사이버펑크 네온 색상 갱신
    public void RefreshVisual()
    {
        if (cardInstance == null)
        {
            return;
        }

        if (CostText != null)
        {
            CostText.text = cardInstance.GetCost().ToString();
        }
        if (NameText != null)
        {
            NameText.text = cardInstance.GetDisplayName();
        }
        if (TypeText != null)
        {
            TypeText.text = BattleUiFormatter.FormatCardType(cardInstance.GetCardType());
        }
        if (DescriptionText != null)
        {
            DescriptionText.text = cardInstance.GetDescription();
        }

        Color accent = GetAccentColor(cardInstance.GetCardType());
        if (BorderImage != null)
        {
            BorderImage.color = isPlayable ? accent : new Color(0.35f, 0.38f, 0.45f, 0.7f);
        }
        if (BackgroundImage != null)
        {
            BackgroundImage.color = isPlayable
                ? new Color(0.08f, 0.11f, 0.18f, 0.96f)
                : new Color(0.06f, 0.07f, 0.10f, 0.72f);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        transform.SetAsLastSibling();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!isPlayable || cardInstance == null)
        {
            return;
        }

        if (onClickCallback != null)
        {
            onClickCallback.Invoke(cardInstance);
        }
    }

    private Color GetAccentColor(CardType type)
    {
        switch (type)
        {
            case CardType.Attack:
                return new Color(1.0f, 0.25f, 0.45f, 1f); // 네온 마젠타/레드
            case CardType.Skill:
                return new Color(0.0f, 0.88f, 1.0f, 1f);  // 네온 시안
            case CardType.Power:
                return new Color(1.0f, 0.78f, 0.15f, 1f); // 네온 앰버
            default:
                return Color.white;
        }
    }
}
