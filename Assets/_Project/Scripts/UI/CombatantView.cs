using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 플레이어 또는 적 1체의 전투 UI(HP바, 실드, 상태이상, 적 의도, 피격 흔들림, 플로팅 텍스트, 효과음)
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

    [Header("Step 5 연출 & 사운드 참조")]
    public RectTransform PopupAnchor;
    public TMP_FontAsset PopupFont;
    public BattleAudioManager AudioManager;
    public float ShakeDuration = 0.22f;
    public float ShakeIntensity = 14f;

    private Combatant unit;
    private EnemyUnit enemyUnit;
    private Combatant playerRef;
    private Action<EnemyUnit> onEnemyClicked;

    private int lastKnownShield = 0;
    private float shakeTimer = 0f;
    private Vector2 bodyBasePos = Vector2.zero;
    private bool hasBodyBasePos = false;

    private void Awake()
    {
        if (BodyImage != null)
        {
            bodyBasePos = BodyImage.rectTransform.anchoredPosition;
            hasBodyBasePos = true;
        }
    }

    private void Update()
    {
        if (shakeTimer > 0f && BodyImage != null && hasBodyBasePos)
        {
            shakeTimer -= Time.unscaledDeltaTime;
            if (shakeTimer <= 0f)
            {
                BodyImage.rectTransform.anchoredPosition = bodyBasePos;
            }
            else
            {
                float offsetX = Mathf.Sin(shakeTimer * 55f) * ShakeIntensity * (shakeTimer / ShakeDuration);
                BodyImage.rectTransform.anchoredPosition = bodyBasePos + new Vector2(offsetX, 0f);
            }
        }
    }

    // 플레이어 또는 적 유닛을 바인딩하고 변경 이벤트를 구독
    public void Bind(Combatant targetUnit, Combatant playerForIntentPreview = null, Action<EnemyUnit> enemyClickCallback = null)
    {
        Unbind();

        unit = targetUnit;
        enemyUnit = targetUnit as EnemyUnit;
        playerRef = playerForIntentPreview;
        onEnemyClicked = enemyClickCallback;
        lastKnownShield = unit != null ? unit.Shield : 0;

        if (unit != null)
        {
            unit.OnHpChanged += HandleHpChanged;
            unit.OnShieldChanged += HandleShieldChanged;
            unit.OnDamaged += HandleDamaged;
            unit.OnHealed += HandleHealed;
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
            unit.OnDamaged -= HandleDamaged;
            unit.OnHealed -= HandleHealed;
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

    public EnemyUnit GetEnemyUnit()
    {
        return enemyUnit;
    }

    public void SetTargeted(bool isTargeted)
    {
        if (TargetOutlineImage != null)
        {
            TargetOutlineImage.enabled = isTargeted && unit != null && !unit.IsDead;
        }
    }

    // 전체 UI 텍스트 및 바·스프라이트 갱신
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
        UpdateShieldLabelOnly(unit.Shield);

        if (StatusText != null)
        {
            StatusText.text = BattleUiFormatter.FormatStatuses(unit.Status);
        }

        RefreshIntentOnly();

        if (BodyImage != null)
        {
            if (enemyUnit != null && enemyUnit.Data != null && enemyUnit.Data.Artwork != null)
            {
                BodyImage.sprite = enemyUnit.Data.Artwork;
                BodyImage.color = unit.IsDead ? new Color(0.35f, 0.35f, 0.4f, 0.45f) : Color.white;
            }
            else if (unit.IsDead)
            {
                BodyImage.color = new Color(0.2f, 0.2f, 0.25f, 0.45f);
            }
            else if (enemyUnit != null)
            {
                BodyImage.color = new Color(0.85f, 0.2f, 0.35f, 0.92f);
            }
            else
            {
                BodyImage.color = new Color(0.0f, 0.78f, 0.95f, 0.92f);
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
        int diff = shield - lastKnownShield;
        lastKnownShield = shield;
        UpdateShieldLabelOnly(shield);

        if (diff > 0)
        {
            SpawnFloatingText(BattleJuiceHelper.FormatShieldGainPopup(diff), new Color(0.25f, 0.92f, 1f, 1f));
            if (AudioManager != null) AudioManager.PlayShieldGain();
        }
    }

    private void HandleDamaged(int actualHpDamage, bool ignoredShield)
    {
        shakeTimer = ShakeDuration;
        string msg = BattleJuiceHelper.FormatDamagePopup(actualHpDamage, ignoredShield);
        Color color = actualHpDamage <= 0
            ? new Color(0.45f, 0.88f, 1f, 1f)
            : (ignoredShield ? new Color(0.75f, 0.35f, 1f, 1f) : new Color(1f, 0.3f, 0.38f, 1f));

        SpawnFloatingText(msg, color);
        if (AudioManager != null) AudioManager.PlayAttackHit();
    }

    private void HandleHealed(int actualHealed)
    {
        if (actualHealed <= 0) return;
        SpawnFloatingText(BattleJuiceHelper.FormatHealPopup(actualHealed), new Color(0.25f, 1f, 0.55f, 1f));
        if (AudioManager != null) AudioManager.PlayHeal();
    }

    private void UpdateShieldLabelOnly(int shield)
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
        if (IntentText == null) return;
        if (enemyUnit == null)
        {
            IntentText.text = "";
            return;
        }

        IntentText.text = BattleUiFormatter.FormatEnemyIntent(enemyUnit, playerRef);
    }

    private void SpawnFloatingText(string message, Color color)
    {
        if (string.IsNullOrEmpty(message)) return;

        Transform parent = PopupAnchor != null ? (Transform)PopupAnchor : transform;
        GameObject obj = new GameObject("FloatingText");
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(UnityEngine.Random.Range(-25f, 25f), 40f);
        rect.sizeDelta = new Vector2(260f, 52f);

        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        tmp.fontSize = 30;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;

        FloatingTextView ft = obj.AddComponent<FloatingTextView>();
        ft.Label = tmp;
        TMP_FontAsset fontToUse = PopupFont != null ? PopupFont : (NameText != null ? NameText.font : null);
        ft.Initialize(message, color, fontToUse);
    }
}
