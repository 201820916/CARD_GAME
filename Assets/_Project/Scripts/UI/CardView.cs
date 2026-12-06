using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 손패에 표시되는 카드 1장의 UI 뷰 (호버 확대, 드래그 앤 드롭으로 적/전장에 사용, 취소 시 원위치 복귀)
public class CardView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("UI 참조")]
    public Image BackgroundImage;
    public Image BorderImage;
    public Image ArtworkImage;
    public TMP_Text CostText;
    public TMP_Text NameText;
    public TMP_Text TypeText;
    public TMP_Text DescriptionText;

    [Header("호버 & 드래그 연출 설정")]
    public float HoverScale = 1.12f;
    public float HoverLiftY = 28f;
    public float DragScale = 1.08f;
    public float DragPlayThresholdY = 170f;
    public float AnimationSpeed = 14f;

    private CardInstance cardInstance;
    private Action<CardInstance, EnemyUnit> onDropPlayCallback;
    private Action<EnemyUnit> onDragHoverEnemyCallback;
    private bool isPlayable = true;
    private bool isHovered = false;
    private bool isDragging = false;
    private Vector3 baseScale = Vector3.one;
    private Vector2 baseAnchoredPosition = Vector2.zero;
    private bool hasBasePosition = false;
    private RectTransform rectTransform;
    private RectTransform parentRect;
    private CanvasGroup canvasGroup;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        parentRect = transform.parent as RectTransform;
        baseScale = transform.localScale;

        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
    }

    private void Update()
    {
        if (isDragging)
        {
            Vector3 dragTargetScale = baseScale * DragScale;
            transform.localScale = Vector3.Lerp(transform.localScale, dragTargetScale, Time.unscaledDeltaTime * AnimationSpeed);
            return;
        }

        Vector3 targetScale = isHovered ? (baseScale * HoverScale) : baseScale;
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.unscaledDeltaTime * AnimationSpeed);

        if (hasBasePosition && rectTransform != null)
        {
            Vector2 targetPos = isHovered ? (baseAnchoredPosition + new Vector2(0f, HoverLiftY)) : baseAnchoredPosition;
            rectTransform.anchoredPosition = Vector2.Lerp(rectTransform.anchoredPosition, targetPos, Time.unscaledDeltaTime * AnimationSpeed);
        }
    }

    // 카드 데이터와 드래그 드롭/호버 콜백을 바인딩
    public void Bind(CardInstance card, bool playable, Action<CardInstance, EnemyUnit> onDropPlay, Action<EnemyUnit> onDragHoverEnemy = null)
    {
        cardInstance = card;
        isPlayable = playable;
        onDropPlayCallback = onDropPlay;
        onDragHoverEnemyCallback = onDragHoverEnemy;
        isHovered = false;
        isDragging = false;

        if (canvasGroup != null)
        {
            canvasGroup.blocksRaycasts = true;
        }

        RefreshVisual();
    }

    // 정렬된 기준 위치 저장 (호버 상승 및 드래그 취소 복귀 기준점)
    public void SetBaseAnchoredPosition(Vector2 pos)
    {
        baseAnchoredPosition = pos;
        hasBasePosition = true;
        if (rectTransform == null)
        {
            rectTransform = GetComponent<RectTransform>();
        }
        if (parentRect == null)
        {
            parentRect = transform.parent as RectTransform;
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
        if (ArtworkImage != null)
        {
            Sprite art = cardInstance.Data != null ? cardInstance.Data.Artwork : null;
            ArtworkImage.sprite = art;
            ArtworkImage.enabled = art != null;
        }

        UpdateBorderAndBgColor(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isDragging) return;
        isHovered = true;
        transform.SetAsLastSibling();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (isDragging) return;
        isHovered = false;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!isPlayable || cardInstance == null)
        {
            return;
        }

        isDragging = true;
        isHovered = false;
        transform.SetAsLastSibling();

        // 드래그 중 카드 아래의 적 UI(CombatantView)를 레이캐스트로 감지할 수 있도록 차단 해제
        if (canvasGroup != null)
        {
            canvasGroup.blocksRaycasts = false;
        }

        MoveToPointer(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging)
        {
            return;
        }

        MoveToPointer(eventData);

        EnemyUnit hoveredEnemy = FindHoveredAliveEnemy(eventData);
        if (cardInstance != null && cardInstance.GetTargetType() == CardTargetType.SingleEnemy)
        {
            if (onDragHoverEnemyCallback != null)
            {
                onDragHoverEnemyCallback.Invoke(hoveredEnemy);
            }
        }

        bool readyToPlay = IsInPlayZone(hoveredEnemy);
        UpdateBorderAndBgColor(readyToPlay);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragging)
        {
            return;
        }

        isDragging = false;
        isHovered = false;

        if (canvasGroup != null)
        {
            canvasGroup.blocksRaycasts = true;
        }

        EnemyUnit hoveredEnemy = FindHoveredAliveEnemy(eventData);
        if (onDragHoverEnemyCallback != null)
        {
            onDragHoverEnemyCallback.Invoke(null);
        }

        if (IsInPlayZone(hoveredEnemy) && onDropPlayCallback != null)
        {
            onDropPlayCallback.Invoke(cardInstance, hoveredEnemy);
        }
        else
        {
            // 사용 영역 밖에서 놓으면 색상 복원 후 Update에서 부드럽게 손패 원위치 복귀
            UpdateBorderAndBgColor(false);
        }
    }

    private void MoveToPointer(PointerEventData eventData)
    {
        if (rectTransform == null || parentRect == null)
        {
            return;
        }

        Vector2 localPoint;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, eventData.position, eventData.pressEventCamera, out localPoint))
        {
            rectTransform.anchoredPosition = localPoint;
        }
    }

    // 현재 드롭하면 카드가 발동될 영역인지 판정
    private bool IsInPlayZone(EnemyUnit hoveredEnemy)
    {
        if (cardInstance == null || rectTransform == null)
        {
            return false;
        }

        if (cardInstance.GetTargetType() == CardTargetType.SingleEnemy && hoveredEnemy != null)
        {
            return true;
        }

        return (rectTransform.anchoredPosition.y - baseAnchoredPosition.y) >= DragPlayThresholdY;
    }

    // 현재 포인터 아래에 살아있는 적 CombatantView가 있는지 탐색
    private EnemyUnit FindHoveredAliveEnemy(PointerEventData eventData)
    {
        if (eventData == null)
        {
            return null;
        }

        GameObject hoveredObj = eventData.pointerCurrentRaycast.gameObject;
        if (hoveredObj == null)
        {
            return null;
        }

        CombatantView view = hoveredObj.GetComponentInParent<CombatantView>();
        if (view == null)
        {
            return null;
        }

        EnemyUnit enemy = view.GetEnemyUnit();
        if (enemy == null || enemy.IsDead)
        {
            return null;
        }

        return enemy;
    }

    private void UpdateBorderAndBgColor(bool readyToPlayHighlight)
    {
        if (cardInstance == null)
        {
            return;
        }

        Color accent = GetAccentColor(cardInstance.GetCardType());
        if (BorderImage != null)
        {
            if (readyToPlayHighlight)
            {
                BorderImage.color = new Color(0.25f, 1.0f, 0.55f, 1f); // 발동 가능 영역 진입 시 네온 그린 하이라이트
            }
            else
            {
                BorderImage.color = isPlayable ? accent : new Color(0.35f, 0.38f, 0.45f, 0.7f);
            }
        }

        if (BackgroundImage != null)
        {
            BackgroundImage.color = isPlayable
                ? new Color(0.08f, 0.11f, 0.18f, 0.96f)
                : new Color(0.06f, 0.07f, 0.10f, 0.72f);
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
