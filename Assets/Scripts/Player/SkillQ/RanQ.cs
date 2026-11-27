using Fusion;
using UnityEngine;

public class RanQ : NetworkBehaviour
{
    [Networked] private TickTimer life { get; set; }
    [Networked] public NetworkObject Target { get; set; }

    public Vector3 offset = new Vector3(0f, 2f, 0f);

    public void Init(NetworkObject netObj)
    {
        life = TickTimer.CreateFromSeconds(Runner, 15f);
        Target = netObj;
    }

    public override void FixedUpdateNetwork()
    {
        // [Shared 필수] Despawn / transform 갱신은 권한자만
        if (!Object.HasStateAuthority) return;

        if (life.Expired(Runner))
        {
            Runner.Despawn(Object);
            return;
        }

        if (Target == null) return;

        transform.position = Target.transform.position + offset;
    }
}