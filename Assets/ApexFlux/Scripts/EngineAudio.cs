using UnityEngine;

[RequireComponent(typeof(AudioSource), typeof(CarController))]
public class EngineAudio : MonoBehaviour
{
    public float volume = 0.25f;

    CarController car;
    float freq = 50f, amp, smooth;
    double phase;
    int sampleRate;

    void Start()
    {
        car = GetComponent<CarController>();
        sampleRate = AudioSettings.outputSampleRate;
        var src = GetComponent<AudioSource>();
        src.clip = AudioClip.Create("EngineCarrier", sampleRate, 1, sampleRate, false);
        src.loop = true;
        src.spatialBlend = 0f;
        src.Play();
    }

    void Update()
    {
        freq = car.Rpm / 60f * 3f;
        amp = volume * (0.45f + 0.55f * car.AppliedThrottle) * (car.IsBoosting ? 1.3f : 1f);
    }

    void OnAudioFilterRead(float[] data, int channels)
    {
        if (sampleRate == 0) return;
        double inc = freq / sampleRate;
        float a = amp;
        for (int i = 0; i < data.Length; i += channels)
        {
            phase += inc;
            if (phase >= 1d) phase -= 1d;
            float p = (float)phase;
            float s = (2f * p - 1f) * 0.45f + Mathf.Sin(p * 6.2831853f) * 0.55f + Mathf.Sin(p * 12.566371f) * 0.2f;
            smooth += (s - smooth) * 0.35f;
            for (int c = 0; c < channels; c++) data[i + c] = smooth * a;
        }
    }
}
