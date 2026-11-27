using System;
using System.Collections;
using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ChatManager : NetworkBehaviour
{
    public static ChatManager Instance;
    
    [Header("UI References")]
    public GameObject chatPanel;
    public TMP_InputField chatInput;
    public Button sendChatButton;
    public GameObject chattingObject;
    public ScrollRect scrollRect;
    public Image chatUI;
    public Image chatEnterUI;

    private string _myNickName;
    
    // 평소 상태인 회색 색상을 미리 정의
    private readonly Color _defaultChatColor = Color.black;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
        
    }

    private void Start()
    {
        _myNickName = PlayerPrefs.GetString("NickName", "Unknown");

        if (chatUI != null)
        {
            chatUI.color = _defaultChatColor;
            chatEnterUI.color = _defaultChatColor;
        }

        if (sendChatButton != null)
            sendChatButton.onClick.AddListener(SendChatMessage);

        if (chatInput != null)
        {
            chatInput.onSubmit.AddListener(OnSubmit);
            chatInput.characterLimit = 100;
        }
    }

    private void Update()
    {
        if (Keyboard.current.enterKey.wasPressedThisFrame)
        {
            if (SettingManager.Instance.settingsPanel.activeSelf)
                return;
            
            if (!chatInput.isFocused)
            {
                if (!chatPanel.activeSelf) 
                {
                    chatPanel.SetActive(true);
                    chatUI.gameObject.SetActive(false);
                    
                    // 채팅창을 열었으므로 chatUI 알림(흰색)을 다시 회색으로 원상복구
                    if (chatUI != null)
                    {
                        chatUI.color = _defaultChatColor;
                        chatEnterUI.color = _defaultChatColor;
                    }
                }

                chatInput.ActivateInputField();
            }
            
            if (chatPanel.activeSelf)
            {
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
            }
        }
    }
    
    private void OnSubmit(string text)
    {
        SendChatMessage();
        chatInput.ActivateInputField();
    }

    private void SendChatMessage()
    {
        if (string.IsNullOrWhiteSpace(chatInput.text)) return;
        
        string message = $"{_myNickName}:\u00A0{chatInput.text}";
        
        RPC_SendMessage(message);

        chatInput.text = "";
    }
    
    // info 매개변수를 통해 발신자 정보를 받아옴
    [Rpc(RpcSources.All, RpcTargets.All)]
    public void RPC_SendMessage(string message, RpcInfo info = default)
    {
        GameObject newChat = Instantiate(chattingObject, scrollRect.content);
        TextMeshProUGUI textComp = newChat.GetComponentInChildren<TextMeshProUGUI>();
        
        if (textComp != null)
            textComp.text = message;

        // 유니티 UI 시스템은 Lazy Update라 확실히 하기 위해 사용함.
        LayoutRebuilder.ForceRebuildLayoutImmediate(newChat.GetComponent<RectTransform>());

        StartCoroutine(ScrollToBottom());

        if (info.Source != Runner.LocalPlayer && !chatPanel.activeSelf)
        {
            if (chatUI != null)
            {
                chatUI.color = Color.white; 
                chatEnterUI.color = Color.white;
            }
        }
    }

    private IEnumerator ScrollToBottom()
    {
        yield return new WaitForEndOfFrame();
        if (scrollRect != null)
            scrollRect.verticalNormalizedPosition = 0f;
    }
}