using System;
using Fusion;
using TH07;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerLook : NetworkBehaviour
{
    public GameObject tagSkill;

    private Mouse _mouse;

    [Header("카메라 관련")]
    private PlayerInputScript _playerInputScript;
    private CinemachineThirdPersonFollow _cinemachineThirdPersonFollow;
    [HideInInspector] public CinemachineCamera cinemachineCamera;
    public GameObject headLight;
    public Transform cameraPivot;

    [Header("카메라 줌 설정")]
    public float minZoom;
    public float maxZoom;

    [Header("플레이어 닉네임")]
    [Networked, OnChangedRender(nameof(OnNicknameChanged))] public string Nickname { get; set; }
    [SerializeField] private TextMeshPro playerNameLabel;

    private void Awake()
    {
        _mouse = Mouse.current;

        cinemachineCamera = GetComponentInChildren<CinemachineCamera>();
        _playerInputScript = GetComponent<PlayerInputScript>();
        _cinemachineThirdPersonFollow = GetComponentInChildren<CinemachineThirdPersonFollow>();
    }

    public override void Spawned()
    {
        // [Shared] 내가 Spawn 한 오브젝트가 아니면 카메라를 끈다.
        if (!Object.HasStateAuthority)
        {
            if (cinemachineCamera != null)
                cinemachineCamera.gameObject.SetActive(false);
        }
        else
        {
            // ===== [Shared 변경] =====
            // 예전: RPC_SetNickname (InputAuthority -> StateAuthority) 로 서버에 요청
            // 지금: 내가 State 권한을 가지므로 그냥 직접 대입하면 자동으로 복제된다.
            Nickname = PlayerPrefs.GetString("NickName");

            headLight.SetActive(true);

            if (tagSkill != null)
                tagSkill.SetActive(true);
        }

        OnNicknameChanged();
    }

    private void LateUpdate()
    {
        if (Object == null || !Object.HasStateAuthority)
            return;

        cameraPivot.rotation = Quaternion.Euler(_playerInputScript.LookRotation);

        if (_cinemachineThirdPersonFollow != null)
        {
            float scrollY = _mouse.scroll.ReadValue().y;

            if (scrollY != 0f)
            {
                float targetDistance = _cinemachineThirdPersonFollow.CameraDistance - (scrollY * 0.5f);
                _cinemachineThirdPersonFollow.CameraDistance = Mathf.Clamp(targetDistance, minZoom, maxZoom);
            }
        }
    }

    private void OnNicknameChanged()
    {
        // 내 머리 위 닉네임은 표시하지 않음 (기존 동작 유지)
        if (Object != null && Object.HasStateAuthority)
            return;

        SetNickname(Nickname);
    }

    public void SetNickname(string nickname)
    {
        playerNameLabel.text = nickname;
    }
}