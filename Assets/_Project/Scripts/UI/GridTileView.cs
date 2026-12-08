using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 타일 하이라이트 표시 상태
public enum TileHighlightMode
{
    None,
    Move,
    Attack,
    Support
}

// 5x5 SRPG 전장의 개별 타일 1칸 뷰 (지형, 하이라이트, 유닛 HP바, 클릭 입력, 플로팅 텍스트)
public class GridTileView : MonoBehaviour, IPointerClickHandler
{
    [Header("타일 UI 참조")]
    public Image TileBgImage;
    public Image HighlightOverlayImage;
    public Image ActiveBorderImage;
    public TMP_Text TerrainLabel;

    [Header("유닛 표시 참조")]
    public GameObject UnitRoot;
    public Image UnitBadgeImage;
    public TMP_Text UnitNameText;
    public Image HpFillImage;
    public TMP_Text HpText;

    private Vector2Int coord;
    private Action<Vector2Int> onTileClicked;
    private TMP_FontAsset popupFont;

    public void Initialize(Vector2Int tileCoord, Action<Vector2Int> clickCallback, TMP_FontAsset font)
    {
        coord = tileCoord;
        onTileClicked = clickCallback;
        popupFont = font;
    }

    public Vector2Int GetCoord()
    {
        return coord;
    }

    // 타일 지형, 점유 유닛, 하이라이트, 현재 턴 강조 상태를 한 번에 갱신
    public void Refresh(TileType terrain, TacticalUnit unit, TileHighlightMode highlight, bool isActiveUnitTile)
    {
        if (TileBgImage != null)
        {
            switch (terrain)
            {
                case TileType.Obstacle:
                    TileBgImage.color = new Color(0.16f, 0.17f, 0.21f, 1f);
                    break;
                case TileType.Cover:
                    TileBgImage.color = new Color(0.08f, 0.20f, 0.22f, 1f);
                    break;
                default:
                    bool checker = ((coord.x + coord.y) % 2) == 0;
                    TileBgImage.color = checker
                        ? new Color(0.07f, 0.10f, 0.16f, 1f)
                        : new Color(0.09f, 0.12f, 0.19f, 1f);
                    break;
            }
        }

        if (TerrainLabel != null)
        {
            if (terrain == TileType.Obstacle) TerrainLabel.text = "장애물";
            else if (terrain == TileType.Cover) TerrainLabel.text = "엄폐 +3";
            else TerrainLabel.text = "";
        }

        if (HighlightOverlayImage != null)
        {
            switch (highlight)
            {
                case TileHighlightMode.Move:
                    HighlightOverlayImage.enabled = true;
                    HighlightOverlayImage.color = new Color(0.0f, 0.72f, 1.0f, 0.34f); // 파랑
                    break;
                case TileHighlightMode.Attack:
                    HighlightOverlayImage.enabled = true;
                    HighlightOverlayImage.color = new Color(1.0f, 0.22f, 0.35f, 0.38f); // 빨강
                    break;
                case TileHighlightMode.Support:
                    HighlightOverlayImage.enabled = true;
                    HighlightOverlayImage.color = new Color(0.20f, 0.95f, 0.55f, 0.36f); // 초록
                    break;
                default:
                    HighlightOverlayImage.enabled = false;
                    break;
            }
        }

        if (ActiveBorderImage != null)
        {
            ActiveBorderImage.enabled = isActiveUnitTile;
        }

        bool hasAliveUnit = unit != null && !unit.IsDead();
        if (UnitRoot != null)
        {
            UnitRoot.SetActive(hasAliveUnit);
        }

        if (hasAliveUnit)
        {
            if (UnitBadgeImage != null)
            {
                UnitBadgeImage.color = unit.Team == TeamSide.Ally
                    ? new Color(0.05f, 0.65f, 0.92f, 0.95f)
                    : new Color(0.86f, 0.22f, 0.34f, 0.95f);
            }
            if (UnitNameText != null)
            {
                UnitNameText.text = unit.UnitName;
            }
            if (HpText != null)
            {
                string shieldPart = unit.Shield > 0 ? (" +" + unit.Shield) : "";
                HpText.text = unit.CurrentHp + "/" + unit.MaxHp + shieldPart;
            }
            if (HpFillImage != null)
            {
                float ratio = unit.MaxHp > 0 ? Mathf.Clamp01((float)unit.CurrentHp / unit.MaxHp) : 0f;
                RectTransform fillRect = HpFillImage.rectTransform;
                fillRect.anchorMin = new Vector2(0f, 0f);
                fillRect.anchorMax = new Vector2(ratio, 1f);
                fillRect.offsetMin = Vector2.zero;
                fillRect.offsetMax = Vector2.zero;
            }
        }
    }

    // 이 타일 위에서 피해/회복 플로팅 텍스트 생성
    public void SpawnPopup(string text, Color color)
    {
        if (string.IsNullOrEmpty(text)) return;

        GameObject obj = new GameObject("TileFloatingText");
        obj.transform.SetParent(transform, false);

        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, 20f);
        rect.sizeDelta = new Vector2(200f, 44f);

        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        tmp.fontSize = 26;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;

        FloatingTextView ft = obj.AddComponent<FloatingTextView>();
        ft.Label = tmp;
        ft.Initialize(text, color, popupFont);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (onTileClicked != null)
        {
            onTileClicked.Invoke(coord);
        }
    }
}
