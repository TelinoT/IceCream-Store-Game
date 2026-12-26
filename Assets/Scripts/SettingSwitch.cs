using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// An on/off switch in the settings. The knob slides over and the track changes its color.
public class SettingSwitch : MonoBehaviour
{
    public Button button;
    public Image track;
    public RectTransform knob;
    public Color onColor = Color.green, offColor = Color.gray;
    public float slideTime = 0.16f;

    private bool isOn;
    private float knobX;

    public void Setup(bool startsOn, Action<bool> onChange)
    {
        knobX = Mathf.Abs(knob.anchoredPosition.x);
        isOn = startsOn;
        Show(isOn ? 1f : 0f);
        button.onClick.AddListener(() =>
        {
            isOn = !isOn;
            onChange(isOn);
            AudioManager.Instance.Play("ButtonPop", isOn ? 1.1f : 0.9f);
            Haptics.Light();
            StopAllCoroutines();
            StartCoroutine(Slide());
        });
    }

    // In case the menu gets closed while the knob is still moving
    private void OnDisable()
    {
        if (knobX > 0f) Show(isOn ? 1f : 0f);
    }

    private IEnumerator Slide()
    {
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / slideTime)
        {
            float ease = 1f - Mathf.Pow(1f - t, 3f);
            Show(isOn ? ease : 1f - ease);
            yield return null;
        }
        Show(isOn ? 1f : 0f);
    }

    private void Show(float amount)
    {
        knob.anchoredPosition = new Vector2(Mathf.Lerp(-knobX, knobX, amount), knob.anchoredPosition.y);
        track.color = Color.Lerp(offColor, onColor, amount);
    }
}
