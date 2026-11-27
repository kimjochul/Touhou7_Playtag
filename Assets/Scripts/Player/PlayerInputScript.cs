using System;
using System.Collections.Generic;
using Fusion;
using Fusion.Sockets;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TH07
{
    public enum EInputButton
    {
        Jump,
        Sprint,
        SkillE,
        SkillQ,
    }

    public struct GamePlayInput : INetworkInput
    {
        public Vector2 MoveDirection;
        public Vector2 LookRotation;
        public NetworkButtons Buttons;
    }

    public class PlayerInputScript : NetworkBehaviour, INetworkRunnerCallbacks
    {
        private GamePlayInput _input;

        public Vector2 LookRotation => _input.LookRotation;

        public float min = -30f;
        public float max = 70;

        public override void Spawned()
        {
            // [Shared] 내가 Spawn 한 캐릭터만 입력을 수집한다.
            // Shared 모드에서 Spawn 한 오브젝트는 State + Input 권한을 모두 갖는다.
            if (!Object.HasStateAuthority)
                return;

            if (Runner != null)
                Runner.AddCallbacks(this);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (runner != null)
                runner.RemoveCallbacks(this);
        }

        public void OnInput(NetworkRunner runner, NetworkInput networkInput)
        {
            networkInput.Set(_input);
        }

        private void Update()
        {
            if (Object == null || !Object.HasStateAuthority)
                return;

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                _input.MoveDirection = default;
                return;
            }

            var lookRotationDelta = new Vector2(-Mouse.current.delta.ReadValue().y, Mouse.current.delta.ReadValue().x) * SettingManager.Instance.sensitivity;
            _input.LookRotation = ClampLookRotation(_input.LookRotation + lookRotationDelta);

            var moveDirection = new Vector2(
                (Keyboard.current?.aKey.isPressed ?? false ? -1 : 0) + (Keyboard.current?.dKey.isPressed ?? false ? 1 : 0),
                (Keyboard.current?.sKey.isPressed ?? false ? -1 : 0) + (Keyboard.current?.wKey.isPressed ?? false ? 1 : 0)
            );
            _input.MoveDirection = moveDirection.normalized;

            _input.Buttons.Set(EInputButton.Jump, Keyboard.current?.spaceKey.isPressed ?? false);
            _input.Buttons.Set(EInputButton.Sprint, (Keyboard.current?.leftShiftKey?.isPressed ?? false) || (Keyboard.current?.rightShiftKey?.isPressed ?? false));
            _input.Buttons.Set(EInputButton.SkillE, Keyboard.current?.eKey.wasPressedThisFrame ?? false);
            _input.Buttons.Set(EInputButton.SkillQ, Keyboard.current?.qKey.wasPressedThisFrame ?? false);
        }

        private Vector2 ClampLookRotation(Vector2 lookRotation)
        {
            lookRotation.x = Mathf.Clamp(lookRotation.x, min, max);
            return lookRotation;
        }

        public void SetRotationLimits(float minX, float maxX)
        {
            min = minX;
            max = maxX;
        }

        public void OnPlayerJoined(NetworkRunner runner, PlayerRef player) { }
        public void OnPlayerLeft(NetworkRunner runner, PlayerRef player) { }
        public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
        public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason) { }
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
}