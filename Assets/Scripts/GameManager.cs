using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Fusion;
using Fusion.Sockets;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : NetworkBehaviour, INetworkRunnerCallbacks
{
    public static GameManager instance;
    private NetworkRunner _networkRunner;
    public static bool IsGameOverStatic = false;

    [Networked, Capacity(4), OnChangedRender(nameof(OnPlayerRefsChanged))]
    public NetworkArray<PlayerRef> playerRefs => default;
    [Networked] public PlayerRef TagPlayerRef { get; set; }

    [Networked, Capacity(4), OnChangedRender(nameof(OnNicknameChanged))]
    public NetworkArray<NetworkString<_8>> playerNames => default;

    // ===== [Shared 추가] =====
    // Shared 모드에서는 마스터가 남의 캐릭터를 대신 Spawn 할 수 없다.
    // 그래서 마스터는 "누가 몇 번 프리팹을 쓸지"만 정해서 네트워크에 기록하고,
    // 실제 Spawn 은 각 클라이언트가 자기 것만 수행한다.
    [Networked, Capacity(4)] public NetworkArray<int> playerPrefabIndex => default;

    [Networked, OnChangedRender(nameof(OnGameStartedChanged))]
    public NetworkBool GameStarted { get; set; }

    [Networked] public int CatchedPlayerCount { get; set; }
    [Networked] public int TargertPlayerCount { get; set; }

    [Header("플레이어 패널")]
    public TextMeshProUGUI[] playerNameText;
    public Image[] playerImages;
    public GameObject startButton;
    public TextMeshProUGUI playerCountText;
    public bool isPlayerPanelOpen = true;
    public GameObject playerPanel;

    public GameObject[] playerCatched;
    public Sprite[] headSprites;
    public NetworkObject[] playerPrefab;
    public GameObject readyPanel;

    // [Shared 변경] 마스터 이양(Authority Migration)에도 타이머가 살아남도록 Networked 화
    [Networked] public TickTimer GameTimer { get; set; }
    public TextMeshProUGUI timerText;
    public Coroutine timerCoroutine;
    public bool isStart;

    [Header("시작 벽")]
    public NetworkObject wall;
    // [Shared 변경] 로컬 필드였던 것을 Networked 로 변경 (마스터가 바뀌어도 유지)
    [Networked] private NetworkObject WallReference { get; set; }
    [Networked] private TickTimer WallDespawnTimer { get; set; }

    [Header("Special Soul")]
    public GameObject needQ;
    public TextMeshProUGUI notice;
    [Networked] private TickTimer FirstQSpawn { get; set; }
    [Networked] private TickTimer SecondQSpawn { get; set; }
    [Networked] private TickTimer ThirdQSpawn { get; set; }
    [Networked] public TickTimer NoticeTimer { get; set; }


    [Header("Player Win")]
    public GameObject playerWinPanel;
    public Image[] playerWinImages;
    public TextMeshProUGUI[] playerWinNicknameTexts;

    [Header("Tag Player Win")]
    public GameObject tagPlayerWinPanel;
    public Image tagPlayerWinImage;
    public TextMeshProUGUI tagplayerWinNicknameText;

    [Header("Win Images")]
    public Sprite[] winSprites;

    // 내 캐릭터를 두 번 스폰하는 것을 막는 로컬 플래그
    private bool _localPlayerSpawned;

    private void Awake()
    {
        if (instance == null)
            instance = this;
        else
        {
            Destroy(gameObject);
            return;
        }

        _networkRunner = FindAnyObjectByType<NetworkRunner>();
        if (_networkRunner != null)
            _networkRunner.AddCallbacks(this);
    }

    private void OnDestroy()
    {
        if (_networkRunner != null)
        {
            _networkRunner.RemoveCallbacks(this);
        }
    }

    public override void Spawned()
    {
        IsGameOverStatic = false;
        _localPlayerSpawned = false;

        // Shared 모드에서 씬 오브젝트의 StateAuthority 는 '가장 먼저 들어온 사람(마스터)'이 갖는다.
        if (Object.HasStateAuthority)
        {
            foreach (var player in Runner.ActivePlayers)
            {
                AddPlayerToRefs(player);
            }
        }

        OnPlayerRefsChanged();
        UpdateNicknameUI();
        UpdatePlayerCountUI();
    }

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        if (!Object || !Object.IsValid) return;

        // [Shared 변경] runner.IsServer -> Object.HasStateAuthority
        // Shared 에는 서버가 없고, 이 씬 오브젝트의 권한자가 '방장' 역할을 한다.
        if (Object.HasStateAuthority)
        {
            AddPlayerToRefs(player);
        }

        UpdatePlayerCountUI();
    }

    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
    {
        if (!Object || !Object.IsValid) return;

        // [Shared 변경]
        // Shared 모드에서는 나간 플레이어가 소유한 NetworkObject 는 Fusion 이 자동으로 정리한다.
        // (남의 오브젝트를 Despawn 하는 것은 애초에 불가능하므로 runner.Despawn 호출을 제거)
        if (Object.HasStateAuthority)
        {
            if (!isStart)
            {
                for (int i = 0; i < playerRefs.Length; i++)
                {
                    if (playerRefs[i] == player)
                    {
                        playerRefs.Set(i, PlayerRef.None);
                        playerNames.Set(i, default);
                        break;
                    }
                }
                ShiftPlayers();
            }
            else
            {
                if (player == TagPlayerRef && !IsGameOverStatic)
                    RPC_PlayerWin();
                else
                    RPC_PlayerCatched(player);
            }
        }

        UpdatePlayerCountUI();
    }

    private void AddPlayerToRefs(PlayerRef player)
    {
        for (int i = 0; i < playerRefs.Length; i++)
            if (playerRefs[i] == player) return;

        for (int i = 0; i < playerRefs.Length; i++)
        {
            if (playerRefs[i] == PlayerRef.None)
            {
                playerRefs.Set(i, player);
                break;
            }
        }
    }

    public override void FixedUpdateNetwork()
    {
        // [Shared 필수] 권한이 없는 클라이언트는 Networked 값을 쓰면 안 된다.
        if (!Object.HasStateAuthority) return;

        if (WallDespawnTimer.Expired(Runner))
        {
            WallDespawnTimer = TickTimer.None;

            if (WallReference != null)
            {
                RPC_PlaySound(EffectType.WallDespawn, WallReference.transform.position);
                Runner.Despawn(WallReference);
                WallReference = null;
            }
        }

        if (FirstQSpawn.Expired(Runner))
        {
            FirstQSpawn = TickTimer.None;
            SpawnQ();
            SecondQSpawn = TickTimer.CreateFromSeconds(Runner, 90f);
        }
        else if (SecondQSpawn.Expired(Runner))
        {
            SecondQSpawn = TickTimer.None;
            SpawnQ();
            ThirdQSpawn = TickTimer.CreateFromSeconds(Runner, 75f);
        }
        else if (ThirdQSpawn.Expired(Runner))
        {
            ThirdQSpawn = TickTimer.None;
            SpawnQ();
        }

        if (NoticeTimer.Expired(Runner))
        {
            NoticeTimer = TickTimer.None;
            RPC_OffNotice();
        }

        if (GameTimer.Expired(Runner) && !IsGameOverStatic)
        {
            GameTimer = TickTimer.None;
            RPC_PlayerWin();
        }
    }

    public override void Render()
    {
        // [Shared 추가] 마스터 이양에 대응해서 시작 버튼 표시를 매 프레임 갱신
        if (startButton != null)
        {
            bool canShow = Object.HasStateAuthority && !isStart && !GameStarted;
            if (startButton.activeSelf != canShow)
                startButton.SetActive(canShow);
        }
    }

    private void SpawnQ()
    {
        float randX = new NetworkRNG(Runner.Tick).RangeInclusive(-33f, 39f);
        float randZ = new NetworkRNG(Runner.Tick).RangeInclusive(-39f, 48f);
        Vector3 randomPosition = new Vector3(randX, 0, randZ);

        Runner.Spawn(needQ, randomPosition);
        RPC_PlaySound(EffectType.SpawnQ, randomPosition);
        RPC_SpawnQNotice();

        NoticeTimer = TickTimer.CreateFromSeconds(Runner, 3f);
    }

    [Rpc(RpcSources.All, RpcTargets.All)]
    public void RPC_SpawnQNotice()
    {
        notice.text = "어딘가로 인간의 혼이 들어왔습니다";
        notice.transform.parent.gameObject.SetActive(true);
    }

    [Rpc(RpcSources.All, RpcTargets.All)]
    public void RPC_TakeUpQNotice(string nickname)
    {
        notice.text = $"{nickname}님이 인간의 혼을 흡수했습니다";
        notice.transform.parent.gameObject.SetActive(true);
    }

    [Rpc(RpcSources.All, RpcTargets.All)]
    public void RPC_OffNotice()
    {
        notice.text = "";
        notice.transform.parent.gameObject.SetActive(false);
    }

    /// <summary>
    /// [Shared 추가] Q오브젝트(인간의 혼)를 먹은 사람에게만 스킬 사용 권한을 부여한다.
    /// Qobject 는 곧바로 Despawn 되므로, 씬에 계속 살아있는 GameManager 를 경유해서 보낸다.
    /// </summary>
    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void RPC_GrantSkillQ(PlayerRef target)
    {
        if (target != Runner.LocalPlayer) return;

        if (!Runner.TryGetPlayerObject(target, out var playerObj) || playerObj == null) return;

        var skill = playerObj.GetComponentInChildren<BaseSkillQ>();
        if (skill != null && skill.Object.HasStateAuthority)
            skill.CanUseSkillQ = true;
    }

    private void ShiftPlayers()
    {
        List<PlayerRef> tempRefs = new List<PlayerRef>();
        List<NetworkString<_8>> tempNames = new List<NetworkString<_8>>();

        for (int i = 0; i < playerRefs.Length; i++)
        {
            if (playerRefs[i] != PlayerRef.None)
            {
                tempRefs.Add(playerRefs[i]);
                tempNames.Add(playerNames[i]);
            }
        }

        for (int i = 0; i < playerRefs.Length; i++)
        {
            if (i < tempRefs.Count)
            {
                playerRefs.Set(i, tempRefs[i]);
                playerNames.Set(i, tempNames[i]);
            }
            else
            {
                playerRefs.Set(i, PlayerRef.None);
                playerNames.Set(i, default);
            }
        }
    }

    public void OnPlayerRefsChanged()
    {
        if (Runner == null || Runner.LocalPlayer == default)
            return;

        for (int i = 0; i < playerRefs.Length; i++)
        {
            if (playerRefs[i] == Runner.LocalPlayer)
            {
                string myNick = PlayerPrefs.GetString("NickName");

                if (playerNames[i].ToString() == myNick) return;

                if (Object.HasStateAuthority)
                    playerNames.Set(i, myNick);
                else
                    RPC_RequestSetNickname(Runner.LocalPlayer, myNick);

                break;
            }
        }
    }

    public void OnNicknameChanged()
    {
        UpdateNicknameUI();
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_RequestSetNickname(PlayerRef player, string nickname)
    {
        for (int i = 0; i < playerRefs.Length; i++)
        {
            if (playerRefs[i] == player)
            {
                playerNames.Set(i, nickname);
                break;
            }
        }
    }

    public void UpdateNicknameUI()
    {
        for (int i = 0; i < 4; i++)
        {
            if (playerNameText[i] != null)
                playerNameText[i].text = playerNames[i].ToString();
        }
    }

    /// <summary>
    /// [Shared 변경] RPC 였던 것을 로컬 UI 갱신으로 대체.
    /// ActivePlayers 는 각 클라이언트가 스스로 알 수 있으므로 RPC 가 필요 없다.
    /// </summary>
    private void UpdatePlayerCountUI()
    {
        if (playerCountText == null || Runner == null) return;
        playerCountText.text = $"현재 인원 : {Runner.ActivePlayers.Count()} / 4";
    }

    // =========================================================
    //  게임 시작
    // =========================================================
    public void TagStart()
    {
        // [Shared 변경] Runner.IsServer -> Object.HasStateAuthority
        if (!Object.HasStateAuthority) return;

        if (Runner.ActivePlayers.Count() < 2) return;
        if (GameStarted) return;

        if (Runner.SessionInfo.IsValid)
        {
            Runner.SessionInfo.IsOpen = false;
            Runner.SessionInfo.IsVisible = false;
        }

        FirstQSpawn = TickTimer.CreateFromSeconds(Runner, 120f);

        WallReference = Runner.Spawn(wall, new Vector3(0f, 0f, 20f));
        WallDespawnTimer = TickTimer.CreateFromSeconds(Runner, 20f);

        TargertPlayerCount = Runner.ActivePlayers.Count() - 1;
        CatchedPlayerCount = 0;

        int playerCount = 0;
        for (int i = 0; i < playerRefs.Length; i++)
        {
            if (playerRefs[i] != PlayerRef.None) playerCount++;
        }

        int tagNum = new NetworkRNG(Runner.Tick).RangeInclusive(0, playerCount - 1);
        int runnerUIIndex = 0;

        for (int i = 0; i < playerCount; i++)
        {
            if (playerRefs[i] == PlayerRef.None) continue;

            int spriteIndex;

            if (i == tagNum)
            {
                TagPlayerRef = playerRefs[i];

                int rand = new NetworkRNG(Runner.Tick).RangeInclusive(0, 1);
                spriteIndex = rand;

                // [Shared 변경] 여기서 대신 Spawn 하지 않는다. 인덱스만 기록.
                playerPrefabIndex.Set(i, rand);

                RPC_ChangeWin(0, spriteIndex, true, playerNames[i].ToString());
            }
            else
            {
                int rand = new NetworkRNG(Runner.Tick + i).RangeInclusive(2, 4);
                spriteIndex = rand;

                playerPrefabIndex.Set(i, rand);

                RPC_ChangeWin(runnerUIIndex, spriteIndex, false, playerNames[i].ToString());
                runnerUIIndex++;
            }
            RPC_ChangePlayerImage(i, spriteIndex);
        }

        RPC_DisableUnusedWinUI(runnerUIIndex);

        GameTimer = TickTimer.CreateFromSeconds(Runner, 360f);

        // 이 값이 바뀌는 순간 모든 클라이언트가 OnGameStartedChanged 를 실행하며
        // 각자 자기 캐릭터만 Spawn 한다.
        GameStarted = true;
    }

    /// <summary>
    /// [Shared 핵심] GameStarted 가 true 로 바뀌면 각 클라이언트가 스스로 실행한다.
    /// Shared 모드에서는 자기가 Spawn 한 오브젝트가 State + Input Authority 를 모두 갖는다.
    /// </summary>
    private void OnGameStartedChanged()
    {
        if (!GameStarted) return;

        StartUIAndTimer();

        if (_localPlayerSpawned) return;

        int myIndex = -1;
        for (int i = 0; i < playerRefs.Length; i++)
        {
            if (playerRefs[i] == Runner.LocalPlayer)
            {
                myIndex = i;
                break;
            }
        }

        if (myIndex < 0) return;

        _localPlayerSpawned = true;

        int prefabIdx = playerPrefabIndex[myIndex];
        bool amITag = (TagPlayerRef == Runner.LocalPlayer);

        Vector3 spawnPos = amITag
            ? Vector3.forward * 15f
            : Vector3.right * Runner.LocalPlayer.PlayerId * 2f;

        var myPlayer = Runner.Spawn(playerPrefab[prefabIdx], spawnPos, Quaternion.identity, Runner.LocalPlayer);

        // WatchCamera 등에서 TryGetPlayerObject 로 찾을 수 있게 등록
        Runner.SetPlayerObject(Runner.LocalPlayer, myPlayer);
    }

    private void StartUIAndTimer()
    {
        isStart = true;

        if (readyPanel != null) readyPanel.SetActive(false);
        if (startButton != null) startButton.SetActive(false);
        if (timerText != null) timerText.gameObject.SetActive(true);

        if (timerCoroutine != null) StopCoroutine(timerCoroutine);
        timerCoroutine = StartCoroutine(UpdateTimerCoroutine());
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void RPC_ChangePlayerImage(int index, int spriteIndex)
    {
        playerImages[index].sprite = headSprites[spriteIndex];
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void RPC_ChangeWin(int index, int spriteIndex, bool isTag, string nickName)
    {
        if (isTag)
        {
            tagPlayerWinImage.sprite = winSprites[spriteIndex];
            tagplayerWinNicknameText.text = nickName;
            tagPlayerWinImage.gameObject.SetActive(true);
        }
        else
        {
            if (index < playerWinImages.Length)
            {
                playerWinImages[index].sprite = winSprites[spriteIndex];
                playerWinNicknameTexts[index].text = nickName;
                playerWinImages[index].gameObject.SetActive(true);
            }
        }
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void RPC_DisableUnusedWinUI(int usedCount)
    {
        for (int i = usedCount; i < playerWinImages.Length; i++)
        {
            playerWinImages[i].gameObject.SetActive(false);
            if (i < playerWinNicknameTexts.Length)
                playerWinNicknameTexts[i].text = "";
        }
    }

    public IEnumerator UpdateTimerCoroutine()
    {
        int lastSeconds = -1;
        while (GameTimer.IsRunning)
        {
            float remaining = GameTimer.RemainingTime(Runner) ?? 0f;
            int seconds = Mathf.Max(0, Mathf.CeilToInt(remaining));
            if (seconds != lastSeconds)
            {
                lastSeconds = seconds;
                timerText.text = $"{seconds / 60:00}:{seconds % 60:00}";
            }
            yield return null;
        }
    }

    // [Shared 변경] 이제 누구나(잡힌 본인이) 호출할 수 있어야 하므로 RpcSources.All
    // [버그 수정] 인자로 받은 effectType 을 무시하고 항상 WallDespawn 을 재생하던 문제 수정
    [Rpc(RpcSources.All, RpcTargets.All)]
    public void RPC_PlaySound(EffectType effectType, Vector3 pos)
    {
        AudioManager.Instance.PlayEffect(effectType, pos);
    }

    /// <summary>
    /// [Shared 변경] 일반 메서드였던 것을 실제 RPC 로 변경.
    /// 잡힌 플레이어 본인이 호출 -> 권한자(마스터)가 카운트를 올린다.
    /// </summary>
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_PlayerCatched(PlayerRef playerRef)
    {
        if (IsGameOverStatic) return;

        CatchedPlayerCount++;

        for (int i = 0; i < playerRefs.Length; i++)
        {
            if (playerRef == playerRefs[i])
                RPC_PlayerCatched2(i);
        }

        // [Shared 변경] 승리 판정은 권한자만 내린다. (예전엔 전 클라이언트가 각자 판정 -> RPC 폭발)
        if (CatchedPlayerCount >= TargertPlayerCount)
            RPC_TagPlayerWin();
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void RPC_PlayerCatched2(int index)
    {
        playerImages[index].color = Color.red;
        playerCatched[index].gameObject.SetActive(true);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void RPC_TagPlayerWin()
    {
        IsGameOverStatic = true;

        tagPlayerWinPanel.SetActive(true);
        playerWinPanel.SetActive(false);

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        // [Shared 필수] Networked 값 쓰기는 권한자만
        if (Object.HasStateAuthority)
            GameTimer = TickTimer.None;
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void RPC_PlayerWin()
    {
        IsGameOverStatic = true;

        playerWinPanel.SetActive(true);
        tagPlayerWinPanel.SetActive(false);

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        if (Object.HasStateAuthority)
            GameTimer = TickTimer.None;
    }

    public void Shutdown()
    {
        Runner.Shutdown();
        SceneManager.LoadScene(0);
    }

    public void OpenClosePlayerPanel()
    {
        RectTransform panelRect = playerPanel.GetComponent<RectTransform>();

        if (!isPlayerPanelOpen)
            panelRect.anchoredPosition = new Vector2(0, 80);
        else
            panelRect.anchoredPosition = new Vector2(415, 80);

        isPlayerPanelOpen = !isPlayerPanelOpen;
    }

    public void OnInput(NetworkRunner runner, NetworkInput input) { }
    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }

    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
    {
        // [Shared 변경]
        // Shared 모드에는 '방장'이 없다. 마스터가 나가도 세션은 유지되고 권한만 다음 사람에게 넘어간다.
        // 따라서 DisconnectedByPluginLogic("방장이 나갔습니다") 경로는 더 이상 발생하지 않는다.
        if (!IsGameOverStatic)
        {
            UIManager.DisconnectMessage = "";

            SceneManager.LoadScene(0);
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }
    }

    public void OnConnectedToServer(NetworkRunner runner) { }
    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }
    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
    public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
    public void OnSceneLoadDone(NetworkRunner runner) { }
    public void OnSceneLoadStart(NetworkRunner runner) { }
    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data) { }
    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
}