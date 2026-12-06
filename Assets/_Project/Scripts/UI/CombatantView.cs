using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 플레이어 또는 적 1체의 전투 UI(이름, HP바, 실드, 상태이상, 적 의도, 타겟 조준 하이라이트)
public class CombatantView : MonoBehaviour, IPointerClickHandler
{
    [Header("공통 UI 참조")]
    public Image BodyImage;
    public Image TargetOutlineImage;
    public Image HpFillImage;
    public TMP_Text NameText;
    public TMP_Text HpText;
    public TMP_Text ShieldText;
    public TMP_Text StatusText;
    public TMP_Text IntentText;

    private Combatant unit;
    private EnemyUnit enemyUnit;
    private Combatant playerRef;
    private Action<EnemyUnit> onEnemyClicked;

    // 플레이어 또는 적 유닛을 바인딩하고 변경 이벤트를 구독
    public void Bind(Combatant targetUnit, Combatant playerForIntentPreview = null, Action<EnemyUnit> enemyClickCallback = null)
    {
        Unbind();

        unit = targetUnit;
        enemyUnit = targetUnit as EnemyUnit;
        playerRef = playerForIntentPreview;
        onEnemyClicked = enemyClickCallback;

        if (unit != null)
        {
            unit.OnHpChanged += HandleHpChanged;
            unit.OnShieldChanged += HandleShieldChanged;
            unit.OnDied += HandleDied;
            unit.Status.OnChanged += RefreshAll;
        }

        if (enemyUnit != null)
        {
            enemyUnit.OnIntentChanged += HandleIntentChanged;
        }

        if (playerRef != null && playerRef != unit)
        {
            playerRef.Status.OnChanged += RefreshIntentOnly;
        }

        SetTargeted(false);
        RefreshAll();
    }

    // 이벤트 구독 해제
    public void Unbind()
    {
        if (unit != null)
        {
            unit.OnHpChanged -= HandleHpChanged;
            unit.OnShieldChanged -= HandleShieldChanged;
            unit.OnDied -= HandleDied;
            unit.Status.OnChanged -= RefreshAll;
        }

        if (enemyUnit != null)
        {
            enemyUnit.OnIntentChanged -= HandleIntentChanged;
        }

        if (playerRef != null && playerRef != unit)
        {
            playerRef.Status.OnChanged -= RefreshIntentOnly;
        }
    }

    private void OnDestroy()
    {
        Unbind();
    }

    // 현재 바인딩된 적 유닛 반환 (플레이어 뷰이면 null)
    public EnemyUnit GetEnemyUnit()
    {
        return enemyUnit;
    }

    // 현재 조준 타겟인지 시각적 하이라이트 설정
    public void SetTargeted(bool isTargeted)
    {
        if (TargetOutlineImage != null)
        {
            TargetOutlineImage.enabled = isTargeted && unit != null && !unit.IsDead;
        }
    }

    // 전체 UI 텍스트 및 바 갱신
    public void RefreshAll()
    {
        if (unit == null)
        {
            return;
        }

        if (NameText != null)
        {
            NameText.text = unit.Name;
        }

        HandleHpChanged(unit.CurrentHp, unit.MaxHp);
        HandleShieldChanged(unit.Shield);

        if (StatusText != null)
        {
            StatusText.text = BattleUiFormatter.FormatStatuses(unit.Status);
        }

        RefreshIntentOnly();

        if (BodyImage != null)
        {
            if (unit.IsDead)
            {
                BodyImage.color = new Color(0.2f, 0.2f, 0.25f, 0.45f);
            }
            else if (enemyUnit != null)
            {
                BodyImage.color = new Color(0.85f, 0.2f, 0.35f, 0.9f);
            }
            else
            {
                BodyImage.color = new Color(0.0f, 0.78f, 0.95f, 0.9f);
            }
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (enemyUnit == null || enemyUnit.IsDead)
        {
            return;
        }

        if (onEnemyClicked != null)
        {
            onEnemyClicked.Invoke(enemyUnit);
        }
    }

    private void HandleHpChanged(int currentHp, int maxHp)
    {
        if (HpText != null)
        {
            HpText.text = BattleUiFormatter.FormatHp(currentHp, maxHp);
        }
        if (HpFillImage != null)
        {
            float ratio = maxHp > 0 ? Mathf.Clamp01((float)currentHp / maxHp) : 0f;
            HpFillImage.fillAmount = ratio;
            RectTransform fillRect = HpFillImage.rectTransform;
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(ratio, 1f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
        }
    }

    private void HandleShieldChanged(int shield)
    {
        if (ShieldText != null)
        {
            ShieldText.text = BattleUiFormatter.FormatShield(shield);
        }
    }

    private void HandleDied(Combatant deadUnit)
    {
        SetTargeted(false);
        RefreshAll();
    }

    private void HandleIntentChanged(EnemyActionData action)
    {
        RefreshIntentOnly();
    }

    private void RefreshIntentOnly()
    {
        if (IntentText == null)
        {
            return;
        }

        if (enemyUnit == null)
        {
            IntentText.text = "";
            return;
        }

        IntentText.text = BattleUiFormatter.FormatEnemyIntent(enemyUnit, playerRef);
    }
}
