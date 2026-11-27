using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SessionEntryPrefab : MonoBehaviour
{
    public TextMeshProUGUI sessionName;
    public bool isPrivate;
    public GameObject isPrivateIcon;
    public Sprite lockSprite;
    public string sessionKey;
    public TextMeshProUGUI playerCount;
    public Button joinButton;
    
    public UIManager uIManager;

    private void Awake()
    {
        joinButton.onClick.AddListener(JoinSession);
        uIManager = FindFirstObjectByType<UIManager>();
        
    }

    private void Start()
    {
        transform.localScale = Vector3.one;
        transform.localPosition = Vector3.zero;

        if (isPrivate)
        {
            isPrivateIcon.GetComponent<Image>().sprite = lockSprite;
        }
        
    }

    private void JoinSession()
    {
        uIManager.createSessionCanvas.SetActive(false);
        uIManager.ConnectToSession(sessionName.text, isPrivate, sessionKey);
    }
}
