using UnityEngine;
using UnityEngine.UI;

public class MenuGlowPulse : MonoBehaviour
{
    [SerializeField] Image target;
    [SerializeField] Color colorA = new Color(0.00f, 1.00f, 0.53f, 0.03f);
    [SerializeField] Color colorB = new Color(0.00f, 1.00f, 0.53f, 0.18f);
    [SerializeField] float speed  = 0.85f;
    [SerializeField] float phase  = 0f;

    void Awake()
    {
        if (target == null) target = GetComponent<Image>();
    }

    void Update()
    {
        if (!target) return;
        float t = (Mathf.Sin(Time.time * speed + phase) + 1f) * 0.5f;
        target.color = Color.Lerp(colorA, colorB, t);
    }
}
