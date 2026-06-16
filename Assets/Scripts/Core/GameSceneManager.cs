using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class GameSceneManager : MonoBehaviour
{
    public static GameSceneManager Instance { get; private set; }

    [Header("Map Settings")]
    [SerializeField] MapGenerator mapGenerator;
    [SerializeField] Transform playerRigRoot;

    [Header("Terminal & Pickups")]
    [SerializeField] GameObject terminalPrefab;
    [SerializeField] GameObject o2PickupPrefab;
    [SerializeField] GameObject healthPickupPrefab;
    [SerializeField] GameObject scrapPickupPrefab;

    private int _scrapCount = 0;
    public int ScrapCount => _scrapCount;

    public event Action<int> OnScrapChanged;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        // Generate seeded map
        if (mapGenerator != null)
        {
            int seed = UnityEngine.Random.Range(1000, 9999);
            mapGenerator.Generate(seed, playerRigRoot);

            // Move player rig to start position
            if (playerRigRoot != null)
            {
                playerRigRoot.position = mapGenerator.GetStartRoomPosition();
            }

            SpawnLevelEntities();
        }

        if (SurvivalSystem.Instance != null)
        {
            SurvivalSystem.Instance.OnDeath += HandlePlayerDeath;
        }
    }

    void OnDestroy()
    {
        if (SurvivalSystem.Instance != null)
        {
            SurvivalSystem.Instance.OnDeath -= HandlePlayerDeath;
        }
    }

    void SpawnLevelEntities()
    {
        if (mapGenerator == null) return;

        // Spawn end terminal at end room position
        if (terminalPrefab != null)
        {
            Vector3 endPos = mapGenerator.GetEndRoomPosition() + Vector3.up * 0.5f;
            Instantiate(terminalPrefab, endPos, Quaternion.identity, transform);
        }

        // Spawn O2/Health/Scrap pickups randomly in rooms
        // Grid size is 9x9
        for (int x = 0; x < 9; x++)
        {
            for (int z = 0; z < 9; z++)
            {
                // Skip start and end rooms
                if ((x == 0 && z == 0) || (x == 8 && z == 8)) continue;

                // 25% chance to spawn an O2 pickup
                if (UnityEngine.Random.value < 0.25f && o2PickupPrefab != null)
                {
                    Vector3 pos = new Vector3(x * 3f + UnityEngine.Random.Range(-0.8f, 0.8f), 0.5f, z * 3f + UnityEngine.Random.Range(-0.8f, 0.8f));
                    Instantiate(o2PickupPrefab, pos, Quaternion.identity, transform);
                }

                // 15% chance to spawn scrap
                if (UnityEngine.Random.value < 0.15f && scrapPickupPrefab != null)
                {
                    Vector3 pos = new Vector3(x * 3f + UnityEngine.Random.Range(-0.8f, 0.8f), 0.4f, z * 3f + UnityEngine.Random.Range(-0.8f, 0.8f));
                    Instantiate(scrapPickupPrefab, pos, Quaternion.identity, transform);
                }
            }
        }
    }

    public void AddScrap(int amount)
    {
        _scrapCount = Mathf.Max(0, _scrapCount + amount);
        OnScrapChanged?.Invoke(_scrapCount);
    }

    public void Extract()
    {
        StartCoroutine(ExtractRoutine());
    }

    private IEnumerator ExtractRoutine()
    {
        yield return new WaitForSeconds(0.5f);
        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.TransitionTo("MainMenu");
        }
        else
        {
            SceneManager.LoadScene("MainMenu");
        }
    }

    void HandlePlayerDeath()
    {
        StartCoroutine(DeathRoutine());
    }

    private IEnumerator DeathRoutine()
    {
        Debug.Log("Player Died. Loading Main Menu...");
        
        // Wait for screen to fade out
        if (VRFadeController.Instance != null)
        {
            yield return StartCoroutine(VRFadeController.Instance.FadeToBlack(1.5f));
        }
        else
        {
            yield return new WaitForSeconds(1.5f);
        }

        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.TransitionTo("MainMenu");
        }
        else
        {
            SceneManager.LoadScene("MainMenu");
        }
    }
}
