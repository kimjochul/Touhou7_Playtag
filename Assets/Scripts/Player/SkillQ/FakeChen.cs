using System;
using Fusion;
using TH07;
using UnityEngine;

public class FakeChen : NetworkBehaviour
{
    private ChenSkillQ _chenSkillQ;
    public GameObject chenCat;
    public float lifeTimer;

    [Networked] private TickTimer life { get; set; }

    public void Init(ChenSkillQ chenSkillQ)
    {
        _chenSkillQ = chenSkillQ;
        life = TickTimer.CreateFromSeconds(Runner, lifeTimer);
    }

    public override void Spawned()
    {
        AudioManager.Instance.PlayEffect(EffectType.FakeChen, transform.position);
    }

    public override void FixedUpdateNetwork()
    {
        // [Shared 변경] Runner.IsServer -> Object.HasStateAuthority
        // 이 분신을 Spawn 한 첸 본인의 클라이언트에서만 실행된다.
        // (_chenSkillQ 참조도 Spawn 콜백을 실행한 그 클라이언트에만 세팅되어 있다)
        if (!Object.HasStateAuthority) return;

        if (life.Expired(Runner))
        {
            EndSkill();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (Object == null || !Object.HasStateAuthority) return;

        if (other.gameObject.layer == LayerMask.NameToLayer("CatchCircle"))
        {
            EndSkill();
        }
    }

    private void EndSkill()
    {
        // 첸 본인의 오브젝트이므로 Networked 값 직접 수정 가능
        if (_chenSkillQ != null && _chenSkillQ.Object.HasStateAuthority)
            _chenSkillQ.IsChenSkillActive = false;

        Runner.Spawn(chenCat, transform.position, transform.rotation, Runner.LocalPlayer);
        Runner.Despawn(Object);
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        AudioManager.Instance.PlayEffect(EffectType.ChenCat, transform.position);
    }
}