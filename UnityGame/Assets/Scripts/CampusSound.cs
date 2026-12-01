using System.Collections.Generic;
using UnityEngine;

public sealed class CampusSound : MonoBehaviour
{
    static CampusSound instance;
    static bool indoors;
    AudioSource music, effects;
    static readonly string[] files={"peaceful-ville","forget-me-not","carefree","bossa-antigua","local-forecast"};
    public static readonly string[] Titles={"Радио кампуса","Peacefull Ville","Forget Me Not","Carefree","Bossa Antigua","Local Forecast — Elevator"};
    int radio;
    bool previousIndoors;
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
        music.loop = false;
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
        bool automatic=CampusOptions.Playlist==0;
        if(indoors!=previousIndoors){radio=indoors?1:0;previousIndoors=indoors;}
        else if(automatic && current>=0 && current==radio && music.clip && !music.isPlaying && gain>0)
            radio=(radio+1)%files.Length;
        int choice=automatic?radio:CampusOptions.Playlist-1;
        music.loop=!automatic;
        float volume = CampusOptions.Master * CampusOptions.Music;
        gain = Mathf.MoveTowards(gain, choice == current ? volume : 0, Time.unscaledDeltaTime * .95f);
        music.volume = gain;
        if (current != choice && gain <= 0)
        {
            current = choice;
            var old=music.clip;
            music.Stop();music.clip=null;
            if(old)Resources.UnloadAsset(old);
            music.clip=Resources.Load<AudioClip>("Sound/"+files[choice]);
            if (music.clip) music.Play();
        }
        effects.volume = CampusOptions.Master * CampusOptions.Effects;
    }
}
