# SkySeoul Unity 7 Git 업데이트 및 후속 계획 (2026-11-12)

## 완료 범위

사용자 승인 기준: 루트 upstream/master(Unity 7000.0.0a7), 나머지 18개 저장소 upstream/main에서 battle-repact 브랜치를 만들고 기존 작업 스냅샷을 병합했다. 원격 push는 하지 않았다. Unity는 실행하거나 임포트하지 않았다.

Assets/리팩 작업 저장소는 업데이트 대상에서 제외했다. Assets/Editor 및 리팩 폴더의 백업 대상 768개 파일은 SHA-256 비교 결과 변경이 없다. 루트의 기존 미추적 작업 폴더도 유지했다.

## 주요 충돌 처리

- Packages: 팀 Unity 7 manifest와 lock을 기준으로 기존 embedded AutoCreationTool 항목을 보존했다.
- SkillComponent: 모듈화의 Play/Stop/Part/AttackBox/Initialize API와 비활성 상태 복원, 팀 RobotSplitAttack의 Caster 및 시작/갱신/종료 콜백을 함께 유지했다. 재시작·중단·외부 비활성화 시 종료 콜백을 한 번 호출한다.
- ParticlePlayer: 기존 핸들 기반 재생·추적·회수 기능을 보존하고 프리팹 키만 Unity 7 EntityId로 이관했다. 재생 핸들은 int를 유지했다.
- Behavior: Unity 7 직렬화와 .NET 타입 이름을 팀 버전으로 유지했다. 기존 ST_ActionCore 등 모듈화 자산은 보존했다. 로컬에서 삭제한 FPSPlayableCharacter Test/ZombieGirlBT는 삭제를 유지했다(현재 runtime/scenes/Resources 참조 검색 결과 없음).
- PerformDieEvent/PerformExplosion: 같은 NodeDescription ID와 같은 실행 코드를 가진 중복 타입을 발견했다. 사용 참조가 없는 이전 이름 PerformDieEvent를 제거하고 팀 PerformExplosion 및 MovingProp 그래프를 유지했다. 원본은 백업 스냅샷에 있다.
- Animator: Git의 유사도 기반 이름 변경 추정으로 다른 컨트롤러가 섞이는 것을 피했다. 로컬 PlayerAC/NormalZombieAC 및 GUID를 그대로 보존하고 팀 playablecharacterACTest도 별도 파일로 유지했다. grabZombie의 로컬 stun 전환과 참조를 보존했다.
- 플레이어/몬스터 프리팹: 로컬 모듈화 Actor, 무기, 그래프 및 Blackboard override 연결을 보존했다.
- TitleMapTest: 로컬 GUID와 빌드 설정의 일치를 유지했다. 팀 Parry 씬 빌드 항목도 포함했다.
- 렌더 설정: Unity 7 URP GlobalSettings 버전을 유지했다. ShieldEffect/HexShield는 팀 파일이 HDRP 전용 include를 사용하지만 프로젝트 manifest와 GraphicsSettings는 URP이므로 기존 URP 셰이더를 보존했다. 다른 팀 VFX 업데이트는 통합했다. 실제 렌더 검증은 미실시다.
- AutoCreationTool: 기능 변경을 병합하고 로컬 스캔/선택/크레딧 표시 캐시 값을 유지했다.

## 검증과 한계

- 19개 저장소 모두 battle-repact, 미해결 충돌 및 추적 파일 미커밋 변경 없음.
- 각 저장소의 팀 기준 커밋과 이전 작업 스냅샷이 최종 HEAD의 조상임을 확인했다.
- 변경된 Unity YAML 189개: 충돌 표식, 중복 object/managed-reference ID, 누락된 managed-reference 정의 검사 통과.
- 보호 대상 768개 파일 해시 일치.
- 실제 SkillComponent.cs를 사용하는 별도 .NET 모의 환경에서 시작/중단, 재시작, 자연 종료, 외부 비활성화, 빈 스킬 거부 5개 시나리오 통과.
- 위 검사는 Unity 임포트, 전체 Unity 7 컴파일, 셰이더 컴파일, Play Mode 검증을 대체하지 않는다. GUID/런타임 연결의 모든 의미적 정합성을 보증하는 검사도 아니다.

## 백업 및 복구 근거

E:/SkySeoulBackups/GitUpgrade_20261112 에 초기 inventory, fetch 기록, 변경 파일 원본, staged/working patch, 보호 폴더 파일, 검사 스크립트와 결과를 보관했다. 전체 프로젝트/Library 복사본은 아니다.
각 저장소에는 refs/backup/unity7-20261112/head, work 및 해당하는 stash 참조도 보관했다. 기존 수정은 이미 병합했으므로 stash를 다시 pop하면 중복 적용될 수 있다.
검사 결과: validation-final.json. 재검사: node validate.cjs (프로젝트 루트에서 실행).

## 후속 순서

1. **사용자:** Unity 7000.0.0a7로 프로젝트를 열고 업그레이드 임포트. 완료 여부와 Console 오류를 전달.
2. **다음 작업:** 임포트 후 실제 패키지/API 기준으로 우리가 추가한 코드의 호환성 오류 수정. BG 런타임 데이터와 편집기 분리를 유지하며 GraphView 편집기를 Graph Toolkit으로 이관.
3. **다음 작업:** 설치된 Unity 7과 호환되는 MCP/API 연결을 확인하고 구성. 씬 탐색·Console·컴파일·Play Mode 확인이 실제로 가능한지 검증. 아직 구성하지 않았다.
4. **다음 작업:** 첨부된 드론 튜토리얼 전투 지침서 순서로 진행. 새 아키텍처를 늘리기보다 기존 모듈의 연결과 실제 전투 동작을 검증. 최신 지침에서 제외한 Rehearsal 작업은 진행하지 않는다.

## 저장소별 최종 병합 커밋

| 저장소 | 기준 | 커밋 |
|---|---|---|
| . | upstream/master | 582e28fa2c8e |
| Assets/AddressableAssetsData | upstream/main | eb36603e162d |
| Assets/asset-store | upstream/main | 9f373e3b10e8 |
| Assets/documents | upstream/main | 1467508b408d |
| Assets/fonts | upstream/main | ba7340ca787d |
| Assets/levels | upstream/main | d507f4dcda84 |
| Assets/models-characters | upstream/main | ee544c74949a |
| Assets/models-environments | upstream/main | 765558930120 |
| Assets/Resources | upstream/main | cd99b59c87a7 |
| Assets/runtime | upstream/main | 77237b805d49 |
| Assets/scenes | upstream/main | 0b45b10e2013 |
| Assets/scripts | upstream/main | 8c5b245d809e |
| Assets/settings | upstream/main | 73cf031c4535 |
| Assets/share | upstream/main | f5bdd2902879 |
| Assets/sounds | upstream/main | e5b2723282f8 |
| Assets/ui | upstream/main | 40f3dddcd621 |
| Assets/unity-editor | upstream/main | e5ba8386bf92 |
| Assets/vfx | upstream/main | eb3fc1326835 |
| Packages/AutoCreationTool | upstream/main | 988e10891775 |

이 표의 루트 커밋은 병합 완료 시점이다. 이 보고서를 추가하는 문서 커밋은 그 이후에 생성된다.
