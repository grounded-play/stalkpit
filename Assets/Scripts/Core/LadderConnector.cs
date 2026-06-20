using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public sealed class LadderConnector : MonoBehaviour, IInteractable
{
    [SerializeField] bool  _goesUp;
    [SerializeField] float _targetY;
    [SerializeField] float _ladderX;
    [SerializeField] float _ladderZ;

    public string InteractHint => _goesUp ? "[ E ] ASCEND" : "[ E ] DESCEND";

    public void Configure(bool goesUp, float targetY, float ladderX, float ladderZ)
    {
        _goesUp  = goesUp;
        _targetY = targetY;
        _ladderX = ladderX;
        _ladderZ = ladderZ;
    }

    public void Interact(GameObject instigator)
    {
        var fps = FindAnyObjectByType<FPSController>();
        if (fps == null) return;

        var cc = fps.GetComponent<CharacterController>();
        if (cc == null) return;

        // Disable CC while repositioning — CC rejects Transform.position changes while active
        cc.enabled = false;
        fps.transform.position = new Vector3(_ladderX, _targetY, _ladderZ);
        cc.enabled = true;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayUIBoot();
    }
}
