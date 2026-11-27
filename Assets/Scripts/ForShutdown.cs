using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ForShutdown : MonoBehaviour
{
    private NetworkRunner _networkRunner;
    public void SceneChange()
    {
        _networkRunner = FindAnyObjectByType<NetworkRunner>();
        if (_networkRunner == null)
        {
            Debug.Log("_networkRunner = null");
            SceneManager.LoadScene(0);
        }
        else
        {
            Debug.Log("_networkRunner != null");
            _networkRunner.Shutdown();
            SceneManager.LoadScene(0);

        }
    }
}
