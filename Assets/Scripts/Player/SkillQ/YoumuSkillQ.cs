using Fusion;
using UnityEngine;
using TH07;

public class YoumuSkillQ : BaseSkillQ
{
    [Header("캐릭터 스킬")]
    public NetworkObject youmuSkillQ;

    public float spawnDelay = 0.66f;
    public float freezeDuration = 1.267f;

    [Networked] private TickTimer SpawnTimer { get; set; }
    [Networked] private TickTimer FreezeTimer { get; set; }

    [Networked, OnChangedRender(nameof(OnFireQSkill))]
    public int FireQCount { get; set; }

    private int _animIDUseQSkill;

    private void Awake()
    {
        AssignAnimationIDs();
    }

    private void AssignAnimationIDs()
    {
        _animIDUseQSkill = Animator.StringToHash("UseQSkill");
    }

    protected override void UseSkillQ(GamePlayInput input)
    {
        if (_kcc != null)
        {
            _kcc.SetLookRotation(new Vector3(0f, input.LookRotation.y, 0f));
        }

        SpawnTimer = TickTimer.CreateFromSeconds(Runner, spawnDelay);
        FreezeTimer = TickTimer.CreateFromSeconds(Runner, freezeDuration);

        if (_player != null)
            _player.enabled = false;

        FireQCount++;
    }

    public override void FixedUpdateNetwork()
    {
        base.FixedUpdateNetwork();

        // [Shared 필수] 파생 클래스 로직도 권한자에서만
        if (!Object.HasStateAuthority) return;

        if (FreezeTimer.Expired(Runner))
        {
            if (_player != null) _player.enabled = true;
            FreezeTimer = default;
        }

        if (SpawnTimer.Expired(Runner))
        {
            Runner.Spawn(
                youmuSkillQ,
                transform.position + Vector3.up,
                transform.rotation,
                Runner.LocalPlayer,
                (runner, o) => { o.GetComponentInChildren<CatchCircle>().Init(); }
            );
            SpawnTimer = default;
        }
    }

    public void OnFireQSkill()
    {
        AudioManager.Instance.PlayEffect(EffectType.YoumuQ, transform.position);

        if (_player != null && _player._animator != null)
        {
            _player._animator.SetTrigger(_animIDUseQSkill);
        }
    }
}