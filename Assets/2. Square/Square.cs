using System;
using System.Collections.Generic;
using Fusion;
using Fusion.Sockets;
using TH07;
using UnityEngine;

public class Square : MonoBehaviour, INetworkRunnerCallbacks
{
    private NetworkRunner _networkRunner;

    public GameObject basicPlayerPrefab;

    private void Awake()
    {
        _networkRunner = FindFirstObjectByType<NetworkRunner>();

        if (_networkRunner != null)
        {
            _networkRunner.AddCallbacks(this);
        }
    }

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        // 이미 Shared 방식(각자 자기 것만 Spawn)으로 되어 있어 변경 불필요.
        if (player == runner.LocalPlayer)
        {
            var obj = runner.Spawn(basicPlayerPrefab, Vector3.zero, Quaternion.identity, player);

            // [추가] WatchCamera 등에서 TryGetPlayerObject 로 찾을 수 있도록 등록
            runner.SetPlayerObject(player, obj);
        }
    }

    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
    {
    }

    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason) { }
    public void OnInput(NetworkRunner runner, NetworkInput input) { }
    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
    public void OnConnectedToServer(NetworkRunner runner) { }
    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }
    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
    public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
    public void OnSceneLoadDone(NetworkRunner runner) { }
    public void OnSceneLoadStart(NetworkRunner runner) { }
    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data) { }
    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
}