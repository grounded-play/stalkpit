using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Drives the mission briefing panel shown between main menu and game launch.
/// Reads the current mission from MissionManager and lets the player confirm launch.
/// </summary>
public sealed class MissionBriefingUI : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI missionTypeText;
    [SerializeField] TextMeshProUGUI objectiveText;
    [SerializeField] TextMeshProUGUI suggestedCrewText;
    [SerializeField] TextMeshProUGUI runCountText;
    [SerializeField] string gameSceneName = "SampleScene";

    void OnEnable() => Refresh();

    void Refresh()
    {
        var mgr = MissionManager.Instance;
        if (mgr == null) return;

        var m = mgr.CurrentMission;

        if (missionTypeText   != null) missionTypeText.text   = $"// MISSION TYPE: {m.type}";
        if (objectiveText     != null) objectiveText.text     = $"OBJECTIVE\n{m.objectiveDescription}";
        if (suggestedCrewText != null) suggestedCrewText.text = $"SUGGESTED CREW\n{m.suggestedCrew}";
        if (runCountText      != null) runCountText.text      = $"RUN #{mgr.RunCount + 1}";
    }

    public void OnLaunch()
    {
        if (TransitionManager.Instance != null)
            TransitionManager.Instance.TransitionToScene(gameSceneName);
        else
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.StopMenuTheme(0.6f);
            SceneManager.LoadScene(gameSceneName);
        }
    }

    public void OnBack()
    {
        gameObject.SetActive(false);
        // MainMenuController shows mainPanel again via its own OnBack path;
        // the briefing panel deactivating is the signal it needs.
        var ctrl = Object.FindFirstObjectByType<MainMenuController>();
        if (ctrl != null) ctrl.OnBriefingBack();
    }
}
