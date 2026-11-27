using System;
using System.Collections.Generic;
using Fusion;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public class WatchCamera : SimulationBehaviour, IPlayerLeft
{
    private CinemachineThirdPersonFollow _thirdPersonFollow;
    
    public List<NetworkObject> players = new List<NetworkObject>();
    public int num;
    
    public Transform cameraPivot;
    private Vector2 _lookRotation;
    public float min = -30f;
    public float max = 70;
    
    [Header("카메라 줌 설정")]
    public float minZoom = 0f;
    public float maxZoom = 10f;

    // 콜백 등록/해제를 위해 Runner 캐싱
    private NetworkRunner _networkRunner; 

    private void Start()
    {
        _thirdPersonFollow = GetComponentInChildren<CinemachineThirdPersonFollow>();
        
        _networkRunner = FindAnyObjectByType<NetworkRunner>();

        if (_networkRunner != null)
        {
            _networkRunner.AddGlobal(this);
            
            foreach (PlayerRef playerRef in _networkRunner.ActivePlayers)
            {
                if (_networkRunner.TryGetPlayerObject(playerRef, out NetworkObject playerObj))
                {
                    players.Add(playerObj);
                }
            }
            
            // 처음 켜졌을 때 리스트가 있다면 바로 첫 번째 플레이어에게 붙기
            if (players.Count > 0)
            {
                num = 0;
                AttachToCurrentPlayer();
            }
        }
    }
    
    private void OnDestroy()
    {
        if (_networkRunner != null)
        {
            _networkRunner.RemoveGlobal(this);
        }
    }

    private void Update()
    {
        if (Mouse.current == null)
            return;
        
        if (players.Count == 0)
            return;
        
        Vector2 mouseDelta = Mouse.current.delta.ReadValue();
        var lookRotationDelta = new Vector2(-mouseDelta.y, mouseDelta.x) * 0.5f;
        _lookRotation = ClampLookRotation(_lookRotation + lookRotationDelta);

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (players.Count > 0)
            {
                num = (num + 1) % players.Count;
                AttachToCurrentPlayer();
            }
        }
        
        if (_thirdPersonFollow != null)
        {
            float scrollY = Mouse.current.scroll.ReadValue().y;

            if (scrollY != 0f)
            {
                float targetDistance = _thirdPersonFollow.CameraDistance - (scrollY * 0.5f);
                _thirdPersonFollow.CameraDistance = Mathf.Clamp(targetDistance, minZoom, maxZoom);
            }
        }
    }
    
    private void LateUpdate()
    {
        cameraPivot.rotation = Quaternion.Euler(_lookRotation);
    }
    
    private Vector2 ClampLookRotation(Vector2 lookRotation)
    {
        lookRotation.x = Mathf.Clamp(lookRotation.x, min, max);
        return lookRotation;
    }

    private void AttachToCurrentPlayer()
    {
        if (players.Count == 0 || players[num] == null) return;
        
        transform.SetParent(players[num].transform);
        transform.localPosition = Vector3.up;
        transform.localRotation = Quaternion.identity;
    }

    // --- 최적화된 콜백 로직 ---
    public void PlayerLeft(PlayerRef player)
    {
        bool needToReattach = false;

        // 역순으로 검사하면서 나간 유저의 오브젝트를 찾습니다.
        for (int i = players.Count - 1; i >= 0; i--)
        {
            // 네트워크 오브젝트가 이미 파괴되었거나, 나간 유저(PlayerRef)의 소유인 경우
            if (players[i] == null || players[i].InputAuthority == player)
            {
                if (i == num)
                {
                    // 현재 관전 중이던 유저가 나간 경우
                    needToReattach = true;
                }
                else if (i < num)
                {
                    // 관전 중인 유저보다 앞 번호가 나가서 인덱스가 당겨지는 경우
                    num--;
                }

                players.RemoveAt(i);
            }
        }

        // 아무도 안 남았다면 타겟 해제
        if (players.Count == 0)
        {
            transform.SetParent(null);
            return;
        }

        // 인덱스 안전장치
        if (num >= players.Count || num < 0)
        {
            num = 0;
            needToReattach = true;
        }

        // 보고 있던 유저가 나갔다면 즉시 다음 사람에게 붙기
        if (needToReattach || transform.parent == null)
        {
            AttachToCurrentPlayer();
        }
    }
}