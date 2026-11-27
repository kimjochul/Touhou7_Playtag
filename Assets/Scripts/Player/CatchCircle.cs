using System;
using Fusion;
using TH07;
using UnityEngine;

public class CatchCircle : NetworkBehaviour
{
    [Networked] private TickTimer life { get; set; }

    public NetworkObject cage;
    public GameObject watchCamera;

    public void Init()
    {
        life = TickTimer.CreateFromSeconds(Runner, 2.0f);
    }

    public override void Spawned()
    {
        AudioManager.Instance.PlayEffect(EffectType.CatchCircle, transform.position);
    }

    public override void FixedUpdateNetwork()
    {
        // [Shared 필수] Despawn 은 이 오브젝트를 소유한 클라이언트(= 술래)만 가능
        if (!Object.HasStateAuthority) return;

        if (life.Expired(Runner))
            Runner.Despawn(Object);
    }

    private void OnTriggerEnter(Collider other)
    {
        // ===== [Shared 핵심 변경] =====
        // 예전(Host 모드): 서버가 남의 isCatched 를 직접 바꿨다.  ->  Shared 에서는 불가능.
        // 지금(Shared):    '잡힌 본인의 클라이언트'가 스스로 자기 상태를 바꾼다.
        //
        // CatchCircle 은 모든 클라이언트에 복제되어 있으므로 피격자 클라이언트에서도
        // OnTriggerEnter 가 발생한다. 그때 "이 플레이어가 내 것인가?"만 확인하면 된다.
        if (Runner == null) return;

        if (other.gameObject.layer != LayerMask.NameToLayer("Player"))
            return;

        var player = other.GetComponentInParent<TH07Player>();
        if (player == null || player.Object == null) return;

        // 내가 소유(조종)하는 플레이어가 아니면 무시
        if (!player.Object.HasStateAuthority) return;

        if (player.isCatched) return;

        // 필요한 프리팹 참조를 넘겨주고, 실제 처리는 피격자 본인이 수행
        player.Catch(cage, watchCamera);
    }
}