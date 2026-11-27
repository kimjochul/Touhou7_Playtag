using Fusion;
using UnityEngine;
using TH07;

public class ChenSkillQ : BaseSkillQ
{
    [Networked, OnChangedRender(nameof(ChenSkillActive))]
    public NetworkBool IsChenSkillActive { get; set; }

    [Header("캐릭터 스킬")]
    public GameObject fakeChen;

    protected override void UseSkillQ(GamePlayInput input)
    {
        if (IsChenSkillActive) return;

        // BaseSkillQ.FixedUpdateNetwork 에서 이미 권한 체크를 했지만 안전하게 한 번 더
        if (!Object.HasStateAuthority) return;

        IsChenSkillActive = true;

        // [Shared] 내가 Spawn -> 내가 State 권한. 세 번째 인자는 InputAuthority 지정용.
        Runner.Spawn(
            fakeChen,
            transform.position,
            transform.rotation,
            Runner.LocalPlayer,
            (runner, o) =>
            {
                o.GetComponentInChildren<FakeChen>().Init(this);
            }
        );
    }

    private void ChenSkillActive()
    {
        if (_player != null)
        {
            _player.enabled = !IsChenSkillActive;

            if (IsChenSkillActive && _player._animator != null)
                _player._animator.SetFloat(_player._animIDSpeed, 0);

            if (TryGetComponent<PlayerSkillE>(out var skillE))
            {
                skillE.enabled = !IsChenSkillActive;
            }
        }
    }
}