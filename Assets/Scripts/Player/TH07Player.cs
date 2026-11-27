using Fusion;
using Fusion.Addons.SimpleKCC;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

namespace TH07
{
    public class TH07Player : NetworkBehaviour
    {
        [Header("참조")]
        public SimpleKCC _kcc;
        public Animator _animator;
        public Transform scalingRoot;

        private PlayerSkillE _staminaComponent;
        private test2 _waterDetector;

        [Header("움직임 관련")]
        public float walkSpeed;
        public float sprintSpeed;
        public float jumpImpulse = 10f;
        public float upGravity = -25f;
        public float downGravity = -40f;
        public float rotationSpeed = 8f;

        [Header("움직임 가속 관련")]
        public float groundAcceleration = 55f;
        public float groundDeceleration = 25f;
        public float airAcceleration = 25f;
        public float airDeceleration = 1.3f;

        [Networked] public Vector3 MoveVelocity { get; set; }
        [Networked, OnChangedRender(nameof(OnJumpingChanged))]
        public NetworkBool IsJumping { get; set; }
        [Networked] public NetworkButtons PreviousButtons { get; set; }

        [Networked] public bool isCatched { get; set; }

        [HideInInspector] public int _animIDSpeed;

        [Header("발소리")]
        public AudioSource footStepSound;

        private void Awake()
        {
            AssignAnimationIDs();
        }

        public override void Spawned()
        {
            _staminaComponent = GetComponentInChildren<PlayerSkillE>();
            _waterDetector = GetComponentInChildren<test2>();
        }

        private void AssignAnimationIDs()
        {
            _animIDSpeed = Animator.StringToHash("Speed");
        }

        public override void FixedUpdateNetwork()
        {
            // ===== [Shared 필수 추가] =====
            // Host 모드에서는 서버가 모든 플레이어를 시뮬레이션했지만,
            // Shared 모드에서는 각자 '자기 캐릭터만' 시뮬레이션해야 한다.
            // 이 가드가 없으면 남의 캐릭터(프록시)에도 _kcc.Move 와 Networked 쓰기가 발생해서
            // 위치가 튀거나 권한 경고가 쏟아진다.
            if (!Object.HasStateAuthority) return;

            if (isCatched)
                return;

            if (GetInput(out GamePlayInput input))
            {
                if (ChatManager.Instance.chatPanel.activeSelf)
                    return;

                ProcessInput(input, PreviousButtons);
            }
            else
            {
                MovePlayer(Vector3.zero, 0f);
            }

            if (_kcc.IsGrounded)
            {
                IsJumping = false;
            }
        }

        /// <summary>
        /// [Shared 추가] 술래에게 잡혔을 때, '잡힌 본인'이 스스로 실행하는 처리.
        /// Shared 모드에서는 남이 내 Networked 값을 바꿀 수 없으므로 반드시 본인이 처리해야 한다.
        /// </summary>
        public void Catch(NetworkObject cagePrefab, GameObject watchCameraPrefab)
        {
            if (!Object.HasStateAuthority) return;
            if (isCatched) return;

            isCatched = true;

            // 변신 상태 원위치 (내 소유이므로 직접 수정 가능)
            var skillE = GetComponentInChildren<PlayerSkillE>();
            if (skillE != null && skillE.Object.HasStateAuthority)
                skillE.CurrentChangeIndex = 0;

            // 내 카메라 끄기
            var look = GetComponent<PlayerLook>();
            if (look != null && look.cinemachineCamera != null)
                look.cinemachineCamera.gameObject.SetActive(false);

            // 새장은 내가 직접 Spawn (Shared 에서는 남이 내 위치에 대신 Spawn 해줄 수 없다)
            if (cagePrefab != null)
                Runner.Spawn(cagePrefab, transform.position, Quaternion.identity, Runner.LocalPlayer);

            if (GameManager.instance != null)
            {
                GameManager.instance.RPC_PlaySound(EffectType.Cage, transform.position);
                GameManager.instance.RPC_PlayerCatched(Runner.LocalPlayer);
            }

            // 관전 카메라도 내 화면에서만 생성 (로컬 Instantiate 이므로 RPC 불필요)
            if (watchCameraPrefab != null)
                Instantiate(watchCameraPrefab, transform.position, Quaternion.identity);
        }

        public override void Render()
        {
            if (isCatched)
                return;

            _animator.SetFloat(_animIDSpeed, _kcc.RealSpeed);
            scalingRoot.localScale = Vector3.Lerp(scalingRoot.localScale, Vector3.one, Time.deltaTime * 8f);

            bool isMoving = _kcc.IsGrounded && _kcc.RealSpeed > 1f;

            if (isMoving)
            {
                EffectType currentEffect;

                if (_waterDetector != null && _waterDetector.inWater)
                {
                    currentEffect = EffectType.WaterWalk;
                }
                else
                {
                    currentEffect = _kcc.RealSpeed > walkSpeed + 0.1f ? EffectType.Run : EffectType.Walk;
                }

                AudioClip targetClip = AudioManager.Instance.GetEffectClip(currentEffect);

                if (SettingManager.Instance != null)
                {
                    footStepSound.volume = SettingManager.Instance.effectSoundVolume;
                }

                if (footStepSound.clip != targetClip)
                {
                    footStepSound.clip = targetClip;
                    footStepSound.Play();
                }

                if (!footStepSound.isPlaying)
                {
                    footStepSound.Play();
                }
            }
            else
            {
                footStepSound.Stop();
            }
        }

        private void ProcessInput(GamePlayInput input, NetworkButtons previousButtons)
        {
            float jumpForce = 0f;

            if (_kcc.IsGrounded && input.Buttons.WasPressed(previousButtons, EInputButton.Jump))
            {
                jumpForce = jumpImpulse;
                IsJumping = true;
            }

            bool wantsToSprint = input.Buttons.IsSet(EInputButton.Sprint);
            bool canSprint = wantsToSprint;
            if (_staminaComponent != null)
            {
                if (wantsToSprint)
                    canSprint = _staminaComponent.TryConsumeStamina();
                else
                    _staminaComponent.TryRegenerateStamina();
            }
            float speed = canSprint ? sprintSpeed : walkSpeed;

            var lookRotation = Quaternion.Euler(0f, input.LookRotation.y, 0f);
            var moveDirection = lookRotation * new Vector3(input.MoveDirection.x, 0f, input.MoveDirection.y);
            var desiredMoveVelocity = moveDirection * speed;

            MovePlayer(desiredMoveVelocity, jumpForce);

            PreviousButtons = input.Buttons;
        }

        private void MovePlayer(Vector3 desiredMoveVelocity, float jumpForce)
        {
            _kcc.SetGravity(_kcc.RealVelocity.y >= 0f ? upGravity : downGravity);

            float acceleration;

            if (desiredMoveVelocity != Vector3.zero)
            {
                var currentRotation = _kcc.TransformRotation;
                var targetRotation = Quaternion.LookRotation(desiredMoveVelocity);
                var nextRotation = Quaternion.Lerp(currentRotation, targetRotation, rotationSpeed * Runner.DeltaTime);

                _kcc.SetLookRotation(nextRotation.eulerAngles);

                acceleration = _kcc.IsGrounded ? groundAcceleration : airAcceleration;
            }
            else
            {
                acceleration = _kcc.IsGrounded ? groundDeceleration : airDeceleration;
            }

            MoveVelocity = Vector3.Lerp(MoveVelocity, desiredMoveVelocity, acceleration * Runner.DeltaTime);

            _kcc.Move(MoveVelocity, jumpForce);
        }

        private void OnJumpingChanged()
        {
            if (IsJumping)
                AudioManager.Instance.PlayEffect(EffectType.Jump, _kcc.Position);
            else
                AudioManager.Instance.PlayEffect(EffectType.Land, _kcc.Position);

            scalingRoot.localScale = IsJumping ? new Vector3(0.5f, 1.5f, 0.5f) : new Vector3(1.25f, 0.75f, 1.25f);
        }
    }
}