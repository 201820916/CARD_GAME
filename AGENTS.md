# AGENTS.md — PROJECT_CARD

## 1. 프로젝트 개요
- 장르/내용: 턴제 덱빌딩 카드 게임 (Unity 6)
- 엔진 및 주요 패키지: Unity `6000.3.13f1`, URP `17.3.0`, New Input System `1.19.0`, uGUI, DOTween (`Assets/Plugins/Demigiant/DOTween`), Unity Test Framework `1.6.0`
- 응답 및 주석 언어: 한국어

## 2. 폴더 구조 (지도)
- `Assets/_Project/Scripts/Common/` — 프로젝트 공용 열거형(`CardEnum`) 및 효과 구조체(`CardEffects`)
- `Assets/_Project/Scripts/Cards/` — 카드 데이터(`CardData` ScriptableObject), 런타임 카드(`CardInstance`), 덱/더미 관리(`DeckManager`)
- `Assets/_Project/Scripts/Battle/` — 순수 C# 전투 엔진(`BattleManager`), 전투원 기본 단위(`Combatant`), 상태이상(`StatusContainer`)
- `Assets/_Project/Scripts/Enemy/` — 적 데이터(`EnemyData`, `EnemyActionData`), 적 런타임 유닛(`EnemyUnit`)
- `Assets/_Project/Scripts/Run/` — 1막 미니 런 6스테이지 순수 C# 엔진 및 JSON 저장/복원(`RunEnums`, `RunStageData`, `ShopOffer`, `RunManager`, `RunSaveData`, `RunSaveService`)
- `Assets/_Project/Scripts/UI/` — 전투·런 UI·연출·사운드·모바일 최적화 계층(`ProjectCard.UI.asmdef`: `BattleUiFormatter`, `BattleTargetSelector`, `BattleJuiceHelper`, `FloatingTextView`, `BattleAudioManager`, `SafeAreaFitter`, `CardView`, `HandView`, `CombatantView`, `BattleSceneController`, `RunSceneController`)
- `Assets/_Project/Scripts/Editor/` — 에디터 자동화 툴(`ProjectCard.Editor.asmdef`: `BattleTestSceneBuilder`, `Act1RunSceneBuilder`)
- `Assets/_Project/Tests/EditMode/` — 핵심 전투·덱·상태이상·런·연출·저장 EditMode 단위 테스트 (`ProjectCard.Tests.EditMode`)
- `Assets/500FreeSkillIcons/`, `Assets/kudriavtseva003/GUI Fantasy Kit/`, `Assets/Free UI Click Sound Effects Pack/` — 유니티 에셋 스토어 무료 리소스 3종
- `.agents/` — 하네스 자동화 설정 (`hooks.json`, 가드레일/빌드 검증 스크립트)
- `Assets/Scenes/` — 씬 파일 (`SampleScene.unity`)
- `Assets/Plugins/Demigiant/DOTween/` — 서드파티 연출 플러그인 (수정 금지)

## 3. 아키텍처 핵심 규칙 (반드시 준수)
- **순수 C# 도메인 분리 유지**: `Common/`, `Cards/`, `Battle/`, `Enemy/`의 게임 규칙 로직은 `MonoBehaviour`나 UI(`UnityEngine.UI`, DOTween)에 직접 의존하지 말 것
- **UI/연출 계층 분리**: 추후 UI·씬 연동 스크립트는 별도 폴더(예: `Assets/_Project/Scripts/UI/` 또는 `Presentation/`)에 두고, `BattleManager`·`DeckManager`·`Combatant`의 `event Action`을 구독하는 단방향 구조로만 연결할 것
- **데이터와 런타임 상태 분리**: `CardData`, `EnemyData`(`ScriptableObject`) 필드를 런타임에 직접 수정하지 말고 `CardInstance`, `EnemyUnit`에서 상태를 관리할 것
- **난수 결정성 유지**: 전투·셔플·적 패턴 결정은 `UnityEngine.Random` 대신 주입 가능한 `System.Random` 사용을 유지할 것
- **코드 컨벤션**: 글로벌 네임스페이스, 한국어 주석, 방어적 보정(`CardEffects.EffectiveRepeatCount` 등) 스타일을 유지할 것

## 4. 작업 및 검증 원칙
- 코드 수정 전 관련된 기존 스크립트(`Assets/_Project/Scripts/`)를 먼저 읽고 기존 패턴에 맞출 것
- 3개 이상 파일을 수정하거나 새 계층(UI, 보상, 맵, 세이브 등)을 추가할 때는 코드 작성 전 계획을 먼저 제시할 것
- 스크립트 수정 후 `Assembly-CSharp.csproj` 기준 컴파일 에러가 없는지 확인할 것 (EditMode 테스트 추가 시 테스트 통과 확인)

## 5. 절대 금지 사항
- `Library/`, `Logs/`, `UserSettings/`, `Assets/Plugins/` 내부 파일 임의 수정·삭제 금지
- `.meta` 파일 임의 삭제 또는 GUID 변경 금지 (파일 이동/이름 변경 시 반드시 `.meta` 함께 처리)
- `Packages/manifest.json` 및 `ProjectSettings/`를 사용자 승인 없이 수정 금지
- 기존 순수 C# 엔진 클래스(`BattleManager`, `DeckManager`, `Combatant` 등)를 `MonoBehaviour`로 변경 금지
