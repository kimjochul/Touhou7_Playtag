using System;
using Fusion;
using TH07;
using UnityEngine;

public class Qobject : NetworkBehaviour
{
    // [Shared 추가] 두 명이 동시에 닿았을 때 중복 지급을 막는 플래그
    [Networked] private NetworkBool Taken { get; set; }

    private bool _requested; // 내 클라이언트에서 이미 요청을 보냈는지

    private void OnTriggerEnter(Collider other)
    {
        // ===== [Shared 핵심 변경] =====
        // 예전(Host): 서버가 남의 BaseSkillQ.CanUseSkillQ 를 직접 true 로 바꿨다. -> Shared 에서는 불가능.
        // 지금(Shared): 닿은 플레이어 본인이 '습득 요청'을 보내고,
        //               Qobject 권한자가 검증한 뒤 GameManager 를 통해 지급 신호를 돌려준다.
        if (Runner == null || Taken || _requested) return;

        int layer = other.gameObject.layer;
        if (layer != LayerMask.NameToLayer("Player") &&
            layer != LayerMask.NameToLayer("TagPlayer"))
            return;

        var playerRoot = other.GetComponentInParent<TH07Player>();
        if (playerRoot == null || playerRoot.Object == null) return;

        // 내가 조종하는 플레이어가 닿았을 때만 요청 (모든 클라이언트가 중복 요청하는 것 방지)
        if (!playerRoot.Object.HasStateAuthority) return;

        _requested = true;
        RPC_RequestPickup(Runner.LocalPlayer);
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RPC_RequestPickup(PlayerRef picker)
    {
        if (Taken) return;
        Taken = true;

        if (GameManager.instance != null)
        {
            string nickname = "";

            for (int i = 0; i < GameManager.instance.playerRefs.Length; i++)
            {
                if (GameManager.instance.playerRefs[i] == picker)
                {
                    nickname = GameManager.instance.playerNames[i].ToString();
                    break;
                }
            }

            // GameManager 의 권한자와 Qobject 의 권한자는 둘 다 마스터이므로 직접 쓰기 가능
            if (GameManager.instance.Object.HasStateAuthority)
                GameManager.instance.NoticeTimer = TickTimer.CreateFromSeconds(Runner, 3f);

            GameManager.instance.RPC_TakeUpQNotice(nickname);

            // Qobject 는 바로 Despawn 되므로, 씬에 상주하는 GameManager 를 경유해 지급 신호를 보낸다.
            GameManager.instance.RPC_GrantSkillQ(picker);
        }

        Runner.Despawn(Object);
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        AudioManager.Instance.PlayEffect(EffectType.GetQ, transform.position);
    }
}