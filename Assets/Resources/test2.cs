using UnityEngine;
using Fusion.Addons.SimpleKCC;

public class test2 : MonoBehaviour
{
    [Header("Water Detection Settings")] 
    public LayerMask waterLayer;
    public LayerMask groundLayer;

    [Header("VFX Prefabs (할당 필수)")]
    [Tooltip("프로젝트 폴더에 있는 파티클 프리팹을 직접 넣어주세요.")]
    public ParticleSystem ripplePrefab;

    private ParticleSystem localRipple;

    private SimpleKCC character;
    private float checkDistance = 3f;

    public bool inWater = false;
    public bool inGround = false;

    [Range(0.1f, 0.49f)] public float scale = 0.49f;
    private float power = 0.05f;

    void Start()
    {
        character = GetComponentInParent<SimpleKCC>();

        if (ripplePrefab != null)
        {
            localRipple = Instantiate(ripplePrefab, transform.position, Quaternion.identity);
            localRipple.gameObject.SetActive(false);
        }
    }

    void Update()
    {
        if (localRipple == null) return;

        localRipple.transform.position = inGround ? transform.position + transform.forward : transform.position;

        Shader.SetGlobalVector("_Player", transform.position); 

        DetectSurface(); 
    }

    void DetectSurface()
    {
        Vector3 origin = transform.position + Vector3.up * 1.5f;
        int combinedMask = waterLayer | groundLayer;

        bool waterFirst = false;

        // 1. 발밑 수면 및 바닥 감지 (파문/스플래시 이펙트용)
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, checkDistance, combinedMask, QueryTriggerInteraction.Collide))
        {
            int hitLayer = hit.collider.gameObject.layer;

            if (((1 << hitLayer) & waterLayer) != 0)
            {
                waterFirst = true;
                inGround = false;
            }
            else if (((1 << hitLayer) & groundLayer) != 0)
            {
                inGround = true;
                waterFirst = false;
            }
        }
        else
        {
            inGround = false;
        }

        // 2. 몸통 잠수 감지 (물이 두께가 있는 Box 형태일 때 정상 작동)
        bool isInsideWaterBox = Physics.CheckSphere(transform.position + Vector3.up * 1f, 0.5f, waterLayer, QueryTriggerInteraction.Collide);

        // 3. 머리 위 수면 감지 (물이 얇은 평면이라서 그 아래로 푹 빠졌을 때를 위한 궁극기!)
        bool isWaterSurfaceAbove = false;
        // 캐릭터 머리 위 50m 지점에서 아래로 레이를 쏴서 '물 표면'의 Y좌표를 찾습니다.
        if (Physics.Raycast(transform.position + Vector3.up * 50f, Vector3.down, out RaycastHit waterHit, 50f, waterLayer, QueryTriggerInteraction.Collide))
        {
            // 수면의 높이가 내 발(Y)보다 높거나 같으면 무조건 물 속에 있는 것!
            if (waterHit.point.y >= transform.position.y)
            {
                isWaterSurfaceAbove = true;
            }
        }

        // 셋 중 하나라도 해당하면 물 속에 있는 것으로 판정! (완벽 방어)
        inWater = waterFirst || isInsideWaterBox || isWaterSurfaceAbove;

        localRipple.gameObject.SetActive(waterFirst);
        ManageVFXStates(waterFirst);

        Debug.DrawRay(origin, Vector3.down * checkDistance, Color.white);
    }

    void ManageVFXStates(bool waterFirst)
    {
        float moveThreshold = 2f;
        float currentSpeed = character != null ? character.RealVelocity.magnitude : 0f;


        if (waterFirst && currentSpeed > 0.1f && Time.renderedFrameCount % 8 == 0)
        {
            CreateRipple(0, 360, 20, 0.005f, 0.0002f, 0.01f);
            
            var rippleMain = localRipple.main;
            rippleMain.loop = true;
        }
        else if (waterFirst && currentSpeed <= moveThreshold)
        {
            localRipple.Stop();
            var rippleMain = localRipple.main;
            rippleMain.loop = false;
        }

        if (!waterFirst)
        {
            localRipple.Stop();
            var rippleMain = localRipple.main;
            rippleMain.loop = false;
        }
    }

    void CreateRipple(int Start, int End, int Delta, float speed, float Size, float Lifetime)
    {
        localRipple.transform.eulerAngles = new Vector3(0, Start, 0);

        for (int i = Start; i < End; i += Delta)
        {
            localRipple.Emit(transform.position, Vector3.zero, scale, power, Color.white);
            localRipple.transform.Rotate(Vector3.up * Delta, Space.World);
        }
    }
    
    private void OnDestroy()
    {
        if (localRipple != null) Destroy(localRipple.gameObject);
    }
}