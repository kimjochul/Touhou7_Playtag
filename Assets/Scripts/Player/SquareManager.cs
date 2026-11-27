using Fusion;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class SquareManager : NetworkBehaviour
{
    [Header("UI & Prefabs")]
    public GameObject f1Panel;
    public GameObject[] playerPrefabs;

    [SerializeField] private NetworkObject _currentLocalPlayer;

    private void Update()
    {
        if (Keyboard.current.f1Key.wasPressedThisFrame)
        {
            f1Panel.SetActive(!f1Panel.activeSelf);

            if (f1Panel.activeSelf)
            {
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
            }
        }

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            f1Panel.SetActive(false);
        }
    }

    public void RespawnPlayer(int index)
    {
        if (_currentLocalPlayer == null)
        {
            Debug.Log("_currentLocalPlayer = null");
            return;
        }

        // [Shared] 내가 소유한 캐릭터만 교체 가능
        if (!_currentLocalPlayer.HasStateAuthority)
        {
            Debug.LogWarning("내 캐릭터가 아니라서 교체할 수 없습니다.");
            return;
        }

        Vector3 spawnPos = _currentLocalPlayer.transform.position;
        Quaternion spawnRot = _currentLocalPlayer.transform.rotation;

        Runner.Despawn(_currentLocalPlayer);
        _currentLocalPlayer = null;

        // ===== [Shared 변경] =====
        // SquareManager 는 씬 오브젝트라서 Object.InputAuthority 가 None 이다.
        // 새 캐릭터의 주인은 '나'여야 하므로 Runner.LocalPlayer 를 넘긴다.
        var newPlayer = Runner.Spawn(playerPrefabs[index], spawnPos, spawnRot, Runner.LocalPlayer);
        Runner.SetPlayerObject(Runner.LocalPlayer, newPlayer);

        f1Panel.SetActive(false);
    }

    public void SetLocalPlayer(NetworkObject playerObject)
    {
        _currentLocalPlayer = playerObject;
    }

    public void Shutdown()
    {
        Runner.Shutdown();
        SceneManager.LoadScene(0);

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }
}