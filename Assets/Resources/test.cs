using UnityEngine;

public class test : MonoBehaviour
{
    [Header("Water Detection Settings")] [Tooltip("Select the layer used to detect water.")]
    public LayerMask waterLayer;

    [Tooltip("Select the layer used to detect the ground.")]
    public LayerMask groundLayer;

    private float speed;
    private CharacterController character;
    public GameObject playerCamera;
    private float CameraY;
    private RaycastHit isGround;
    public ParticleSystem ripple;
    //public ParticleSystem splash;
    private float velocityXZ;
    private float velocityY;
    private Vector3 playerPos;
    public bool inWater = false, inGround = false;
    RaycastHit hitGround, hitWater;
    private float checkDistance = 3f;

    [Range(0.1f, 0.49f)] public float scale = 0.49f;
    private float power = 0.05f;
    float velocityH;


    // Start is called before the first frame update yup
    void Start()
    {
        Application.targetFrameRate = 60;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        inWater = false;
        inGround = false;
        character = GetComponent<CharacterController>();


    }

    // Update is called once per frame
    void Update()
    {
        PlayerMovement();

        velocityXZ = Vector3.Distance(new Vector3(transform.position.x, 0, transform.position.z),
            new Vector3(playerPos.x, 0, playerPos.z));
        velocityY = Vector3.Distance(new Vector3(0, transform.position.y, 0), new Vector3(0, playerPos.y, 0));
        playerPos = transform.position;

        if (isGround.collider) ripple.transform.position = transform.position + transform.forward;
        else ripple.transform.position = transform.position;
        Shader.SetGlobalVector("_Player", transform.position);
        DetectSurface(); // sua função de raycast
    }

    void PlayerMovement()
    {
        Vector3 camRight = playerCamera.transform.right;
        Vector3 camForward = playerCamera.transform.forward;
        camRight.y = 0;
        camForward.y = 0;

    }


    void DetectSurface()
    {
        // Initial height offset for the raycast origin (slightly above the player)
        Vector3 origin = transform.position + Vector3.up * 1.5f;


        RaycastHit[] hits = Physics.RaycastAll(
            origin,
            Vector3.down,
            checkDistance,
            ~0,
            QueryTriggerInteraction.Collide
        );

// Sort collision hits from the closest to the farthest
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

// Flags
        bool waterFirst = false;
        bool groundDetected = false;
        bool waterDetected = false;
        //var main = splash.main;


// Evaluate detected collisions
        foreach (var hit in hits)
        {

            int hitLayer = hit.collider.gameObject.layer;


            if (((1 << hitLayer) & waterLayer) != 0)
            {
                waterDetected = true;
                inWater = waterDetected;
                if (!groundDetected)
                {
                    waterFirst = true;
                    inWater = waterFirst;
                    inGround = false;
                    //splash.transform.position = hit.point; // <-- Exact collision position with the water
                    //splash.transform.position =
                    //    splash.transform.position; // <-- Exact raycast hit position on the water surface
                    //splash.gameObject.SetActive(true);

                }

                break;
            }
            else if (((1 << hitLayer) & groundLayer) != 0)
            {
                groundDetected = true;
                inGround = groundDetected;
                inWater = false;
                break;
            }
        }

// --- Particle Effect Control ---
        ripple.gameObject.SetActive(waterFirst);
        inWater = waterFirst;


        float moveThreshold = 2f;

        float fallSpeed = character.velocity.y;


        if (fallSpeed < -6f)
        {
            //splash.gravityModifier = -0.5f;
        }
        else
        {
            //splash.gravityModifier = 0.1f; //Down Force
        }

        if (waterFirst && character.velocity.magnitude > 0.1f && Time.renderedFrameCount % 8 == 0)
        {
            CreateRipple(0, 360, 20, 0.005f, 0.0002f, 0.01f);
            //splash.Play();
            ripple.loop = true;

        }
        else if (waterFirst && character.velocity.magnitude <= moveThreshold)
        {
            //splash.Stop();
            ripple.Stop();
            ripple.loop = false;

        }

        if (!waterFirst)
        {
            //splash.Stop();
            ripple.Stop();
            ripple.loop = false;

        }

        // --- Debug ---
        Debug.DrawRay(origin, Vector3.down * checkDistance, Color.white);



    }



    void CreateRipple(int Start, int End, int Delta, float speed, float Size, float Lifetime)
    {
        ripple.transform.eulerAngles = new Vector3(0, Start, 0);

        for (int i = Start; i < End; i += Delta)
        {
            ripple.Emit(transform.position, Vector3.zero, scale, power, Color.white);
            ripple.transform.Rotate(Vector3.up * Delta, Space.World);
        }
    }
}
