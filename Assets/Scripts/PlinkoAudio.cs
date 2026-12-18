using System.Collections.Generic;
using UnityEngine;

public sealed class PlinkoAudio : MonoBehaviour
{
    [SerializeField] AudioSource voice;
    [SerializeField] PlinkoBoard board;
    [SerializeField] KittenSpawner spawner;
    readonly List<AudioSource> voices = new List<AudioSource>();

    void Awake() => voices.Add(voice);
    readonly Dictionary<int, AudioClip> notes = new Dictionary<int, AudioClip>();
    static readonly int[] scale = { 0, 2, 4, 5, 7, 9, 11 };
    AudioSource instrument;

    void OnEnable()
    {
        spawner.Meow += Meow;
        spawner.Tone += PlayTone;
        if (!instrument) instrument = gameObject.AddComponent<AudioSource>();
    }

    void OnDisable()
    {
        spawner.Meow -= Meow;
        spawner.Tone -= PlayTone;
    }

    void OnDestroy()
    {
        foreach (var clip in notes.Values) Destroy(clip);
    }

    void PlayTone(int well)
    {
        if (!notes.TryGetValue(well, out var clip))
        {
            int degree = well - 1;
            int midi = 60 + degree / 7 * 12 + scale[degree % 7];
            float hz = 440 * Mathf.Pow(2, (midi - 69) / 12f);
            const int rate = 48000;
            var samples = new float[rate / 2];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / rate;
                samples[i] = .35f * Mathf.Min(1, t * 200) * Mathf.Exp(-10 * t) *
                    Mathf.Sin(2 * Mathf.PI * hz * t) * (1 - 2 * t);
            }
            clip = AudioClip.Create(((Pitch)well).ToString(), samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            notes.Add(well, clip);
        }
        instrument.PlayOneShot(clip);
    }

    void Meow(int number)
    {
        var source = voices.Find(item => !item.isPlaying);
        if (!source)
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.clip = voice.clip;
            source.volume = voice.volume;
            voices.Add(source);
        }
        source.pitch = Mathf.Lerp(.80f, 1.34f, (number - 1f) / Mathf.Max(1, board.WellCount - 1));
        source.Play();
    }
}
