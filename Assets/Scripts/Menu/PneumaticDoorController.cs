using System.Collections;
using UnityEngine;

public sealed class PneumaticDoorController : MonoBehaviour
{
    [Header("Door Panels")]
    [SerializeField] Transform leftDoorPanel;
    [SerializeField] Transform rightDoorPanel;
    [SerializeField] float slideDistance = 1.2f;
    [SerializeField] float actionSpeed = 3.0f;

    [Header("Atmospheric Lights")]
    [SerializeField] Light warningLight;
    [SerializeField] Color closedColor = new Color(0.00f, 1.00f, 0.53f); // Neon Green
    [SerializeField] Color loadingColor = new Color(1.00f, 0.55f, 0.05f); // Amber Warning
    [SerializeField] float pulseSpeed = 4.0f;

    private Vector3 _leftStartPos;
    private Vector3 _rightStartPos;
    private Vector3 _leftClosedPos;
    private Vector3 _rightClosedPos;

    private float _targetOpenRatio = 1.0f; // 1 = fully open, 0 = fully closed
    private float _currentOpenRatio = 1.0f;
    private bool _isLoading = false;

    void Awake()
    {
        if (leftDoorPanel != null)
        {
            _leftStartPos = leftDoorPanel.localPosition;
            _leftClosedPos = _leftStartPos + Vector3.right * slideDistance;
        }
        if (rightDoorPanel != null)
        {
            _rightStartPos = rightDoorPanel.localPosition;
            _rightClosedPos = _rightStartPos + Vector3.left * slideDistance;
        }

        if (warningLight != null)
        {
            warningLight.color = closedColor;
            warningLight.intensity = 0f;
        }
    }

    void Update()
    {
        _currentOpenRatio = Mathf.MoveTowards(_currentOpenRatio, _targetOpenRatio, Time.deltaTime * actionSpeed);

        if (leftDoorPanel != null)
        {
            leftDoorPanel.localPosition = Vector3.Lerp(_leftClosedPos, _leftStartPos, _currentOpenRatio);
        }
        if (rightDoorPanel != null)
        {
            rightDoorPanel.localPosition = Vector3.Lerp(_rightClosedPos, _rightStartPos, _currentOpenRatio);
        }

        if (warningLight != null)
        {
            if (_currentOpenRatio > 0.99f)
            {
                warningLight.intensity = Mathf.MoveTowards(warningLight.intensity, 0f, Time.deltaTime * 5f);
            }
            else
            {
                float baseIntensity = _isLoading ? 2.5f : 1.5f;
                Color targetColor = _isLoading ? loadingColor : closedColor;
                warningLight.color = Color.Lerp(warningLight.color, targetColor, Time.deltaTime * 5f);
                warningLight.intensity = baseIntensity * (0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed));
            }
        }
    }

    public void CloseDoors()
    {
        _targetOpenRatio = 0.0f;
        _isLoading = false;
    }

    public void OpenDoors()
    {
        _targetOpenRatio = 1.0f;
        _isLoading = false;
    }

    public void SetLoading(bool loading)
    {
        _isLoading = loading;
    }

    public bool IsTransitionComplete()
    {
        return Mathf.Abs(_currentOpenRatio - _targetOpenRatio) < 0.01f;
    }
}
