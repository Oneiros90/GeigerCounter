using System.Globalization;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class GeigerController : MonoBehaviour
{
    [SerializeField]
    private InputActionReference _pointerXAction;

    [SerializeField]
    private UnityEvent<float> _onChangeNormalized;

    [SerializeField]
    private UnityEvent<string> _onLabelChange;

    [SerializeField]
    private Vector2 _range = new(0, 100);

    [SerializeField]
    private string _labelFormat = "{0:F3}";
    
    [SerializeField]
    private AnimationCurve _labelCurve = AnimationCurve.Linear(0, 0, 1, 1);

    private void OnEnable()
    {
        _pointerXAction.action.Enable();
        _pointerXAction.action.performed += OnPointerXPerformed;
    }

    private void OnPointerXPerformed(InputAction.CallbackContext obj)
    {
        var pointerXValue = obj.ReadValue<float>();
        var normalized = Mathf.Clamp(pointerXValue / Screen.width, 0, 1);
        _onChangeNormalized.Invoke(normalized);
        _onLabelChange.Invoke(string.Format(CultureInfo.InvariantCulture, _labelFormat, Mathf.Lerp(_range.x, _range.y, _labelCurve.Evaluate(normalized))));
    }
}