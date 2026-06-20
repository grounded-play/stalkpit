using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class MissionObjectivePickup : MonoBehaviour, IInteractable
{
    [SerializeField] int floor;
    [SerializeField] int gridX;
    [SerializeField] int gridZ;
    [SerializeField] float checkInterval = 0.35f;
    [SerializeField] Light statusLight;
    [SerializeField] Transform coreVisual;

    bool collected;

    public string InteractHint => "[ E ] RETRIEVE";

    public void Configure(MapGenerator.RoomCoord objectiveRoom)
    {
        floor = objectiveRoom.floor;
        gridX = objectiveRoom.x;
        gridZ = objectiveRoom.z;
    }

    void Start()
    {
        StartCoroutine(MonitorCrewPosition());
    }

    void Update()
    {
        if (coreVisual != null)
            coreVisual.Rotate(Vector3.up, 75f * Time.deltaTime, Space.Self);

        if (statusLight != null)
            statusLight.intensity = 0.8f + Mathf.Sin(Time.time * 4f) * 0.25f;
    }

    public void Interact(GameObject instigator)
    {
        TryCollectByPlayer();
    }

    void OnTriggerEnter(Collider other)
    {
        if (IsPlayerTarget(other))
            TryCollectByPlayer();
    }

    void OnTriggerStay(Collider other)
    {
        if (IsPlayerTarget(other))
            TryCollectByPlayer();
    }

    IEnumerator MonitorCrewPosition()
    {
        var wait = new WaitForSeconds(checkInterval);
        while (!collected)
        {
            yield return wait;

            var mission = MissionManager.Instance;
            if (mission == null)
                continue;

            var data = mission.CurrentMission;
            if (data.type != MissionManager.MissionType.RETRIEVAL || data.objectiveComplete)
                yield break;

            var tokens = FindObjectsByType<CrewToken>(FindObjectsSortMode.None);
            foreach (var token in tokens)
            {
                if (token != null && token.IsAlive && !token.IsMoving && token.GridX == gridX && token.GridZ == gridZ)
                {
                    Collect(mission);
                    yield break;
                }
            }
        }
    }

    void TryCollectByPlayer()
    {
        if (collected)
            return;

        var mission = MissionManager.Instance;
        if (mission == null)
            return;

        var data = mission.CurrentMission;
        if (data.type != MissionManager.MissionType.RETRIEVAL || data.objectiveComplete)
            return;

        Collect(mission);
    }

    static bool IsPlayerTarget(Collider other)
    {
        if (other == null)
            return false;

        if (other.CompareTag("Player"))
            return true;

        if (other.GetComponentInParent<FPSController>() != null)
            return true;

        if (other.GetComponentInParent<CharacterController>() != null)
            return true;

        Transform root = other.transform.root;
        return root != null && root.GetComponentInChildren<Camera>() != null;
    }

    void Collect(MissionManager mission)
    {
        if (collected)
            return;

        collected = true;
        mission.ReportProgress(1);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayUIBoot();

        SpawnCollectedBurst();
        Destroy(gameObject);
    }

    void SpawnCollectedBurst()
    {
        var burstGO = new GameObject(name + "_CollectedBurst");
        burstGO.transform.position = transform.position;

        var ps = burstGO.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = false;
        main.duration = 0.4f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.75f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.0f, 2.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.12f);
        main.startColor = new Color(1f, 0.78f, 0.12f, 1f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 36) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.2f;

        ps.Play();
        Destroy(burstGO, 1.5f);
    }

    public static MissionObjectivePickup CreateRuntimeProp(Vector3 position, MapGenerator.RoomCoord objectiveRoom, Transform parent)
    {
        var root = new GameObject("RetrievalObjective");
        root.transform.SetParent(parent, true);
        root.transform.position = position;

        var basePlate = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        basePlate.name = "ObjectiveBase";
        basePlate.transform.SetParent(root.transform, false);
        basePlate.transform.localPosition = new Vector3(0f, 0.08f, 0f);
        basePlate.transform.localScale = new Vector3(0.36f, 0.07f, 0.36f);
        SetMeshEmissive(basePlate, new Color(0.05f, 0.04f, 0.025f), new Color(0.45f, 0.24f, 0f));

        var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        core.name = "ObjectiveCore";
        core.transform.SetParent(root.transform, false);
        core.transform.localPosition = new Vector3(0f, 0.48f, 0f);
        core.transform.localScale = new Vector3(0.24f, 0.24f, 0.24f);
        SetMeshEmissive(core, new Color(0.18f, 0.13f, 0.02f), new Color(1f, 0.72f, 0.08f) * 1.6f);

        var glowGO = new GameObject("ObjectiveGlow");
        glowGO.transform.SetParent(root.transform, false);
        glowGO.transform.localPosition = new Vector3(0f, 0.52f, 0f);
        var glow = glowGO.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = new Color(1f, 0.72f, 0.08f);
        glow.range = 2.2f;
        glow.intensity = 0.95f;
        glow.shadows = LightShadows.None;

        var trigger = root.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 1.0f;
        trigger.center = new Vector3(0f, 0.45f, 0f);

        var rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        var pickup = root.AddComponent<MissionObjectivePickup>();
        pickup.Configure(objectiveRoom);
        pickup.statusLight = glow;
        pickup.coreVisual = core.transform;
        return pickup;
    }

    static void SetMeshEmissive(GameObject obj, Color baseColor, Color emissionColor)
    {
        var renderer = obj.GetComponent<MeshRenderer>();
        if (renderer == null)
            return;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");

        var mat = new Material(shader);
        mat.color = baseColor;
        mat.SetColor("_BaseColor", baseColor);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", emissionColor);
        mat.SetFloat("_Metallic", 0.2f);
        mat.SetFloat("_Smoothness", 0.6f);
        renderer.sharedMaterial = mat;
    }
}
