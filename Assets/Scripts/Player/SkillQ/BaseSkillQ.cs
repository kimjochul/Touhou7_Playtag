using System;
using Fusion;
using Fusion.Addons.SimpleKCC;
using TH07;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public abstract class BaseSkillQ : NetworkBehaviour
{
    [Networked] public NetworkButtons PreviousButtons { get; set; }

    [Header("스킬 설명창")]
    public GameObject skillExplain;

    [Header("스킬 UI 참조")]
    [Networked, OnChangedRender(nameof(UpdateSkillUI))]
    public NetworkBool CanUseSkillQ { get; set; }

    protected SimpleKCC _kcc;
    protected TH07Player _player;

    public GameObject playerOverlayUI;
    public Image skillQImage;

    public override void Spawned()
    {
        _kcc = GetComponentInParent<SimpleKCC>();
        _player = GetComponentInParent<TH07Player>();

        OnSpawned();
        UpdateSkillUI();

        // [Shared] Shared 모드에서는 내가 Spawn 한 오브젝트가 State/Input 권한을 모두 가진다.
        if (playerOverlayUI != null && Object.HasStateAuthority)
            playerOverlayUI.SetActive(true);
    }

    protected virtual void OnSpawned() { }

    public void Update()
    {
        // [Shared] 내 캐릭터의 UI 만 조작
        if (Object == null || !Object.HasStateAuthority) return;
        if (skillExplain == null || Keyboard.current == null) return;

        skillExplain.SetActive(Keyboard.current.f1Key.isPressed);
    }

    public override void FixedUpdateNetwork()
    {
        // ===== [Shared 필수 추가] =====
        // 남의 캐릭터(프록시)에서 Networked 값을 쓰지 않도록 차단
        if (!Object.HasStateAuthority) return;

        if (_player != null && _player.isCatched)
            return;

        if (GetInput(out GamePlayInput input))
        {
            if (ChatManager.Instance.chatPanel.activeSelf)
                return;

            if (input.Buttons.WasPressed(PreviousButtons, EInputButton.SkillQ))
            {
                if (CanUseSkillQ)
                {
                    UseSkillQ(input);
                    CanUseSkillQ = false;
                    if (skillQImage != null)
                        skillQImage.color = new Color(1f, 1f, 1f, 0.0625f);
                }
            }

            OnFixedUpdateInput(input);

            PreviousButtons = input.Buttons;
        }
    }

    public void UpdateSkillUI()
    {
        // [Shared] HasInputAuthority -> HasStateAuthority (Shared 에서는 동일하지만 의미를 명확히)
        if (Object == null || !Object.HasStateAuthority) return;

        if (skillQImage != null)
        {
            skillQImage.color = CanUseSkillQ
                ? new Color(1f, 1f, 1f, 1f)
                : new Color(1f, 1f, 1f, 0.0625f);
        }
    }

    protected abstract void UseSkillQ(GamePlayInput input);

    protected virtual void OnFixedUpdateInput(GamePlayInput input) { }
}