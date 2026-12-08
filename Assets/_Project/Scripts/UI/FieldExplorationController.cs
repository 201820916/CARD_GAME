using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 필드 위 순찰 적 1개(접촉·발각 시 전투 발생)의 설정
[Serializable]
public class FieldEnemyPatrol
{
    public string PatrolName;
    public RectTransform EnemyRect;
    public RectTransform VisionConeRect;
    public Vector2 PointA;
    public Vector2 PointB;
    public float PatrolSpeed = 120f;
    public List<UnitData> EncounterEnemies = new List<UnitData>();

    [NonSerialized] public bool IsDefeated;
    [NonSerialized] public bool MovingToB = true;
    [NonSerialized] public Vector2 FacingDir = Vector2.left;
}

// 2D 필드에서 주인공을 WASD/화살표 또는 클릭으로 이동시키고, 적과 접촉/발각 시 5x5 SRPG 전투로 전환하는 컨트롤러
public class FieldExplorationController : MonoBehaviour
{
    [Header("필드 & 전투 루트 전환")]
    public GameObject FieldRoot;
    public GameObject BattleRoot;
    public SrpgBattleSceneController BattleController;
    public BattleAudioManager AudioManager;

    [Header("플레이어 이동 설정")]
    public RectTransform FieldAreaRect;
    public RectTransform PlayerRect;
    public float PlayerMoveSpeed = 320f;
    public Vector2 FieldMinBounds = new Vector2(-780f, -340f);
    public Vector2 FieldMaxBounds = new Vector2(780f, 340f);

    [Header("접촉 & 시야 발각 판정 설정")]
    public float ContactRadius = 68f;
    public float VisionRange = 230f;
    public float VisionHalfAngleDeg = 32f;
    public float EncounterAlertDelay = 0.55f;

    [Header("필드 순찰 적 목록 & 안내 UI")]
    public List<FieldEnemyPatrol> Patrols = new List<FieldEnemyPatrol>();
    public TMP_Text FieldHintText;
    public GameObject AlertBanner;
    public TMP_Text AlertBannerText;

    private bool isInBattle = false;
    private bool isTriggeringEncounter = false;
    private bool hasClickTarget = false;
    private Vector2 clickTargetPos = Vector2.zero;
    private FieldEnemyPatrol activePatrol = null;

    private void Start()
    {
        if (BattleController != null)
        {
            BattleController.StartBattleAutomatically = false;
            BattleController.SetBattleFinishedCallback(HandleBattleFinished);
        }

        EnterFieldMode();
    }

    private void Update()
    {
        if (isInBattle || isTriggeringEncounter)
        {
            return;
        }

        UpdatePlayerMovement();
        UpdateEnemyPatrols();
        CheckEncounters();
    }

    // 필드 탐색 모드로 전환
    public void EnterFieldMode()
    {
        isInBattle = false;
        isTriggeringEncounter = false;
        hasClickTarget = false;

        if (FieldRoot != null) FieldRoot.SetActive(true);
        if (BattleRoot != null) BattleRoot.SetActive(false);
        if (AlertBanner != null) AlertBanner.SetActive(false);

        int remaining = 0;
        for (int i = 0; i < Patrols.Count; i++)
        {
            FieldEnemyPatrol p = Patrols[i];
            if (p == null) continue;
            if (p.EnemyRect != null)
            {
                p.EnemyRect.gameObject.SetActive(!p.IsDefeated);
            }
            if (!p.IsDefeated) remaining++;
        }

        if (FieldHintText != null)
        {
            FieldHintText.text = remaining > 0
                ? ("WASD / 화살표 / 화면 클릭으로 이동  |  남은 적 분대: " + remaining + " (접촉 또는 시야 발각 시 5x5 전투 진입)")
                : "구역의 모든 적 분대를 소탕했습니다! (R 키로 필드 초기화)";
        }
    }

    private void UpdatePlayerMovement()
    {
        if (PlayerRect == null) return;

        // R 키로 모든 적 리스폰(테스트 편의)
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            ResetField();
            return;
        }

        Vector2 input = Vector2.zero;
        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) input.y += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) input.y -= 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) input.x -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) input.x += 1f;
        }

        // 마우스/터치 클릭 이동 지원
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && FieldAreaRect != null)
        {
            Vector2 screenPos = Mouse.current.position.ReadValue();
            Vector2 localPoint;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(FieldAreaRect, screenPos, null, out localPoint))
            {
                clickTargetPos = FieldEncounterDetector.ClampToBounds(localPoint, FieldMinBounds, FieldMaxBounds);
                hasClickTarget = true;
            }
        }

        Vector2 currentPos = PlayerRect.anchoredPosition;
        if (input.sqrMagnitude > 0.01f)
        {
            hasClickTarget = false;
            Vector2 next = currentPos + input.normalized * PlayerMoveSpeed * Time.deltaTime;
            PlayerRect.anchoredPosition = FieldEncounterDetector.ClampToBounds(next, FieldMinBounds, FieldMaxBounds);
        }
        else if (hasClickTarget)
        {
            Vector2 toTarget = clickTargetPos - currentPos;
            float step = PlayerMoveSpeed * Time.deltaTime;
            if (toTarget.magnitude <= step)
            {
                PlayerRect.anchoredPosition = clickTargetPos;
                hasClickTarget = false;
            }
            else
            {
                PlayerRect.anchoredPosition = currentPos + toTarget.normalized * step;
            }
        }
    }

    private void UpdateEnemyPatrols()
    {
        for (int i = 0; i < Patrols.Count; i++)
        {
            FieldEnemyPatrol p = Patrols[i];
            if (p == null || p.IsDefeated || p.EnemyRect == null) continue;

            Vector2 target = p.MovingToB ? p.PointB : p.PointA;
            Vector2 current = p.EnemyRect.anchoredPosition;
            Vector2 toTarget = target - current;
            float step = p.PatrolSpeed * Time.deltaTime;

            if (toTarget.magnitude <= step)
            {
                p.EnemyRect.anchoredPosition = target;
                p.MovingToB = !p.MovingToB;
            }
            else
            {
                Vector2 dir = toTarget.normalized;
                p.FacingDir = dir;
                p.EnemyRect.anchoredPosition = current + dir * step;
            }

            // 시야 원뿔(VisionConeRect)을 이동 방향으로 회전
            if (p.VisionConeRect != null && p.FacingDir.sqrMagnitude > 0.001f)
            {
                float angle = Mathf.Atan2(p.FacingDir.y, p.FacingDir.x) * Mathf.Rad2Deg;
                p.VisionConeRect.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
        }
    }

    private void CheckEncounters()
    {
        if (PlayerRect == null) return;
        Vector2 playerPos = PlayerRect.anchoredPosition;

        for (int i = 0; i < Patrols.Count; i++)
        {
            FieldEnemyPatrol p = Patrols[i];
            if (p == null || p.IsDefeated || p.EnemyRect == null) continue;

            EncounterTriggerType trigger = FieldEncounterDetector.CheckEncounter(
                playerPos,
                p.EnemyRect.anchoredPosition,
                p.FacingDir,
                ContactRadius,
                VisionRange,
                VisionHalfAngleDeg);

            if (trigger != EncounterTriggerType.None)
            {
                StartCoroutine(TriggerEncounterSequence(p, trigger));
                return;
            }
        }
    }

    private IEnumerator TriggerEncounterSequence(FieldEnemyPatrol patrol, EncounterTriggerType trigger)
    {
        isTriggeringEncounter = true;
        activePatrol = patrol;

        if (AudioManager != null) AudioManager.PlayAttackHit();

        if (AlertBanner != null)
        {
            AlertBanner.SetActive(true);
            if (AlertBannerText != null)
            {
                string reason = trigger == EncounterTriggerType.Spotted ? "적의 시야에 발각됨!" : "적과 접촉!";
                AlertBannerText.text = reason + "\n[" + patrol.PatrolName + "] 전투 돌입!";
            }
        }

        yield return new WaitForSeconds(EncounterAlertDelay);

        if (AlertBanner != null) AlertBanner.SetActive(false);
        if (FieldRoot != null) FieldRoot.SetActive(false);
        if (BattleRoot != null) BattleRoot.SetActive(true);

        isInBattle = true;
        isTriggeringEncounter = false;

        if (BattleController != null)
        {
            if (patrol.EncounterEnemies != null && patrol.EncounterEnemies.Count > 0)
            {
                BattleController.EnemyEncounterData = new List<UnitData>(patrol.EncounterEnemies);
            }
            BattleController.StartNewBattle();
        }
    }

    // 5x5 SRPG 전투 종료 후 결과 버튼 클릭 시 호출
    private void HandleBattleFinished(bool isVictory)
    {
        if (isVictory && activePatrol != null)
        {
            activePatrol.IsDefeated = true;
        }
        else if (!isVictory && PlayerRect != null)
        {
            // 패배 시 안전한 시작 지점으로 복귀
            PlayerRect.anchoredPosition = new Vector2(-620f, 0f);
        }

        activePatrol = null;
        EnterFieldMode();
    }

    private void ResetField()
    {
        if (PlayerRect != null) PlayerRect.anchoredPosition = new Vector2(-620f, 0f);
        for (int i = 0; i < Patrols.Count; i++)
        {
            if (Patrols[i] != null)
            {
                Patrols[i].IsDefeated = false;
                Patrols[i].MovingToB = true;
                if (Patrols[i].EnemyRect != null)
                {
                    Patrols[i].EnemyRect.anchoredPosition = Patrols[i].PointA;
                }
            }
        }
        EnterFieldMode();
    }
}
