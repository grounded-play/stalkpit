using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class CockpitStarfield : MonoBehaviour
{
    [Header("Layers")]
    [SerializeField] Transform farLayer;
    [SerializeField] Transform nearLayer;
    [SerializeField] Transform streakLayer;
    [SerializeField] Transform nebulaLayer;
    [SerializeField] Transform planetLayer;
    [SerializeField] Transform planetBody;
    [SerializeField] Transform galaxyLayer;

    [Header("Motion")]
    [SerializeField] float farYawSpeed = 0.18f;
    [SerializeField] float nearYawSpeed = 0.72f;
    [SerializeField] float streakYawSpeed = 1.15f;
    [SerializeField] float nebulaRollSpeed = 0.06f;
    [SerializeField] float streakPulseSpeed = 1.45f;
    [SerializeField] float streakPulseAmount = 0.18f;
    [SerializeField] float planetYawSpeed = 0.025f;
    [SerializeField] float planetSelfYawSpeed = 0.9f;
    [SerializeField] float galaxyYawSpeed = 0.02f;

    readonly List<Transform> streaks = new List<Transform>(64);
    readonly List<Vector3> streakBaseScales = new List<Vector3>(64);

    Transform planetSphere;

    void Awake()
    {
        CacheStreaks();
        FindPlanetSphere();
    }

    void OnEnable()
    {
        CacheStreaks();
        FindPlanetSphere();
    }

    void FindPlanetSphere()
    {
        if (planetLayer != null)
        {
            planetSphere = planetLayer.Find("BiopunkPlanetSphere");
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;

        if (farLayer != null)
            farLayer.Rotate(Vector3.up, farYawSpeed * dt, Space.World);

        if (nearLayer != null)
            nearLayer.Rotate(new Vector3(0.15f, 1f, 0.06f), nearYawSpeed * dt, Space.World);

        if (streakLayer != null)
            streakLayer.Rotate(new Vector3(0.04f, 1f, 0.12f), streakYawSpeed * dt, Space.World);

        if (nebulaLayer != null)
            nebulaLayer.Rotate(Vector3.forward, nebulaRollSpeed * dt, Space.Self);

        if (planetLayer != null)
            planetLayer.Rotate(Vector3.up, planetYawSpeed * dt, Space.World);

        if (planetSphere != null)
            planetSphere.Rotate(Vector3.up, 0.45f * dt, Space.Self);

        if (planetBody != null)
            planetBody.Rotate(Vector3.up, planetSelfYawSpeed * dt, Space.Self);

        if (galaxyLayer != null)
            galaxyLayer.Rotate(Vector3.up, galaxyYawSpeed * dt, Space.World);

        PulseStreaks();
    }

    void CacheStreaks()
    {
        streaks.Clear();
        streakBaseScales.Clear();

        if (streakLayer == null)
            return;

        for (int i = 0; i < streakLayer.childCount; i++)
        {
            var child = streakLayer.GetChild(i);
            streaks.Add(child);
            streakBaseScales.Add(child.localScale);
        }
    }

    void PulseStreaks()
    {
        if (streakLayer == null)
            return;

        if (streaks.Count != streakLayer.childCount)
            CacheStreaks();

        float pulse = 1f + Mathf.Sin(Time.time * streakPulseSpeed) * streakPulseAmount;
        for (int i = 0; i < streaks.Count; i++)
        {
            var streak = streaks[i];
            if (streak == null)
                continue;

            var baseScale = streakBaseScales[i];
            streak.localScale = new Vector3(baseScale.x, baseScale.y * pulse, baseScale.z);
        }
    }
}
