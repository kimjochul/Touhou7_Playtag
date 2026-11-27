using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class SetCursor : MonoBehaviour
{
    private GameManager _gameManager;
    private ChatManager _chatManager;
    private SquareManager _squareManager;
    private SettingManager _settingManager;

    private void Start()
    {
        TryGetComponent<GameManager>(out _gameManager);
        TryGetComponent<ChatManager>(out _chatManager);
        TryGetComponent<SquareManager>(out _squareManager);
        _settingManager = SettingManager.Instance;
    }

    void Update()
    {
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (_gameManager != null && !_gameManager.isStart)
                return;

            if (GameManager.IsGameOverStatic)
                return;

            if (_chatManager != null && _chatManager.chatPanel.activeSelf)
                return;

            if (_squareManager != null && _squareManager.f1Panel.activeSelf)
                return;

            if (_settingManager != null && _settingManager.settingsPanel.activeSelf)
                return;
            
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Confined;
        }
    }
}
