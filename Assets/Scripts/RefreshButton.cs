using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class RefreshButton : MonoBehaviour
{
    private Button refreshButton;
    
    public UIManager uIManager;

    private void Awake()
    {
        uIManager = FindFirstObjectByType<UIManager>();
        
        if (refreshButton == null)
            refreshButton = GetComponent<Button>();
        
        refreshButton.onClick.AddListener(Refresh);
        
    }

    private void Refresh()
    {
        StartCoroutine(RefreshWait());
    }

    private IEnumerator RefreshWait()
    {
        refreshButton.interactable = false;
        
        uIManager.RefreshSessionListUI();

        yield return new WaitForSeconds(1f);
        
        refreshButton.interactable = true;

    }
}
