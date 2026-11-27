using Fusion;
using Fusion.Addons.SimpleKCC;
using TH07;
using UnityEngine;

public class YukariSkillQ : BaseSkillQ
{
    [Header("캐릭터 스킬")]
    public NetworkObject yukariSkillQ;

    [Networked, OnChangedRender(nameof(OnFireAnim))]
    public int FireCount { get; set; }

    [Networked] private TickTimer TeleportTimer { get; set; }
    [Networked] private NetworkBool IsTeleportPending { get; set; }
    [Networked] private NetworkObject SpawnedEffect { get; set; }

    public float delayTime = 0.267f;
    private int _animIDUseQSkill;

    private void Awake()
    {
        _animIDUseQSkill = Animator.StringToHash("UseQSkill");
    }

    protected override void UseSkillQ(GamePlayInput input)
    {
        if (_player != null) _player.enabled = false;

        TeleportTimer = TickTimer.CreateFromSeconds(Runner, delayTime);
        IsTeleportPending = true;

        FireCount++;

        var instance = Runner.Spawn(yukariSkillQ, Vector3.zero, Quaternion.identity, Runner.LocalPlayer);

        instance.transform.SetParent(transform);
        instance.transform.localPosition = new Vector3(0, 1.2f, 2.8f);
        instance.transform.localRotation = Quaternion.Euler(0, 180, 0);

        SpawnedEffect = instance;
    }

    public override void FixedUpdateNetwork()
    {
        base.FixedUpdateNetwork();

        // [Shared 필수] 파생 클래스 로직도 권한자에서만
        if (!Object.HasStateAuthority) return;

        if (IsTeleportPending && TeleportTimer.Expired(Runner))
        {
            if (SpawnedEffect != null)
            {
                Runner.Despawn(SpawnedEffect);
                SpawnedEffect = null;
            }

            PerformTeleport();

            IsTeleportPending = false;
            TeleportTimer = default;

            if (_player != null) _player.enabled = true;
        }
    }

    private void PerformTeleport()
    {
        if (_kcc == null) return;

        Vector3 currentPosition = _kcc.Position;
        Vector3 bestPosition = currentPosition;
        float currentMaxDistance = 0f;

        var rng = new NetworkRNG(Runner.Tick);

        for (int i = 0; i < 20; i++)
        {
            float randX = rng.RangeInclusive(-33f, 39f);
            float randZ = rng.RangeInclusive(-39f, 48f);

            Vector3 randomPosition = new Vector3(randX, 0, randZ);
            float distance = Vector3.Distance(currentPosition, randomPosition);

            if (distance >= 30f)
            {
                bestPosition = randomPosition;
                break;
            }

            if (distance > currentMaxDistance)
            {
                currentMaxDistance = distance;
                bestPosition = randomPosition;
            }
        }

        _kcc.SetPosition(bestPosition);
        AudioManager.Instance.PlayEffect(EffectType.YukariQOut, transform.position);
    }

    public void OnFireAnim()
    {
        AudioManager.Instance.PlayEffect(EffectType.YukariQIn, transform.position);

        PlayerSkillE skillE = GetComponent<PlayerSkillE>();
        if (skillE != null)
        {
            // ===== [Shared 필수] =====
            // OnChangedRender 는 모든 클라이언트에서 실행된다.
            // 남의 유카리 오브젝트에서 CurrentChangeIndex 를 쓰면 권한 오류가 난다.
            // 권한자만 값을 바꾸고, 나머지는 복제된 값의 OnChangedRender(ToggleVisuals)가 알아서 처리한다.
            if (skillE.Object.HasStateAuthority)
                skillE.CurrentChangeIndex = 0;
            else
                skillE.ToggleVisuals();
        }

        if (_player != null && _player._animator != null)
        {
            if (_player._animator.gameObject.activeInHierarchy)
            {
                _player._animator.Update(0f);
                _player._animator.SetTrigger(_animIDUseQSkill);
            }
        }
    }
}