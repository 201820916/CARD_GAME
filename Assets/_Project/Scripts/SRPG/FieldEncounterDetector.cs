using UnityEngine;

// 필드 탐색 중 전투 진입 원인
public enum EncounterTriggerType
{
    None,
    Contact,    // 적과 직접 접촉
    Spotted     // 적의 전방 시야각에 발각
}

// 필드에서 플레이어와 적 사이의 접촉·시야 발각을 판정하는 순수 C# 유틸
public static class FieldEncounterDetector
{
    // 접촉 거리 또는 전방 시야각(원뿔) 진입 여부 판정
    public static EncounterTriggerType CheckEncounter(
        Vector2 playerPos,
        Vector2 enemyPos,
        Vector2 enemyFacingDir,
        float contactRadius,
        float visionRange,
        float visionHalfAngleDeg)
    {
        Vector2 toPlayer = playerPos - enemyPos;
        float dist = toPlayer.magnitude;

        if (dist <= contactRadius)
        {
            return EncounterTriggerType.Contact;
        }

        if (dist <= visionRange && enemyFacingDir.sqrMagnitude > 0.0001f)
        {
            Vector2 dirToPlayer = toPlayer / dist;
            Vector2 facing = enemyFacingDir.normalized;
            float dot = Mathf.Clamp(Vector2.Dot(facing, dirToPlayer), -1f, 1f);
            float angleDeg = Mathf.Acos(dot) * Mathf.Rad2Deg;

            if (angleDeg <= visionHalfAngleDeg)
            {
                return EncounterTriggerType.Spotted;
            }
        }

        return EncounterTriggerType.None;
    }

    // 이동 좌표를 필드 경계 안으로 제한
    public static Vector2 ClampToBounds(Vector2 pos, Vector2 minBounds, Vector2 maxBounds)
    {
        return new Vector2(
            Mathf.Clamp(pos.x, minBounds.x, maxBounds.x),
            Mathf.Clamp(pos.y, minBounds.y, maxBounds.y));
    }
}
