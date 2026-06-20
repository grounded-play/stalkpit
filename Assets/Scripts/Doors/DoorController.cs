using System.Collections;
using UnityEngine;

public class DoorController : MonoBehaviour
{
    [SerializeField] HangarDoor door;
    [SerializeField] AtmosphericEffects atmosphere;

    [SerializeField] bool  openOnStart = false;
    [SerializeField] float openDelay   = 1.0f;

    public HangarDoor Door => door;

    void Start()
    {
        if (openOnStart)
            StartCoroutine(DelayedOpen());
    }

    IEnumerator DelayedOpen()
    {
        door.SetInstant(false);
        atmosphere?.SetAmbient(false);
        yield return new WaitForSeconds(openDelay);
        OpenDoor();
    }

    public void OpenDoor()
    {
        atmosphere?.TriggerDoorOpen();
        door.Open();
    }

    public void CloseDoor()
    {
        atmosphere?.TriggerDoorClose();
        door.Close();
    }
}
