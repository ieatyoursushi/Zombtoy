using UnityEngine;
using UnityEngine.UI;

// Adapter for legacy sliders. Gameplay scenes have no slider and must never
// overwrite the mix owned by MusicManager when a scene starts or updates.
public class SFXManager : MonoBehaviour
{
    public Slider VolumeSlider;

    void OnEnable()
    {
        if (!VolumeSlider) return;
        VolumeSlider.SetValueWithoutNotify(PlayerPrefs.GetFloat("SFXVolume", 1f));
        VolumeSlider.onValueChanged.AddListener(Changed);
    }

    void OnDisable()
    {
        if (VolumeSlider) VolumeSlider.onValueChanged.RemoveListener(Changed);
    }

    void Changed(float value) => MusicManager.Instance?.SetSFXVolume(value);
}
