# AGENTS.md — PROJECT_CARD (`srpg` 브랜치)

## 1. 프로젝트 개요
- 장르/내용: 카드 없는 정통 5×5 타일 그리드 SRPG (최대 아군 4인 파티 · 속도(SPD) 순 개별 턴제 · Unity 6)
- 브랜치 정책: `master` 브랜치에 기존 카드 게임 버전 보존, `srpg` 브랜치에서 SRPG 개발 진행
- 엔진 및 주요 패키지: Unity `6000.3.13f1`, URP `17.3.0`, New Input System `1.19.0`, uGUI/TextMeshPro, DOTween (`Assets/Plugins/Demigiant/DOTween`), Unity Test Framework `1.6.0`
- 응답 및 주석 언어: 한국어

## 2. 폴더 구조 (지도)
- `Assets/_Project/Scripts/Common/` — 공용 열거형(`SrpgEnums`)
- `Assets/_Project/Scripts/Battle/` — 상태이상 컨테이너(`StatusContainer`)
- `Assets/_Project/Scripts/SRPG/` — 순수 C# SRPG 엔진(`SkillData`, `UnitData`, `TacticalUnit`, `SrpgGridMap`, `TurnOrderQueue`, `SrpgEnemyAI`, `TacticalBattleManager`)
- `Assets/_Project/Scripts/UI/` — 5×5 전술 UI·연출·사운드·모바일 최적화 계층(`ProjectCard.UI.asmdef`: `GridTileView`, `SrpgBattleSceneController`, `BattleJuiceHelper`, `FloatingTextView`, `BattleAudioManager`, `SafeAreaFitter`)
- `Assets/_Project/Scripts/Editor/` — 에디터 원클릭 셋업 툴(`ProjectCard.Editor.asmdef`: `SrpgTestSceneBuilder` — `ProjectCard > Setup SRPG 5x5 Battle Test Scene`)
- `Assets/_Project/Tests/EditMode/` — SRPG 그리드·턴 순서·전투·AI·상태이상·연출 EditMode 단위 테스트 (`ProjectCard.Tests.EditMode`)
- `Assets/Plugins/Demigiant/DOTween/` — 서드파티 연출 플러그인 (수정 금지)

## 3. 아키텍처 핵심 규칙 (반드시 준수)
- **순수 C# 도메인 분리 유지**: `Common/`, `Battle/`, `SRPG/`의 게임 규칙 로직은 `MonoBehaviour`나 UI(`UnityEngine.UI`)에 직접 의존하지 말 것
- **UI/연출 계층 분리**: UI 스크립트는 `Assets/_Project/Scripts/UI/`에 두고, `TacticalBattleManager`·`TacticalUnit`의 `event Action`을 구독하는 단방향 구조로만 연결할 것
- **데이터와 런타임 상태 분리**: `UnitData`, `SkillData`(`ScriptableObject`) 필드를 런타임에 직접 수정하지 말고 `TacticalUnit`에서 상태를 관리할 것
- **코드 컨벤션**: 글로벌 네임스페이스, 한국어 주석, 프로퍼티(`{ get; set; }`, `=>`) 미사용(일반 필드 및 메서드 사용)

## 4. 절대 금지 사항
- `Library/`, `Logs/`, `UserSettings/`, `Assets/Plugins/` 내부 파일 임의 수정·삭제 금지
- `.meta` 파일 임의 삭제 또는 GUID 변경 금지 (파일 이동/이름 변경 시 반드시 `.meta` 함께 처리)
- `Packages/manifest.json` 및 `ProjectSettings/`를 사용자 승인 없이 수정 금지
- 기존 순수 C# 엔진 클래스(`TacticalBattleManager`, `SrpgGridMap`, `TurnOrderQueue`, `TacticalUnit` 등)를 `MonoBehaviour`로 변경 금지
