using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-4900)]
public sealed class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance { get; private set; }

    public bool IsTransitioning { get; private set; }

    public event System.Action<float> OnLoadProgress;

    [SerializeField] LoadingScreenController loadingScreen;
    [SerializeField] string loadingLabel = "LOADING";

    const float DoorCloseWait   = 1.2f;
    const float FadeOutDuration = 0.6f;
    const float FadeInDuration  = 0.8f;

    static HangarDoor _pendingEntryDoor;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnLoadProgress += HandleLoadProgress;
    }

    void OnDestroy()
    {
        OnLoadProgress -= HandleLoadProgress;
        SceneManager.sceneLoaded -= OnSceneLoaded;

        if (Instance == this)
            Instance = null;
    }

    void HandleLoadProgress(float t)
    {
        if (loadingScreen == null) return;
        loadingScreen.UpdateProgress(t);
    }

    public static void Register(HangarDoor door, bool isEntry)
    {
        if (isEntry)
            _pendingEntryDoor = door;
    }

    public void TransitionTo(string sceneName)
    {
        if (IsTransitioning) return;
        StartCoroutine(RunTransition(sceneName, null, 0f));
    }

    public void TransitionTo(string sceneName, float preFadeDelay)
    {
        if (IsTransitioning) return;
        StartCoroutine(RunTransition(sceneName, null, preFadeDelay));
    }

    public void TransitionTo(string sceneName, HangarDoor exitDoor)
    {
        if (IsTransitioning) return;
        StartCoroutine(RunTransition(sceneName, exitDoor, 0f));
    }

    IEnumerator RunTransition(string sceneName, HangarDoor exitDoor, float preFadeDelay)
    {
        IsTransitioning     = true;
        _pendingEntryDoor   = null;

        VRFadeController fader = VRFadeController.Instance;

        if (exitDoor != null)
        {
            exitDoor.Close();
            yield return new WaitForSeconds(DoorCloseWait);
        }

        if (preFadeDelay > 0f)
            yield return new WaitForSeconds(preFadeDelay);

        if (fader != null)
            yield return StartCoroutine(fader.FadeToBlack(FadeOutDuration));
        else
            yield return new WaitForSeconds(FadeOutDuration);

        if (loadingScreen != null)
            loadingScreen.Show(loadingLabel);

        yield return StartCoroutine(LoadSceneAsync(sceneName));

        if (loadingScreen != null)
            loadingScreen.Hide();

        if (fader != null)
            yield return StartCoroutine(fader.FadeFromBlack(FadeInDuration));

        if (_pendingEntryDoor != null)
        {
            _pendingEntryDoor.Open();
            _pendingEntryDoor = null;
        }

        IsTransitioning = false;
    }

    IEnumerator LoadSceneAsync(string sceneName)
    {
        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        if (op == null)
        {
            Debug.LogError($"[SceneTransitionManager] LoadSceneAsync returned null for scene '{sceneName}'. Check Build Settings.", this);
            yield break;
        }

        op.allowSceneActivation = false;

        while (op.progress < 0.9f)
        {
            float t = Mathf.Clamp01(op.progress / 0.9f);
            OnLoadProgress?.Invoke(t * 0.9f);
            yield return null;
        }

        OnLoadProgress?.Invoke(0.95f);
        yield return null;

        op.allowSceneActivation = true;

        while (!op.isDone)
        {
            OnLoadProgress?.Invoke(Mathf.Clamp01(op.progress));
            yield return null;
        }

        OnLoadProgress?.Invoke(1f);
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
    }
}
