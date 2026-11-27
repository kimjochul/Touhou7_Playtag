using System.Collections;
using UnityEngine;

public enum EffectType
{
    Walk, // 완료
    Run, // 완료
    Jump, // 완료
    Land, // 완료
    WallDespawn,    // 테스트 필요
    CatchCircle,    // 테스트 필요
    Cage,           // 테스트 필요
    SpawnQ,         // 테스트 필요
    GetQ,           // 테스트 필요
    YoumuQ,
    RanQ,
    FakeChen,       // 테스트 필요
    ChenCat,        // 테스트 필요
    YuyukoQ,
    YukariQIn,
    YukariQOut,
    WaterWalk,
    UnderWater,
}

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("배경음 관련")] 
    public AudioSource backgroundMusic;
    public AudioClip[] backGroundClips;

    [Header("이펙트 소리 관련")] 
    private AudioSource[] sfxPlayers; 
    private int channelIndex;
    public AudioClip[] effectClips;
    
    private float currentEffectVolume = 0.5f;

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
        }
    }

    public void InitEffectSounds(float initialVolume)
    {
        currentEffectVolume = initialVolume;
        sfxPlayers = new AudioSource[effectClips.Length];
        
        for (int i = 0; i < sfxPlayers.Length; i++)
        {
            GameObject sfxObj = new GameObject($"SFX_Player_{i}");
            sfxObj.transform.SetParent(transform); 
            
            sfxPlayers[i] = sfxObj.AddComponent<AudioSource>();
            sfxPlayers[i].playOnAwake = false;
            sfxPlayers[i].spatialBlend = 1f;
            sfxPlayers[i].loop = false;
            sfxPlayers[i].volume = currentEffectVolume;
            sfxPlayers[i].maxDistance = 8f;
            sfxPlayers[i].rolloffMode = AudioRolloffMode.Linear;
        }
    }

    public void PlayEffect(EffectType type, Vector3 position)
    {
        if (sfxPlayers == null) return;

        for (int i = 0; i < sfxPlayers.Length; i++)
        {
            int loopIndex = (i + channelIndex) % sfxPlayers.Length;
            
            if (!sfxPlayers[loopIndex].isPlaying) // 쉬고 있는 채널 찾기
            {
                channelIndex = loopIndex;
                sfxPlayers[loopIndex].transform.position = position; // 소리가 날 위치로 스피커 이동
                sfxPlayers[loopIndex].clip = effectClips[(int)type]; // 클립 셋팅
                sfxPlayers[loopIndex].volume = currentEffectVolume;  // 현재 볼륨 적용
                sfxPlayers[loopIndex].Play();
                
                StartCoroutine(ClearClipAfterPlaying(sfxPlayers[loopIndex]));
                break;
            }
        }
    }

    private IEnumerator ClearClipAfterPlaying(AudioSource source)
    {
        yield return new WaitForSeconds(source.clip.length);
        
        if (!source.isPlaying)
        {
            source.clip = null;
        }
    }

    public AudioClip GetEffectClip(EffectType type)
    {
        return effectClips[(int)type];
    }

    public void SetBgmVolume(float volume)
    {
        if (backgroundMusic != null)
        {
            backgroundMusic.volume = volume;
        }
    }

    public void SetEffectVolume(float volume)
    {
        currentEffectVolume = volume;
        if (sfxPlayers != null)
        {
            for (int i = 0; i < sfxPlayers.Length; i++)
            {
                sfxPlayers[i].volume = volume;
            }
        }
    }

    public void PlayBackgroundMusic(int sceneIndex)
    {
        if (backgroundMusic == null || backGroundClips == null || backGroundClips.Length == 0) return;

        int targetIndex = 0;
        
        switch (sceneIndex)
        {
            case 0:
                targetIndex = 0;
                break;
            case 1:
                targetIndex = 1;
                break;
            case 2:
                targetIndex = 1;
                break;
        }

        if (targetIndex < backGroundClips.Length && backGroundClips[targetIndex] != null)
        {
            if (backgroundMusic.clip != backGroundClips[targetIndex])
            {
                backgroundMusic.clip = backGroundClips[targetIndex];
                backgroundMusic.Play();
            }
        }
    }

    public void StopBackgroundMusic()
    {
        if (backgroundMusic != null)
        {
            backgroundMusic.Stop();
        }
    }
}