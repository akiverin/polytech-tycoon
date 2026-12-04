using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

public sealed class CampusSound : MonoBehaviour
{
    static CampusSound instance;
    static bool indoors;
    static CampusRadioState radio;
    AudioSource music, effects;
    readonly Dictionary<string, AudioClip> cues=new();
    string loadedTrack;
    UnityWebRequest download;
    bool started, sourcePaused, heardTrack, loadFailed;
    float elapsed, gain;

    internal static CampusRadioState Radio=>radio??=CampusRadioState.Load();
    internal static string TrackTitle=>CampusRadioLibrary.Get(SelectedTrack).Title;
    internal static bool Loading=>instance && instance.download!=null;
    internal static bool Failed=>instance && instance.loadFailed;
    internal static string SelectedTrack=>string.IsNullOrEmpty(Radio.track)
        ? CampusRadioLibrary.Tracks[indoors?1:0].Id:Radio.track;
    internal static float Position=>instance && instance.loadedTrack==SelectedTrack?instance.elapsed:0;
    internal static float Duration=>instance && instance.loadedTrack==SelectedTrack && instance.music.clip
        ?instance.music.clip.length:0;

    void Awake()
    {
        instance=this;
        music=gameObject.AddComponent<AudioSource>();
        effects=gameObject.AddComponent<AudioSource>();
        music.playOnAwake=effects.playOnAwake=false;
        foreach(var cue in new[]{"tap","bell","elevator","buy","door","upgrade","thunder"})
            cues[cue]=Resources.Load<AudioClip>("Sound/"+cue);
    }

    public static void SetLocation(bool inside)=>indoors=inside;

    public static void Play(string cue,float gain=1)
    {
        if(CampusSession.AudioSuspended || !instance || !instance.cues.TryGetValue(cue,out var clip) || !clip)return;
        instance.effects.volume=CampusOptions.Master*CampusOptions.Effects;
        instance.effects.PlayOneShot(clip,gain);
    }

    internal static void PauseOrResume()
    {
        if(Failed)
        {
            PlayMusic(Radio.ActiveList,Radio.track);
            return;
        }
        Radio.paused=!Radio.paused;
        Radio.Save();
        if(instance)instance.started=true;
    }

    internal static void Skip(int direction)
    {
        if(string.IsNullOrEmpty(Radio.track))Radio.track=SelectedTrack;
        string before=Radio.track;
        Radio.Advance(direction);
        if(instance)
        {
            instance.started=true;
            if(Radio.track==before)Seek(0);
        }
    }

    internal static bool PlayMusic(CampusRadioList list, string track=null)
    {
        if(!Radio.Play(list,track))return false;
        if(instance)
        {
            instance.started=true;
            if(instance.loadFailed)instance.loadedTrack=null;
        }
        return true;
    }

    internal static void Seek(float seconds)
    {
        if(!instance || Duration<=0)return;
        instance.elapsed=Mathf.Clamp(seconds,0,Mathf.Max(0,Duration-.25f));
        instance.music.time=instance.elapsed;
    }

    internal static void SuspendForFocus()
    {
        if(!instance)return;
        instance.PauseSource();
        instance.effects.Stop();
    }

    void PauseSource()
    {
        if(!music.clip || sourcePaused)return;
        if(music.isPlaying){
            elapsed=music.time;
            heardTrack=true;
        }
        music.Pause();
        sourcePaused=true;
    }

    void Update()
    {
        if(CampusSession.AudioSuspended)return;
        effects.volume=CampusOptions.Master*CampusOptions.Effects;
        if(!started)started=Input.anyKeyDown || Input.GetMouseButtonDown(0) || Input.touchCount>0;
        if(!started)return;
        if(string.IsNullOrEmpty(Radio.track))Radio.track=SelectedTrack;
        if(loadedTrack!=Radio.track)LoadTrack();
        if(download!=null && download.isDone)CompleteDownload();
        if(!music.clip)return;
        music.loop=Radio.RepeatsOne;
        if(Radio.paused)
        {
            PauseSource();
            return;
        }
        if(sourcePaused)
        {
            sourcePaused=false;
            if(heardTrack)music.UnPause();
            if(!music.isPlaying){
                music.time=Mathf.Clamp(elapsed,0,Mathf.Max(0,music.clip.length-.05f));
                music.Play();
            }
            return;
        }
        if(music.isPlaying)
        {
            heardTrack=true;
            elapsed=music.time;
        }
        else if(heardTrack && !music.loop)
        {
            Radio.Advance(1);
            LoadTrack();
        }
        gain=Mathf.MoveTowards(gain,CampusOptions.Master*CampusOptions.Music*(CampusSession.Running?1f:.52f),Time.unscaledDeltaTime*1.65f);
        music.volume=gain;
    }

    void LoadTrack()
    {
        AbortDownload();
        var old=music.clip;
        music.Stop();
        music.clip=null;
        if(old)
        {
            if(CampusRadioLibrary.Get(loadedTrack).OnDemand)Destroy(old);
            else Resources.UnloadAsset(old);
        }
        loadedTrack=Radio.track;
        loadFailed=false;
        elapsed=gain=music.volume=0;
        heardTrack=false;
        var track=CampusRadioLibrary.Get(loadedTrack);
        if(!track.OnDemand)
        {
            ApplyClip(Resources.Load<AudioClip>("Sound/"+loadedTrack));
            return;
        }
        string path=Application.streamingAssetsPath+"/Sound/"+loadedTrack+".mp3";
#if UNITY_WEBGL && !UNITY_EDITOR
        path=new Uri(new Uri(Application.absoluteURL),path).AbsoluteUri;
#else
        if(!path.Contains("://"))path=new Uri(path).AbsoluteUri;
#endif
        download=UnityWebRequestMultimedia.GetAudioClip(path,AudioType.MPEG);
        download.timeout=20;
        download.SendWebRequest();
    }

    void CompleteDownload()
    {
        var clip=download.result==UnityWebRequest.Result.Success?DownloadHandlerAudioClip.GetContent(download):null;
        download.Dispose();
        download=null;
        ApplyClip(clip);
    }

    void ApplyClip(AudioClip clip)
    {
        loadFailed=!clip;
        music.clip=clip;
        sourcePaused=Radio.paused;
        music.loop=Radio.RepeatsOne;
        if(clip && !sourcePaused)music.Play();
    }

    void AbortDownload()
    {
        if(download==null)return;
        if(!download.isDone)download.Abort();
        download.Dispose();
        download=null;
    }

    void OnDestroy()
    {
        AbortDownload();
        if(instance==this)instance=null;
    }
}
