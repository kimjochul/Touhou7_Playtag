using Fusion;
using UnityEngine;

public class ChenCat : NetworkBehaviour
{
    [Header("Network Settings")]
    [Networked] private TickTimer life { get; set; }
    [Networked] private float spawnedTime { get; set; }

    [Header("Character References")]
    [SerializeField] private GameObject chenCat0; 
    [SerializeField] private GameObject chenCat1;
    [SerializeField] private AudioSource oiia;
    
    [Header("Movement Settings")]
    [SerializeField] private float rotationSpeed = 2000f; 
    [SerializeField] private float swapDelay = 6.0f; 
    [SerializeField] private float bounceSpeed = 10f; // 위아래 속도 (숫자가 클수록 빠름)

    [Header("Light Settings")]
    [SerializeField] private GameObject lightPrefab; 
    [SerializeField] private int lightCount = 7;
    [SerializeField] private float lightRotationSpeed = 1.2f;
    [SerializeField] private float orbitRadius = 7.0f;

    private Light[] lights; 
    private bool isSwapped = false; 

    public override void Spawned()
    {
        if (Object.HasStateAuthority) spawnedTime = Runner.SimulationTime;

        if (chenCat0 != null) chenCat0.SetActive(true);
        if (chenCat1 != null) 
        {
            chenCat1.SetActive(false);
            chenCat1.transform.localPosition = Vector3.zero;
        }

        InitRainbowLights(false);
        Init();
    }
    
    public void Init()
    {
        if (Object.HasStateAuthority)
        {
            life = TickTimer.CreateFromSeconds(Runner, 35f);
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (life.Expired(Runner))
        {
            if (Object.HasStateAuthority) Runner.Despawn(Object);
        }
    }

    private void Update()
    {
        if (Runner == null) return;

        float currentTime = (float)Runner.SimulationTime;
        float elapsed = currentTime - spawnedTime;

        // 6초 뒤 교체
        if (!isSwapped && elapsed >= swapDelay)
        {
            if (chenCat0 != null) chenCat0.SetActive(false);
            if (chenCat1 != null) chenCat1.SetActive(true);
            if (oiia != null) oiia.Play();
            SetLightsActive(true);
            isSwapped = true;
        }

        // 교체 후 로직
        if (isSwapped && chenCat1 != null)
        {
            // 회전
            chenCat1.transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime);

            // Y축 0 ~ 1 왕복 (Sin은 -1~1 -> 여기에 +1 하면 0~2 -> 여기에 *0.5 하면 0~1)
            float waveY = (Mathf.Sin(currentTime * bounceSpeed) + 1.0f) * 0.5f; 
            chenCat1.transform.localPosition = new Vector3(0, waveY, 0);
            
            UpdateLightMovement(currentTime);
        }
    }

    private void InitRainbowLights(bool initialState)
    {
        if (lightPrefab == null) return;
        lights = new Light[lightCount];
        for (int i = 0; i < lightCount; i++)
        {
            GameObject go = Instantiate(lightPrefab, transform);
            lights[i] = go.GetComponent<Light>();
            float hue = (float)i / lightCount;
            lights[i].color = Color.HSVToRGB(hue, 1f, 1f);
            go.SetActive(initialState);
        }
    }

    private void SetLightsActive(bool active)
    {
        if (lights == null) return;
        foreach (var l in lights) if (l != null) l.gameObject.SetActive(active);
    }

    private void UpdateLightMovement(float time)
    {
        if (lights == null) return;
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] == null) continue;

            // 단순 원형 공전 (랜덤 제거)
            float angle = (time * lightRotationSpeed) + (i * (Mathf.PI * 2 / lights.Length));
            float x = Mathf.Cos(angle) * orbitRadius;
            float z = Mathf.Sin(angle) * orbitRadius;
            float y = 1.0f; // 빛 높이 고정

            lights[i].transform.localPosition = new Vector3(x, y, z);
            lights[i].transform.LookAt(transform.position + chenCat1.transform.localPosition);
        }
    }
}