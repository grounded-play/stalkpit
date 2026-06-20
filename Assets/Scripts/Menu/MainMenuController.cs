using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Unity.Cinemachine;

public class MainMenuController : MonoBehaviour
{
    [Header("Scenes")]
    [SerializeField] string gameSceneName = "SampleScene";

    [Header("Panels")]
    [SerializeField] GameObject mainPanel;
    [SerializeField] GameObject settingsPanel;
    [SerializeField] GameObject briefingPanel;

    [Header("Cinemachine Cameras")]
    [SerializeField] CinemachineCamera vcamMain;
    [SerializeField] CinemachineCamera vcamLeft;
    [SerializeField] CinemachineCamera vcamRight;

    IEnumerator Start()
    {
        // Wait for HybridInitializationManager to finish mode detection, then own cursor state.
        yield return new WaitForSeconds(0.3f);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible   = true;

        FocusCamera(vcamMain);
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
            OnPlay();

        if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame)
            FocusCamera(vcamLeft);
        else if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)
            FocusCamera(vcamRight);
        else if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame)
            FocusCamera(vcamMain);

        if (kb.escapeKey.wasPressedThisFrame)
        {
            if (settingsPanel != null && settingsPanel.activeSelf)
                OnBack();
            else if (vcamLeft != null && vcamLeft.Priority > 10 || vcamRight != null && vcamRight.Priority > 10)
                FocusCamera(vcamMain);
            else
                OnQuit();
        }
    }

    void FocusCamera(CinemachineCamera target)
    {
        if (target == null) return;
        if (vcamMain != null) vcamMain.Priority = (target == vcamMain) ? 20 : 10;
        if (vcamLeft != null) vcamLeft.Priority = (target == vcamLeft) ? 20 : 10;
        if (vcamRight != null) vcamRight.Priority = (target == vcamRight) ? 20 : 10;
    }

    public void OnPlay()
    {
        if (briefingPanel != null)
        {
            if (MissionManager.Instance != null)
                MissionManager.Instance.AssignMission();

            if (mainPanel) mainPanel.SetActive(false);
            briefingPanel.SetActive(true);
            return;
        }

        LaunchGame();
    }

    public void LaunchGame()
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

    public void OnSettings()
    {
        if (mainPanel)    mainPanel.SetActive(false);
        if (settingsPanel) settingsPanel.SetActive(true);
    }

    public void OnBack()
    {
        if (settingsPanel != null && settingsPanel.activeSelf)
        {
            settingsPanel.SetActive(false);
            if (mainPanel) mainPanel.SetActive(true);
            return;
        }
        if (briefingPanel != null && briefingPanel.activeSelf)
        {
            OnBriefingBack();
            return;
        }
        if (mainPanel) mainPanel.SetActive(true);
    }

    public void OnBriefingBack()
    {
        if (briefingPanel) briefingPanel.SetActive(false);
        if (mainPanel)    mainPanel.SetActive(true);
    }

    public void OnQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
