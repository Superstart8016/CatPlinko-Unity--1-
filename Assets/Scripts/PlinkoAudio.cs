using System.Collections.Generic;
using UnityEngine;

public sealed class PlinkoAudio : MonoBehaviour
{
    [SerializeField] AudioSource voice;
    [SerializeField] PlinkoBoard board;
    [SerializeField] KittenSpawner spawner;
    readonly List<AudioSource> voices = new List<AudioSource>();

    void Awake() => voices.Add(voice);
    void OnEnable() => spawner.Landed += Meow;
    void OnDisable() => spawner.Landed -= Meow;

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
