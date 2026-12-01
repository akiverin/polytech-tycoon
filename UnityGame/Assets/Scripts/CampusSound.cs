using System.Collections.Generic;
using UnityEngine;

public sealed class CampusSound : MonoBehaviour
{
    static CampusSound instance;
    static bool indoors;
    AudioSource music, effects;
    readonly AudioClip[] tracks = new AudioClip[2];
    readonly Dictionary<string, AudioClip> cues = new();
    int current = -1;
    bool started;
    float gain;

    void Awake()
    {
        instance = this;
        music = gameObject.AddComponent<AudioSource>();
        effects = gameObject.AddComponent<AudioSource>();
        music.playOnAwake = effects.playOnAwake = false;
        music.loop = true;
        tracks[0] = Resources.Load<AudioClip>("Sound/peaceful-ville");
        tracks[1] = Resources.Load<AudioClip>("Sound/forget-me-not");
        foreach (var cue in new[]{"tap","bell","elevator","buy","door","upgrade"})
            cues[cue] = Resources.Load<AudioClip>("Sound/" + cue);
    }

    public static void SetLocation(bool inside) => indoors = inside;

    public static void Play(string cue)
    {
        if (!instance || !instance.cues.TryGetValue(cue, out var clip) || !clip) return;
        instance.started = true;
        instance.effects.volume = CampusOptions.Master * CampusOptions.Effects;
        instance.effects.PlayOneShot(clip);
    }

    void Update()
    {
        if (!started) started = Input.anyKeyDown || Input.touchCount > 0;
        if (!started) return;
        int choice = CampusOptions.Playlist == 0 ? (indoors ? 1 : 0) : CampusOptions.Playlist - 1;
        float volume = CampusOptions.Master * CampusOptions.Music;
        gain = Mathf.MoveTowards(gain, choice == current ? volume : 0, Time.unscaledDeltaTime * .95f);
        music.volume = gain;
        if (current != choice && gain <= 0)
        {
            current = choice;
            music.clip = tracks[choice];
            if (music.clip) music.Play();
        }
        effects.volume = CampusOptions.Master * CampusOptions.Effects;
    }
}
