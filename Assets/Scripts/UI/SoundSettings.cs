using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

// Volumes de música e efeitos, salvos em PlayerPrefs entre sessões.
// O mínimo do slider é 0,0001 (-80 dB): Log10(0) é infinito negativo.
public class SoundSettings : MonoBehaviour
{
    public AudioMixer audioMixer;
    public Slider musicSlider;
    public Slider sfxSlider;

    const string MusicKey = "MusicVolume";
    const string SfxKey = "SFXVolume";
    const float MinVolume = 0.0001f;

    void OnEnable()
    {
        // Sincroniza com o valor salvo (há uma cópia destes sliders no menu de pausa)
        if (musicSlider != null) { musicSlider.minValue = MinVolume; musicSlider.SetValueWithoutNotify(PlayerPrefs.GetFloat(MusicKey, 1f)); }
        if (sfxSlider != null) { sfxSlider.minValue = MinVolume; sfxSlider.SetValueWithoutNotify(PlayerPrefs.GetFloat(SfxKey, 1f)); }
    }

    public void OnMusicVolumeChange() => SetVolume(MusicKey, musicSlider.value);
    public void OnSFXVolumeChange() => SetVolume(SfxKey, sfxSlider.value);

    void SetVolume(string key, float linear)
    {
        linear = Mathf.Clamp(linear, MinVolume, 1f);
        PlayerPrefs.SetFloat(key, linear);
        if (audioMixer != null) audioMixer.SetFloat(key, ToDecibels(linear));
    }

    public static float ToDecibels(float linear) => Mathf.Log10(Mathf.Clamp(linear, MinVolume, 1f)) * 20f;

    // Aplica os volumes salvos no início do jogo (os painéis de configuração começam desligados).
    public static void ApplySaved(AudioMixer mixer)
    {
        if (mixer == null) return;
        mixer.SetFloat(MusicKey, ToDecibels(PlayerPrefs.GetFloat(MusicKey, 1f)));
        mixer.SetFloat(SfxKey, ToDecibels(PlayerPrefs.GetFloat(SfxKey, 1f)));
    }

    void OnDisable() => PlayerPrefs.Save();
}
