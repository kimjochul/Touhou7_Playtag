using Fusion;
using Fusion.Addons.SimpleKCC;
using UnityEngine;
using TH07;
using TMPro;

public class YuyukoSkillQ : BaseSkillQ
{
    [Header("비행 상태")]
    [Networked, OnChangedRender(nameof(OnFlyStateChanged))]
    public NetworkBool IsFlying { get; set; }

    [Networked] private TickTimer FlyTimer { get; set; }

    [Header("참조")]
    private PlayerInputScript _playerInputScript;
    private Light _directionalLight;

    [Header("비행 설정")]
    public float flySpeed = 8f;
    public float flySprintSpeed = 15f;
    public float flyAcceleration = 10f;
    public float flyDuration = 15f;
    public TextMeshProUGUI skillQText;

    private int _animIDIsFlying;
    private int _animIDFlySpeed;

    private void Awake()
    {
        AssignAnimationIDs();
    }

    private void AssignAnimationIDs()
    {
        _animIDIsFlying = Animator.StringToHash("isFly");
        _animIDFlySpeed = Animator.StringToHash("FlySpeed");
    }

    protected override void OnSpawned()
    {
        _playerInputScript = GetComponentInParent<PlayerInputScript>();

        var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
        foreach (var l in lights)
        {
            if (l.type == LightType.Directional)
            {
                _directionalLight = l;
                break;
            }
        }

        if (skillQText != null)
            skillQText.gameObject.SetActive(false);
    }

    protected override void UseSkillQ(GamePlayInput input)
    {
        // [Shared] 여기까지 왔다면 이미 내가 권한자다 (BaseSkillQ 에서 체크됨)
        IsFlying = true;
        FlyTimer = TickTimer.CreateFromSeconds(Runner, flyDuration);
    }

    protected override void OnFixedUpdateInput(GamePlayInput input)
    {
        // BaseSkillQ.FixedUpdateNetwork 안에서만 호출되므로 이미 권한자 확정
        if (IsFlying)
        {
            if (FlyTimer.Expired(Runner))
            {
                IsFlying = false;
                FlyTimer = default;
            }
            else
            {
                ExecuteFlyUpdate(input);
            }
        }
    }

    public override void Render()
    {
        base.Render();

        UpdateAnimation();

        // [Shared] HasInputAuthority -> HasStateAuthority
        if (Object == null || !Object.HasStateAuthority) return;

        if (skillQText != null)
        {
            bool isActive = IsFlying && FlyTimer.IsRunning;

            if (skillQText.gameObject.activeSelf != isActive)
            {
                skillQText.gameObject.SetActive(isActive);
            }

            if (isActive)
            {
                float? remaining = FlyTimer.RemainingTime(Runner);
                if (remaining.HasValue)
                {
                    skillQText.text = remaining.Value.ToString("F1");
                }
            }
        }
    }

    private void UpdateAnimation()
    {
        if (_player == null || _player._animator == null) return;

        _player._animator.SetBool(_animIDIsFlying, IsFlying);

        if (IsFlying)
        {
            float normalizedSpeed = _kcc.RealSpeed / flySprintSpeed;
            normalizedSpeed = Mathf.Clamp01(normalizedSpeed);
            _player._animator.SetFloat(_animIDFlySpeed, normalizedSpeed);
        }
    }

    private void OnFlyStateChanged()
    {
        AudioManager.Instance.PlayEffect(EffectType.YuyukoQ, transform.position);

        if (_player != null) _player.enabled = !IsFlying;

        bool isMine = Object != null && Object.HasStateAuthority;

        if (IsFlying)
        {
            if (_playerInputScript != null) _playerInputScript.SetRotationLimits(-89f, 89f);

            // [Shared 필수] MoveVelocity 는 Networked 값이므로 권한자만 쓴다.
            if (isMine)
            {
                if (_player != null) _player.MoveVelocity = Vector3.up * 30f;
                if (_kcc != null) _kcc.ResetVelocity();

                RenderSettings.fog = false;
                if (_directionalLight != null) _directionalLight.intensity = 2f;
            }
        }
        else
        {
            if (_playerInputScript != null) _playerInputScript.SetRotationLimits(-30f, 70f);

            if (isMine)
            {
                RenderSettings.fog = true;
                if (_directionalLight != null) _directionalLight.intensity = 0.1f;
            }
        }
    }

    private void ExecuteFlyUpdate(GamePlayInput input)
    {
        if (_kcc == null || _player == null) return;

        _kcc.SetGravity(0f);

        float currentSpeed = input.Buttons.IsSet(EInputButton.Sprint) ? flySprintSpeed : flySpeed;

        Quaternion lookRotation = Quaternion.Euler(input.LookRotation.x, input.LookRotation.y, 0f);
        Vector3 moveInput = new Vector3(input.MoveDirection.x, 0f, input.MoveDirection.y);
        Vector3 moveDir = lookRotation * moveInput;

        if (input.Buttons.IsSet(EInputButton.Jump)) moveDir += Vector3.up;

        if (moveDir.magnitude > 1f) moveDir.Normalize();

        Vector3 desiredVelocity = moveDir * currentSpeed;

        if (moveDir != Vector3.zero)
        {
            _kcc.SetLookRotation(Quaternion.LookRotation(moveDir).eulerAngles);
        }

        float currentAccel = (desiredVelocity == Vector3.zero) ? 20f : flyAcceleration;
        _player.MoveVelocity = Vector3.Lerp(_player.MoveVelocity, desiredVelocity, currentAccel * Runner.DeltaTime);

        _kcc.Move(_player.MoveVelocity, 0f);
    }
}