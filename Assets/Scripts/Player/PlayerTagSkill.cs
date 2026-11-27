using System;
using Fusion;
using Fusion.Addons.SimpleKCC;
using TH07;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerTagSkill : NetworkBehaviour
{
    [Networked] public NetworkButtons PreviousButtons { get; set; }
    [Networked] private TickTimer coolTime { get; set; }
    [Networked] public int skillEStack { get; set; }

    private const int MaxEStack = 2;
    private const float ECooldownTime = 10f;

    [Header("스택")]
    public TextMeshProUGUI coolTimeText;
    public Image[] StackImage;
    public Sprite star;
    public Sprite emptyStar;

    [Header("결계")]
    public NetworkObject catchCircle;

    public override void FixedUpdateNetwork()
    {
        // [Shared 필수] 프록시에서는 아무것도 하지 않는다.
        if (!Object.HasStateAuthority) return;

        UpdateSkillEStack();

        if (GetInput(out GamePlayInput input))
        {
            if (ChatManager.Instance.chatPanel.activeSelf)
                return;

            ProcessInput(input, PreviousButtons);
        }
    }

    public override void Render()
    {
        // [Shared] HasInputAuthority -> HasStateAuthority
        if (Object == null || !Object.HasStateAuthority) return;

        if (coolTimeText == null || StackImage == null) return;

        UpdateSkillUI();
    }

    private void UpdateSkillUI()
    {
        for (int i = 0; i < StackImage.Length; i++)
        {
            if (i < skillEStack)
                StackImage[i].sprite = star;
            else
                StackImage[i].sprite = emptyStar;
        }

        if (skillEStack < MaxEStack && coolTime.IsRunning)
        {
            float? remaining = coolTime.RemainingTime(Runner);
            if (remaining.HasValue && remaining.Value > 0)
            {
                coolTimeText.text = remaining.Value.ToString("F1");
                return;
            }
        }

        coolTimeText.text = string.Empty;
    }

    private void UpdateSkillEStack()
    {
        if (skillEStack < MaxEStack)
        {
            if (coolTime.IsRunning == false && coolTime.Expired(Runner) == false)
            {
                coolTime = TickTimer.CreateFromSeconds(Runner, ECooldownTime);
            }

            if (coolTime.Expired(Runner))
            {
                skillEStack++;

                if (skillEStack < MaxEStack)
                {
                    coolTime = TickTimer.CreateFromSeconds(Runner, ECooldownTime);
                }
                else
                {
                    coolTime = default;
                }
            }
        }
    }

    private void ProcessInput(GamePlayInput input, NetworkButtons previousButtons)
    {
        if (input.Buttons.WasPressed(previousButtons, EInputButton.SkillE))
        {
            if (skillEStack > 0)
            {
                skillEStack--;
                SkillE();
            }
        }

        PreviousButtons = input.Buttons;
    }

    private void SkillE()
    {
        // [Shared] 내가 Spawn 하므로 내가 이 결계의 State 권한을 갖는다.
        Runner.Spawn(catchCircle, transform.position, Quaternion.identity,
            Runner.LocalPlayer, (runner, o) => { o.GetComponent<CatchCircle>().Init(); });
    }
}