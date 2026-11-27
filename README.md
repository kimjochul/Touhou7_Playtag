# 동방요요몽 술래잡기 (Touhou7 PlayTag)

동방요요몽 캐릭터로 만든 최대 4인 온라인 3D 술래잡기 게임. 1인 개발.

- **개발 기간:** 2025.09 ~ 2026.02
- **개발 인원:** 1인 (게임 로직·네트워크·UI 전체)
- **환경:** Unity 6 (6000.1), C#, Photon Fusion 2 (Shared Mode), SimpleKCC, Cinemachine 3, Input System, URP

> Photon SDK(`Assets/Photon`)와 에셋 스토어 에셋(`Assets/Asset Store`)은 재배포 제한·App ID 문제로 저장소에서 제외함. 저장소만으로는 바로 실행되지 않음.

---

## 게임 소개

- 로비에서 방을 만들거나 참가 (공개 / 비밀번호 방)
- 2~4명이 모이면 방장이 시작 → 무작위로 술래 1명 선정
  - 술래: 요우무 / 유유코 중 무작위
  - 도망자: 유카리 / 란 / 첸 중 무작위
- 시작 후 20초 동안 벽이 술래를 막음 → 도망자가 먼저 숨음
- 제한 시간 6분. 술래가 전원을 잡으면 술래 승리, 버티면 도망자 승리
- **E 스킬:** 술래는 잡기 결계(2스택, 10초 충전), 도망자는 사물로 변신해 숨기
- **Q 궁극기:** 경기 중 맵에 "인간의 혼"이 3번 등장. 먼저 먹은 사람만 1회 사용 가능
- 잡히면 그 자리에 새장 생성 → 관전 카메라로 전환
- 광장(최대 10인)에서 캐릭터를 바꿔 보며 대기 가능

---

## 구현 내용

### 1. Host 모드 → Shared 모드 전환
[GameManager.cs](Assets/Scripts/GameManager.cs) · [TH07Player.cs](Assets/Scripts/Player/TH07Player.cs) · [CatchCircle.cs](Assets/Scripts/Player/CatchCircle.cs)

- 서버가 모든 걸 처리하던 Host 구조를, 각자 자기 오브젝트만 권한을 갖는 Shared 구조로 전환
- `Runner.IsServer` 판정을 `Object.HasStateAuthority`로 바꾸고, `FixedUpdateNetwork`마다 권한 가드를 넣어 남의 캐릭터(프록시)에 쓰기가 일어나지 않게 함
- 남의 오브젝트를 바꿀 수 없으므로 "잡힌 본인이 스스로 잡힘 처리" 방식으로 재설계 (새장 스폰·관전 카메라 생성까지 본인 클라이언트에서 처리)

### 2. 방장 이양에도 끊기지 않는 게임 상태
[GameManager.cs](Assets/Scripts/GameManager.cs)

- 게임 타이머, 시작 벽 제거, 혼 등장 시점을 로컬 코루틴 대신 `[Networked] TickTimer`로 관리 → 방장이 나가도 다음 권한자가 그대로 이어받음
- 시작 버튼 표시를 `Render()`에서 매 프레임 권한 기준으로 갱신해 방장 교체에 대응

### 3. 스폰 위임 구조
[GameManager.cs](Assets/Scripts/GameManager.cs)

- 방장은 "누가 몇 번 캐릭터인지"만 `NetworkArray`에 기록
- `GameStarted` 값이 바뀌면 `OnChangedRender`로 각 클라이언트가 자기 캐릭터만 스폰 → Shared 모드의 소유권 규칙을 지키면서 동시 시작
- 술래 선정·캐릭터 배정은 `NetworkRNG(Runner.Tick)`로 결정적 난수 사용

### 4. 요청 → 검증 → 지급 패턴 (아이템 중복 습득 방지)
[Qobject.cs](Assets/Scripts/Player/SkillQ/Qobject.cs) · [GameManager.cs](Assets/Scripts/GameManager.cs)

- 혼에 닿은 플레이어 본인만 습득 요청 RPC 전송, 권한자가 `Taken` 플래그로 검증 후 1명에게만 지급
- 혼 오브젝트는 바로 사라지므로, 씬에 상주하는 GameManager를 거쳐 지급 신호 전달

### 5. 궁극기 상속 구조 (템플릿 메서드)
[BaseSkillQ.cs](Assets/Scripts/Player/SkillQ/BaseSkillQ.cs) · [YoumuSkillQ.cs](Assets/Scripts/Player/SkillQ/YoumuSkillQ.cs) · [YuyukoSkillQ.cs](Assets/Scripts/Player/SkillQ/YuyukoSkillQ.cs) · [RanSkillQ.cs](Assets/Scripts/Player/SkillQ/RanSkillQ.cs) · [YukariSkillQ.cs](Assets/Scripts/Player/SkillQ/YukariSkillQ.cs) · [ChenSkillQ.cs](Assets/Scripts/Player/SkillQ/ChenSkillQ.cs)

- 추상 클래스 `BaseSkillQ`가 입력 감지·사용 가능 여부·UI·권한 체크를 담당하고, 캐릭터 5종은 `UseSkillQ`만 override
- 추가 동작은 `OnSpawned`, `OnFixedUpdateInput` 훅으로 확장
- 캐릭터별 궁극기
  - 요우무: 전방에 잡기 판정 생성 (애니메이션에 맞춰 지연 스폰)
  - 유유코: 15초 비행 + 내 화면의 안개 제거·조명 강화
  - 란: 모든 도망자 머리 위에 표식 생성
  - 유카리: 현재 위치에서 30m 이상 떨어진 지점으로 순간이동 (최대 20회 샘플링)
  - 첸: 분신을 남기고, 분신이 결계에 닿거나 시간이 지나면 고양이로 변신

### 6. 이동 · 스태미나 · 변신
[TH07Player.cs](Assets/Scripts/Player/TH07Player.cs) · [PlayerSkillE.cs](Assets/Scripts/Player/PlayerSkillE.cs) · [PlayerInputScript.cs](Assets/Scripts/Player/PlayerInputScript.cs)

- `INetworkInput` 구조체 + `NetworkButtons`로 입력 전송, `WasPressed`로 눌린 순간만 판정
- SimpleKCC 기반 이동: 지상·공중 가속/감속 분리, 상승·하강 중력 분리
- 점프·착지 시 스쿼시 앤 스트레치 연출
- 스태미나는 `TickTimer`로 회복 지연을 두고, 가득 차면 2초 뒤 게이지 숨김
- 도망자 변신은 `[Networked]` 인덱스 + `OnChangedRender`로 모든 클라이언트에 동기화

### 7. 술래 잡기 결계
[PlayerTagSkill.cs](Assets/Scripts/Player/PlayerTagSkill.cs) · [CatchCircle.cs](Assets/Scripts/Player/CatchCircle.cs)

- 최대 2스택, `TickTimer`로 10초마다 1스택 충전
- 결계는 모든 클라이언트에 복제되고, 각 클라이언트는 "내 캐릭터가 닿았는지"만 검사

### 8. 관전 카메라
[WatchCamera.cs](Assets/Scripts/Player/WatchCamera.cs)

- 잡힌 뒤 로컬에서만 생성, 클릭으로 관전 대상 전환
- `IPlayerLeft` 콜백으로 플레이어가 나가면 목록을 역순으로 정리하고 관전 인덱스 보정

### 9. 로비 · 세션
[UIManager.cs](Assets/Scripts/UIManager.cs)

- Shared 로비(`SessionLobby.Shared`)에서 세션 목록 표시
- `SessionProperties`로 비밀번호 방 구현, 같은 이름의 방 생성 차단
- 접속 중에는 버튼을 잠가 중복 요청 방지

### 10. 사운드 · 설정 · 채팅
[AudioManager.cs](Assets/Scripts/AudioManager.cs) · [SettingManager.cs](Assets/Scripts/SettingManager.cs) · [ChatManager.cs](Assets/Scripts/ChatManager.cs)

- 효과음은 AudioSource 채널을 미리 만들어 두고 쉬고 있는 채널을 순환 재사용 (3D 위치 사운드)
- 해상도·창 모드 변경, 감도·볼륨은 PlayerPrefs로 저장/불러오기
- 채팅은 RPC로 전송, 채팅 중에는 캐릭터 입력 차단
