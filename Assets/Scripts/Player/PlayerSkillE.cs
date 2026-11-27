using Fusion;
using UnityEngine;
using TH07;
using UnityEngine.UI;

public class PlayerSkillE : NetworkBehaviour
{
    private TH07Player _player;

    [Networked] public NetworkButtons PreviousButtons { get; set; }

    [Header("변신")]
    [Networked, OnChangedRender(nameof(ToggleVisuals))]
    public int CurrentChangeIndex { get; set; }
    public GameObject[] changeObjects;

    [Header("달리기 게이지 설정")]
    public float maxStamina = 100f;
    public float staminaDrainRate = 20f;
    public float staminaRegenRate = 15f;
    public float regenDelay = 3f;

    public Image runGageImage;

    [Networked] public float CurrentStamina { get; set; }
    [Networked] public TickTimer RegenDelayTimer { get; set; }
    [Networked] public TickTimer FullStaminaHideTimer { get; set; }

    public override void Spawned()
    {
        _player = GetComponentInParent<TH07Player>();

        // ===== [Shared 필수] =====
        // Spawned() 는 모든 클라이언트에서 실행된다.
        // Networked 값 초기화는 권한자(= 이 캐릭터를 Spawn 한 본인)만 해야 한다.
        if (Object.HasStateAuthority)
        {
            CurrentStamina = maxStamina;
            FullStaminaHideTimer = TickTimer.CreateFromSeconds(Runner, 0f);
        }

        ToggleVisuals();
    }

    public override void FixedUpdateNetwork()
    {
        // [Shared 필수] 프록시에서 Networked 쓰기 차단
        if (!Object.HasStateAuthority) return;

        if (_player != null && _player.isCatched)
            return;

        if (GetInput(out GamePlayInput input))
        {
            if (ChatManager.Instance.chatPanel.activeSelf)
                return;

            ProcessInput(input, PreviousButtons);
        }

        HandleStaminaVisibilityLogic();
    }

    private void HandleStaminaVisibilityLogic()
    {
        if (CurrentStamina < maxStamina)
        {
            FullStaminaHideTimer = TickTimer.None;
        }
        else
        {
            if (FullStaminaHideTimer.IsRunning == false && !FullStaminaHideTimer.Expired(Runner))
            {
                FullStaminaHideTimer = TickTimer.CreateFromSeconds(Runner, 2f);
            }
        }
    }

    public bool TryConsumeStamina()
    {
        if (!Object.HasStateAuthority) return false;
        if (CurrentStamina <= 0) return false;

        CurrentStamina -= staminaDrainRate * Runner.DeltaTime;
        if (CurrentStamina < 0) CurrentStamina = 0;

        RegenDelayTimer = TickTimer.CreateFromSeconds(Runner, regenDelay);
        return true;
    }

    public void TryRegenerateStamina()
    {
        if (!Object.HasStateAuthority) return;

        if (RegenDelayTimer.ExpiredOrNotRunning(Runner))
        {
            if (CurrentStamina < maxStamina)
            {
                CurrentStamina += staminaRegenRate * Runner.DeltaTime;
                if (CurrentStamina > maxStamina) CurrentStamina = maxStamina;
            }
        }
    }

    public override void Render()
    {
        UpdateStaminaUI();
    }

    private void UpdateStaminaUI()
    {
        // [Shared] HasInputAuthority -> HasStateAuthority
        if (Object == null || !Object.HasStateAuthority) return;

        if (runGageImage == null) return;

        runGageImage.fillAmount = CurrentStamina / maxStamina;

        bool shouldShow = !FullStaminaHideTimer.Expired(Runner);

        if (CurrentStamina < maxStamina)
        {
            shouldShow = true;
        }

        if (runGageImage.transform.parent.gameObject.activeSelf != shouldShow)
        {
            runGageImage.transform.parent.gameObject.SetActive(shouldShow);
        }
    }

    private void ProcessInput(GamePlayInput input, NetworkButtons previousButtons)
    {
        if (input.Buttons.WasPressed(previousButtons, EInputButton.SkillE))
        {
            SkillE();
        }
        PreviousButtons = input.Buttons;
    }

    private void SkillE()
    {
        CurrentChangeIndex = (CurrentChangeIndex + 1) % changeObjects.Length;
    }

    public void ToggleVisuals()
    {
        for (int i = 0; i < changeObjects.Length; i++)
        {
            if (changeObjects[i] != null)
            {
                changeObjects[i].SetActive(i == CurrentChangeIndex);
            }
        }
    }
}