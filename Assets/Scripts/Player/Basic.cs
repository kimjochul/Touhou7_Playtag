using Fusion;
using Fusion.Addons.SimpleKCC;
using TH07;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public class Basic : NetworkBehaviour
{
    [Header("참조")] 
    public SimpleKCC _kcc;
    public Animator _animator;
    public Transform scalingRoot;
    
    [Header("움직임 관련")] 
    public float walkSpeed = 2f;
    public float sprintSpeed = 5f;
    public float jumpImpulse = 10f;
    public float upGravity = -25f;
    public float downGravity = -40f;
    public float rotationSpeed = 8f;
    
    [Header("움직임 가속 관련")]
    public float groundAcceleration = 55f;
    public float groundDeceleration = 25f;
    public float airAcceleration = 25f;
    public float airDeceleration = 1.3f;

    [Networked] public Vector3 MoveVelocity {get;set;}

    [Header("플레이어 닉네임")]
    [Networked, OnChangedRender(nameof(OnNicknameChanged))] 
    public string Nickname { get; set; }
    [SerializeField] private TextMeshPro playerNameLabel;

    [Header("카메라 설정")]
    private CinemachineCamera _cinemachineCamera;
    private CinemachineThirdPersonFollow _cinemachineThirdPersonFollow;
    public Transform cameraPivot;
    
    [Header("카메라 줌 설정")]
    private Mouse _mouse;
    //public float zoomSpeed = 0.5f; 
    public float minZoom = 0f;
    public float maxZoom = 5f;

    private Vector2 _lookRotation;
    private NetworkButtons _prevButtons;
    private static readonly int _animIDSpeed = Animator.StringToHash("Speed");

    // 입력 캐싱 변수
    private Vector2 _inputMoveDirection;
    private bool _inputSprint;
    private bool _inputJump;

    public override void Spawned()
    {
        _mouse = Mouse.current;
        _cinemachineCamera = GetComponentInChildren<CinemachineCamera>();
        _cinemachineThirdPersonFollow = GetComponentInChildren<CinemachineThirdPersonFollow>();

        if (!HasStateAuthority)
        {
            if (_cinemachineCamera != null) 
                _cinemachineCamera.gameObject.SetActive(false);
        }
        
        if (HasStateAuthority)
        {
            Nickname = PlayerPrefs.GetString("NickName");
            
            FindFirstObjectByType<SquareManager>().SetLocalPlayer(Object);
        }
        
        OnNicknameChanged();
    }
    
    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority) return;

        float jumpForce = 0;
        if (_kcc.IsGrounded && _inputJump) jumpForce = jumpImpulse;
        _inputJump = false;

        float speed = _inputSprint ? sprintSpeed : walkSpeed;
        Vector3 moveDir = Quaternion.Euler(0, _lookRotation.y, 0) * new Vector3(_inputMoveDirection.x, 0, _inputMoveDirection.y);

        ApplyMovement(moveDir * speed, jumpForce);
    }

    private void Update()
    {
        if (!HasStateAuthority) return;

        if (ChatManager.Instance.chatPanel.activeSelf)
            return;
        
        if (Keyboard.current != null)
        {
            _inputMoveDirection = new Vector2(
                (Keyboard.current.aKey.isPressed ? -1 : 0) + (Keyboard.current.dKey.isPressed ? 1 : 0),
                (Keyboard.current.sKey.isPressed ? -1 : 0) + (Keyboard.current.wKey.isPressed ? 1 : 0)
            ).normalized;

            _inputSprint = Keyboard.current.leftShiftKey.isPressed;
            if (Keyboard.current.spaceKey.wasPressedThisFrame) _inputJump = true;
        }
    }
    
    
    private void LateUpdate()
    {
        if (!HasStateAuthority)
            return;
        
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

    // 3. 카메라 회전과 애니메이션을 Render에서 수행 (부드러움의 핵심)
    public override void Render()
    {
        // 시각적 요소 업데이트
        if (_animator != null) _animator.SetFloat(_animIDSpeed, _kcc.RealSpeed);
        if (scalingRoot != null)
            scalingRoot.localScale = Vector3.Lerp(scalingRoot.localScale, Vector3.one, Time.deltaTime * 8f);

        // --- 카메라 회전 (Render에서 처리하여 끊김 해결) ---
        if (HasStateAuthority && cameraPivot != null && Cursor.lockState != CursorLockMode.Locked)
        {
            var mouseDelta = Mouse.current.delta.ReadValue() * SettingManager.Instance.sensitivity;
            _lookRotation.x = Mathf.Clamp(_lookRotation.x - mouseDelta.y, -30f, 70f);
            _lookRotation.y += mouseDelta.x;
            cameraPivot.rotation = Quaternion.Euler(_lookRotation);
        }
    }

    private void OnNicknameChanged()
    {
        if (playerNameLabel != null) playerNameLabel.text = Nickname;
    }

    private void ApplyMovement(Vector3 desiredVelocity, float jumpForce)
    {
        _kcc.SetGravity(_kcc.RealVelocity.y >= 0f ? upGravity : downGravity);

        if (desiredVelocity != Vector3.zero)
        {
            var targetRot = Quaternion.LookRotation(desiredVelocity);
            _kcc.SetLookRotation(Quaternion.Slerp(_kcc.TransformRotation, targetRot, rotationSpeed * Runner.DeltaTime));
        }

        float accel = _kcc.IsGrounded ? groundAcceleration : airAcceleration;
        MoveVelocity = Vector3.Lerp(MoveVelocity, desiredVelocity, accel * Runner.DeltaTime);
        _kcc.Move(MoveVelocity, jumpForce);
    }
}