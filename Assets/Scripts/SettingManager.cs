using System.Collections.Generic;
using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SettingManager : MonoBehaviour
{
    public static SettingManager Instance;
    private ChatManager _chatManager;
    
    [Header("Setting Button")]
    public Button settingButton;

    [Header("Setting UI Panel")]
    public GameObject settingsPanel;
    private Keyboard _keyboard;

    [Header("화면 해상도")]
    [SerializeField] private TMP_Dropdown resolutionDropdown;
    private List<Resolution> _resolutions = new List<Resolution>();

    [Header("창모드")] 
    public Toggle windowToggle;

    [Header("마우스 감도")]
    public float sensitivity = 1f;
    public Slider sensitivitySlider;
    public TextMeshProUGUI sensitivityText;

    [Header("배경음 관련")] 
    public float bgmSoundVolume = 0.5f;
    public Slider bgmSoundVolumeSlider;
    public TextMeshProUGUI bgmSoundVolumeText;

    [Header("이펙트 소리 관련")] 
    public float effectSoundVolume = 0.5f;
    public Slider effectSoundVolumeSlider;
    public TextMeshProUGUI effectSoundVolumeText;
    
    [Header("로비, 게임 종료 버튼")]
    public Button lobbyButton;
    public Button exitButton;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        _keyboard = Keyboard.current;
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }
    
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        CanUseButtons();
        
        _chatManager = FindFirstObjectByType<ChatManager>();
        AudioManager.Instance.PlayBackgroundMusic(scene.buildIndex);
    }

    private void Start()
    {
        InitResolution();
        LoadSettings();
        AudioManager.Instance.InitEffectSounds(effectSoundVolume);
        
        settingButton.onClick.AddListener(SettingOnOffButton);
        
        resolutionDropdown.onValueChanged.AddListener(SetResolution);
        windowToggle.onValueChanged.AddListener(SetWindowMode);
        
        sensitivitySlider.onValueChanged.AddListener(OnSensitivityChanged);
        
        bgmSoundVolumeSlider.onValueChanged.AddListener(OnBgmVolumeChanged);
        effectSoundVolumeSlider.onValueChanged.AddListener(OnEffectVolumeChanged);

        lobbyButton.onClick.AddListener(Shutdown);
        exitButton.onClick.AddListener(ExitGame);
    }

    private void Update()
    {
        if (_keyboard != null && _keyboard.escapeKey.wasPressedThisFrame)
        {
            if (SceneManager.GetActiveScene().buildIndex == 0)
                return;
            
            ToggleSettingsPanel();
        }
    }

    private void SettingOnOffButton()
    {
        settingsPanel.SetActive(!settingsPanel.activeSelf);
    }

    private void CanUseButtons()
    {
        int currentSceneIndex = SceneManager.GetActiveScene().buildIndex;
        
        settingButton.gameObject.SetActive(currentSceneIndex == 0);
        lobbyButton.gameObject.SetActive(currentSceneIndex != 0);
    }

    private void ToggleSettingsPanel()
    {
        if (_chatManager != null && _chatManager.chatPanel.activeSelf)
        {
            _chatManager.chatPanel.SetActive(false);
            _chatManager.chatUI.gameObject.SetActive(true);
            return;
        }
            
        settingsPanel.SetActive(!settingsPanel.activeSelf);

        if (settingsPanel.activeSelf)
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }
        
        if (!settingsPanel.activeSelf)
        {
            SaveSettings();
        }
    }

    public void InitResolution()
    {
        Resolution[] rawResolutions = Screen.resolutions; 
        
        resolutionDropdown.ClearOptions();
        _resolutions.Clear(); 

        HashSet<string> resolutionSet = new HashSet<string>();
        int currentResolutionIndex = 0;

        for (int i = 0; i < rawResolutions.Length; i++)
        {
            string option = $"{rawResolutions[i].width} x {rawResolutions[i].height}"; 
        
            if (resolutionSet.Add(option))
            {
                _resolutions.Add(rawResolutions[i]); 

                if (rawResolutions[i].width == Screen.currentResolution.width &&
                    rawResolutions[i].height == Screen.currentResolution.height)
                {
                    currentResolutionIndex = resolutionDropdown.options.Count;
                }
                resolutionDropdown.options.Add(new TMP_Dropdown.OptionData(option));
            }
        }

        resolutionDropdown.value = currentResolutionIndex;
        resolutionDropdown.RefreshShownValue();
    }

    public void SetResolution(int resolutionIndex)
    {
        if (resolutionIndex < 0 || resolutionIndex >= _resolutions.Count) return;

        Resolution resolution = _resolutions[resolutionIndex];
        Screen.SetResolution(resolution.width, resolution.height, Screen.fullScreen);
    }
    
    public void SetWindowMode(bool isWindowed)
    {
        Screen.fullScreen = !isWindowed;
    }

    public void OnSensitivityChanged(float value)
    {
        sensitivity = value;
        sensitivityText.text = Mathf.RoundToInt(value * 100).ToString();
    }

    public void OnBgmVolumeChanged(float value)
    {
        bgmSoundVolume = value;
        bgmSoundVolumeText.text = Mathf.RoundToInt(value * 100).ToString();
        AudioManager.Instance.SetBgmVolume(value);
    }

    public void OnEffectVolumeChanged(float value)
    {
        effectSoundVolume = value;
        effectSoundVolumeText.text = Mathf.RoundToInt(value * 100).ToString();
        AudioManager.Instance.SetEffectVolume(value);
    }

    public void SaveSettings()
    {
        PlayerPrefs.SetFloat("Sensitivity", sensitivity);
        PlayerPrefs.SetFloat("BgmSoundVolume", bgmSoundVolume);
        PlayerPrefs.SetFloat("EffectSoundVolume", effectSoundVolume);
        PlayerPrefs.SetInt("WindowMode", windowToggle.isOn ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void LoadSettings()
    {
        sensitivity = PlayerPrefs.GetFloat("Sensitivity", 0.5f);
        sensitivitySlider.value = sensitivity;
        sensitivityText.text = Mathf.RoundToInt(sensitivity * 100).ToString();

        bgmSoundVolume = PlayerPrefs.GetFloat("BgmSoundVolume", 0.5f);
        bgmSoundVolumeSlider.value = bgmSoundVolume;
        bgmSoundVolumeText.text = Mathf.RoundToInt(bgmSoundVolume * 100).ToString();
        
        effectSoundVolume = PlayerPrefs.GetFloat("EffectSoundVolume", 0.5f);
        effectSoundVolumeSlider.value = effectSoundVolume;
        effectSoundVolumeText.text = Mathf.RoundToInt(effectSoundVolume * 100).ToString();
        
        bool isWindowed = PlayerPrefs.GetInt("WindowMode", 0) == 1;
        windowToggle.isOn = isWindowed;
        Screen.fullScreen = !isWindowed;

        AudioManager.Instance.SetBgmVolume(bgmSoundVolume);
        AudioManager.Instance.PlayBackgroundMusic(SceneManager.GetActiveScene().buildIndex);
    }

    public void Shutdown()
    {
        AudioManager.Instance.StopBackgroundMusic();
        settingsPanel.SetActive(false);
        
        var runner = FindFirstObjectByType<NetworkRunner>();

        if (runner != null)
        {
            runner.Shutdown();
        }

        SceneManager.LoadScene(0);
    }

    public async void ExitGame()
    {
        var runner = FindFirstObjectByType<NetworkRunner>();

        if (runner != null)
        {
            await runner.Shutdown();
        }

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}