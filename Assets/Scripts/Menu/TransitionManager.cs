using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class TransitionManager : MonoBehaviour
{
    public static TransitionManager Instance { get; private set; }

    [Header("Transition Components")]
    [SerializeField] PneumaticDoorController doorController;

    private bool _inTransition = false;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void TransitionToScene(string sceneName)
    {
        if (_inTransition) return;
        StartCoroutine(TransitionRoutine(sceneName));
    }

    private IEnumerator TransitionRoutine(string sceneName)
    {
        _inTransition = true;

        if (AudioManager.Instance != null)
            AudioManager.Instance.StopMenuTheme(1.2f);

        if (doorController != null)
        {
            doorController.CloseDoors();
            while (!doorController.IsTransitionComplete())
            {
                yield return null;
            }
            doorController.SetLoading(true);
        }

        // Wait slightly for dramatic effect
        yield return new WaitForSeconds(1.0f);

        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);
        asyncLoad.allowSceneActivation = false;

        while (asyncLoad.progress < 0.9f)
        {
            yield return null;
        }

        // Complete loading
        asyncLoad.allowSceneActivation = true;
        yield return new WaitForSeconds(0.5f);

        if (doorController != null)
        {
            doorController.SetLoading(false);
            doorController.OpenDoors();
            while (!doorController.IsTransitionComplete())
            {
                yield return null;
            }
        }

        _inTransition = false;
    }
}
