using Fusion;
using UnityEngine;
using TH07;

public class RanSkillQ : BaseSkillQ
{
    [Header("캐릭터 스킬")]
    public NetworkObject ranSkillQ;

    [Networked, OnChangedRender(nameof(OnFireAnim))]
    public int FireCount { get; set; }

    [Networked] private TickTimer FreezeTimer { get; set; }
    public float freezeDuration = 1.267f;

    private int _animIDUseQSkill;

    private void Awake()
    {
        _animIDUseQSkill = Animator.StringToHash("UseQSkill");
    }

    protected override void UseSkillQ(GamePlayInput input)
    {
        FreezeTimer = TickTimer.CreateFromSeconds(Runner, freezeDuration);

        if (_player != null) _player.enabled = false;

        FireCount++;

        if (GameManager.instance == null) return;

        // [Shared] 표식(RanQ)은 '란 본인'이 Spawn 한다. 위치만 남의 것을 참조할 뿐이고,
        // 남의 오브젝트에 쓰기를 하는 게 아니므로 Shared 에서도 문제없다.
        for (int i = 0; i < GameManager.instance.playerRefs.Length; i++)
        {
            var playerRef = GameManager.instance.playerRefs[i];
            if (playerRef.IsNone) continue;

            if (!Runner.TryGetPlayerObject(playerRef, out var playerObj))
                continue;
            if (playerObj == null) continue;

            if (playerObj.gameObject.layer == LayerMask.NameToLayer("Player"))
            {
                Runner.Spawn(
                    ranSkillQ,
                    playerObj.transform.position + Vector3.up * 2f,
                    Quaternion.identity,
                    Runner.LocalPlayer,
                    (runner, o) => { o.GetComponent<RanQ>().Init(playerObj); }
                );
            }
        }
    }

    public override void FixedUpdateNetwork()
    {
        base.FixedUpdateNetwork();

        // [Shared 필수] base 가 프록시를 막아주지만, 파생 클래스 코드도 별도로 막아야 한다.
        if (!Object.HasStateAuthority) return;

        if (FreezeTimer.Expired(Runner))
        {
            FreezeTimer = default;

            if (_player != null && _player.enabled == false)
                _player.enabled = true;
        }
    }

    public void OnFireAnim()
    {
        AudioManager.Instance.PlayEffect(EffectType.RanQ, transform.position);

        if (_player != null && _player._animator != null)
        {
            _player._animator.SetTrigger(_animIDUseQSkill);
        }
    }
}