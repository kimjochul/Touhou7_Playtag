using System;
using System.Collections;
using System.Collections.Generic;
using Fusion;
using TMPro;
using UnityEngine;
using System.Threading.Tasks;
using Fusion.Sockets;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Random = UnityEngine.Random;

public class UIManager : MonoBehaviour, INetworkRunnerCallbacks
{
    public static string DisconnectMessage = "";

    public NetworkRunner runnerPrefab;
    public NetworkRunner networkRunner;

    private Dictionary<PlayerRef, NetworkObject> _spawnedCharacters = new Dictionary<PlayerRef, NetworkObject>();

    [Header("닉네임, 룸네임 입력칸")]
    public TMP_InputField nickNameInputField;

    [Header("Session Creation")]
    public TMP_InputField sessionNameInputField;
    public TMP_InputField sessionPasswordInputField;
    public GameObject createSessionCanvas;

    [Header("Session Joining")]
    public TextMeshProUGUI sessionNameText;
    public GameObject invalidText;
    public GameObject joinSessionCanvas;
    public TMP_InputField joinSessionCanvasInput;
    private string _currentAttemptSessionKey;
    private string _currentAttemptSessionName;
    public bool isPrivate;
    public Button joinButton;

    [Header("Session List")]
    public GameObject titleUI;
    public GameObject roomListCanvas;
    private List<SessionInfo> _sessions = new List<SessionInfo>();
    public Transform sessionListContents;
    public GameObject sessionEntryPrefab;
    private bool _firstLobby;

    [Header("연결 실패 이유 UI")]
    public TextMeshProUGUI connectedFailReasonText;

    [Header("동시에 못 누를 버튼")]
    public Button[] buttons;

    private void Awake()
    {
        Application.targetFrameRate = 60;

        joinButton.onClick.AddListener(OnClickJoinButton);

        nickNameInputField.text = PlayerPrefs.GetString("NickName");
    }

    private void Start()
    {
        if (!string.IsNullOrEmpty(DisconnectMessage))
        {
            StartCoroutine(ConnectFailed(DisconnectMessage));
            DisconnectMessage = "";
        }
    }

    private void OnDestroy()
    {
        if (networkRunner != null)
        {
            networkRunner.RemoveCallbacks(this);
        }
    }

    public async void ConnectLobby()
    {
        for (int i = 0; i < buttons.Length; i++)
            buttons[i].interactable = false;

        if (string.IsNullOrWhiteSpace(nickNameInputField.text))
        {
            string randomNick = "Player" + Random.Range(0, 100);

            PlayerPrefs.SetString("NickName", randomNick);
            nickNameInputField.text = randomNick;
        }
        else
            PlayerPrefs.SetString("NickName", nickNameInputField.text);


        networkRunner = FindAnyObjectByType<NetworkRunner>();

        if (networkRunner == null)
        {
            networkRunner = Instantiate(runnerPrefab);
            networkRunner.AddCallbacks(this);
        }

        // ===== [Shared 변경] =====
        // Shared 모드 세션은 SessionLobby.Shared 로비에만 등록된다.
        // ClientServer 로비로 접속하면 Shared 세션 목록이 하나도 보이지 않는다.
        var startTask = networkRunner.JoinSessionLobby(SessionLobby.Shared);
        await startTask;

        if (this == null)
            return;

        if (startTask.Result.Ok)
        {
            titleUI.SetActive(false);
            roomListCanvas.SetActive(true);
        }
        else
        {
            StartCoroutine(ConnectFailed(startTask.Result.ShutdownReason.ToString()));
        }

        for (int i = 0; i < buttons.Length; i++)
            buttons[i].interactable = true;
    }

    public async void ConnectToSquare()
    {
        for (int i = 0; i < buttons.Length; i++)
            buttons[i].interactable = false;

        var sceneInfo = new NetworkSceneInfo();
        sceneInfo.AddSceneRef(SceneRef.FromIndex(2)); // Square 씬

        var startArguments = new StartGameArgs()
        {
            GameMode = GameMode.Shared,
            SessionName = "Square",
            Scene = sceneInfo,
            PlayerCount = 10,
            IsVisible = false,
        };

        var startTask = networkRunner.StartGame(startArguments);
        await startTask;

        if (!startTask.Result.Ok)
        {
            StartCoroutine(ConnectFailed(startTask.Result.ShutdownReason.ToString()));

            for (int i = 0; i < buttons.Length; i++)
                buttons[i].interactable = true;
        }
    }

    public async void CreateSession()
    {
        for (int i = 0; i < buttons.Length; i++)
            buttons[i].interactable = false;

        var sceneInfo = new NetworkSceneInfo();
        sceneInfo.AddSceneRef(SceneRef.FromIndex(1));

        // ===== [Shared 변경] AutoHostOrClient -> Shared =====
        var startArguments = new StartGameArgs()
        {
            GameMode = GameMode.Shared,
            PlayerCount = 4,
            Scene = sceneInfo
        };

        string sessionName;

        if (string.IsNullOrWhiteSpace(sessionNameInputField.text))
            sessionName = $"{PlayerPrefs.GetString("NickName")}의 방";
        else
            sessionName = sessionNameInputField.text;

        bool isDuplicateName = false;
        foreach (var session in _sessions)
        {
            if (session.Name == sessionName)
            {
                isDuplicateName = true;
                break;
            }
        }

        if (isDuplicateName)
        {
            StartCoroutine(ConnectFailed("이미 존재하는 방 이름입니다. 다른 이름을 사용해주세요."));

            for (int i = 0; i < buttons.Length; i++)
                buttons[i].interactable = true;

            return;
        }

        startArguments.SessionName = sessionName;

        if (isPrivate)
        {
            string sessionKey = sessionPasswordInputField.text;

            Dictionary<string, SessionProperty> sessionProperties = new Dictionary<string, SessionProperty>();
            sessionProperties.Add("sessionKey", sessionKey);
            sessionProperties.Add("isPrivate", true);
            startArguments.SessionProperties = sessionProperties;
        }
        else
        {
            Dictionary<string, SessionProperty> sessionProperties = new Dictionary<string, SessionProperty>();
            sessionProperties.Add("isPrivate", false);
            startArguments.SessionProperties = sessionProperties;
        }

        var startTask = networkRunner.StartGame(startArguments);
        await startTask;

        if (!startTask.Result.Ok)
        {
            string errorReason = startTask.Result.ShutdownReason.ToString();
            if (startTask.Result.ShutdownReason == ShutdownReason.GameClosed ||
                startTask.Result.ShutdownReason == ShutdownReason.GameIdAlreadyExists)
            {
                errorReason = "이미 게임이 진행 중이거나 닫힌 방입니다.";
            }

            StartCoroutine(ConnectFailed(errorReason));

            if (networkRunner != null)
            {
                Destroy(networkRunner.gameObject);
                networkRunner = null;
            }

            _firstLobby = false;
            ConnectLobby();
        }
    }

    public void IsPrivateSession()
    {
        isPrivate = !isPrivate;
        sessionPasswordInputField.gameObject.SetActive(isPrivate);
    }


    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList)
    {
        _sessions.Clear();
        _sessions = sessionList;

        if (_firstLobby == false)
        {
            RefreshSessionListUI();
            _firstLobby = true;
        }
    }

    public void RefreshSessionListUI()
    {
        foreach (Transform child in sessionListContents)
            Destroy(child.gameObject);

        foreach (SessionInfo session in _sessions)
        {
            if (!session.IsVisible) continue;

            GameObject entry = Instantiate(sessionEntryPrefab, sessionListContents);
            var script = entry.GetComponent<SessionEntryPrefab>();

            script.sessionName.text = session.Name;
            script.playerCount.text = session.PlayerCount + "/" + session.MaxPlayers;

            bool sessionIsPrivate = false;

            if (session.Properties != null &&
                session.Properties.TryGetValue("isPrivate", out var privateProp) &&
                privateProp != null &&
                privateProp.PropertyValue is bool)
            {
                sessionIsPrivate = (bool)privateProp.PropertyValue;
            }

            script.isPrivate = sessionIsPrivate;

            string key = null;
            if (session.Properties != null &&
                session.Properties.TryGetValue("sessionKey", out var prop) &&
                prop != null)
            {
                key = prop.PropertyValue as string;
            }
            script.sessionKey = key;

            script.joinButton.interactable = session.IsOpen && session.PlayerCount < session.MaxPlayers;
        }
    }


    public void ConnectToSession(string sessionName, bool isprivate, string sessionKey)
    {
        if (isprivate)
        {
            sessionNameText.text = sessionName;
            _currentAttemptSessionKey = sessionKey;
            _currentAttemptSessionName = sessionName;

            joinSessionCanvas.SetActive(true);
        }
        else
        {
            FinishConnectingToSession(sessionName, false);
        }
    }

    public async void FinishConnectingToSession(string sessionName, bool checkPassword)
    {
        for (int i = 0; i < buttons.Length; i++)
            buttons[i].interactable = false;

        if (checkPassword)
        {
            if (_currentAttemptSessionKey != joinSessionCanvasInput.text)
            {
                invalidText.SetActive(true);
                for (int i = 0; i < buttons.Length; i++)
                    buttons[i].interactable = true;
                return;
            }
        }

        roomListCanvas.SetActive(false);
        joinSessionCanvas.SetActive(false);

        if (networkRunner == null)
            networkRunner = gameObject.AddComponent<NetworkRunner>();

        var sceneInfo = new NetworkSceneInfo();
        sceneInfo.AddSceneRef(SceneRef.FromIndex(1));

        // ===== [Shared 변경] AutoHostOrClient -> Shared =====
        // Shared 모드에서는 방을 만든 사람도 '참가자'일 뿐이므로,
        // 참가 시에도 PlayerCount / Scene 을 CreateSession 과 동일하게 넣어준다.
        var startArguments = new StartGameArgs()
        {
            GameMode = GameMode.Shared,
            SessionName = sessionName,
            PlayerCount = 4,
            Scene = sceneInfo
        };

        var startTask = networkRunner.StartGame(startArguments);
        await startTask;

        if (!startTask.Result.Ok)
        {
            string errorReason = startTask.Result.ShutdownReason.ToString();
            if (startTask.Result.ShutdownReason == ShutdownReason.GameClosed)
            {
                errorReason = "게임이 이미 시작되어 참가할 수 없습니다.";
            }

            StartCoroutine(ConnectFailed(errorReason));

            if (networkRunner != null)
            {
                Destroy(networkRunner.gameObject);
                networkRunner = null;
            }

            roomListCanvas.SetActive(true);
            _firstLobby = false;
            ConnectLobby();
        }
    }

    public void OnClickJoinButton()
    {
        FinishConnectingToSession(_currentAttemptSessionName, true);
    }


    public async void DisconnectButton()
    {
        await Disconnect();
    }

    public async Task Disconnect()
    {
        if (networkRunner == null)
            return;

        networkRunner.RemoveCallbacks(this);

        await networkRunner.Shutdown();

        networkRunner = null;

        SceneManager.LoadScene(0);
    }

    IEnumerator ConnectFailed(string reason)
    {
        Debug.Log(reason);
        connectedFailReasonText.text = $"{reason}";
        connectedFailReasonText.transform.parent.gameObject.SetActive(true);
        yield return new WaitForSeconds(5f);
        connectedFailReasonText.transform.parent.gameObject.SetActive(false);
    }


    public void OnShutdown(NetworkRunner runner, ShutdownReason reason) { }
    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player) { }
    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player) { }
    public void OnInput(NetworkRunner runner, NetworkInput input) { }
    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
    public void OnConnectedToServer(NetworkRunner runner) { }
    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }
    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
    public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
    public void OnSceneLoadDone(NetworkRunner runner) { }
    public void OnSceneLoadStart(NetworkRunner runner) { }
    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data) { }
    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
}