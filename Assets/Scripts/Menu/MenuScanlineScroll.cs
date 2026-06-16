using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RawImage))]
public class MenuScanlineScroll : MonoBehaviour
{
    [SerializeField] float speed = 0.06f;

    RawImage raw;

    void Awake() => raw = GetComponent<RawImage>();

    void Update()
    {
        var r = raw.uvRect;
        r.y      -= speed * Time.deltaTime;
        raw.uvRect = r;
    }
}
