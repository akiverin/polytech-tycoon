using System;
using System.Collections.Generic;
using UnityEngine;

internal static class CampusRadioLibrary
{
    internal readonly struct Track
    {
        internal readonly string Id, Title, Artist, License, Source;
        internal readonly bool OnDemand;
        internal Track(string id, string title, string artist, string license, string source, bool onDemand=false)
        {
            Id=id; Title=title; Artist=artist; License=license; Source=source; OnDemand=onDemand;
        }
    }

    const string MacLeod="Kevin MacLeod";
    const string Incompetech="https://incompetech.com/music/royalty-free/index.html?isrc=";
    const string OpenGameArt="https://opengameart.org/content/";
    internal static readonly Track[] Tracks={
        new("peaceful-ville","Peacefull Ville","Bobjt","CC0",OpenGameArt+"peacefull-ville"),
        new("forget-me-not","Forget Me Not","Kistol","CC0",OpenGameArt+"forget-me-not"),
        new("bossa-antigua","Bossa Antigua",MacLeod,"CC BY 4.0",Incompetech+"USUAN1700069"),
        new("coffee-house-bump","Coffee House Bump","OatCog","CC0",OpenGameArt+"coffee-house-bump",true),
        new("lobby-time","Lobby Time",MacLeod,"CC BY 4.0",Incompetech+"USUAN1600054",true),
        new("a-new-town","A New Town","The Cynic Project","CC0",OpenGameArt+"a-new-town-rpg-theme",true),
        new("pamgaea","Pamgaea",MacLeod,"CC BY 4.0",Incompetech+"USUAN1300036",true),
        new("airport-lounge","Airport Lounge",MacLeod,"CC BY 4.0",Incompetech+"USUAN1100806",true),
        new("night-on-the-docks","Night on the Docks — Sax",MacLeod,"CC BY 4.0",Incompetech+"USUAN1100137",true)
,
        new("shop-theme","Buy Something! (Shop Theme)","Cleyton Kauffman","CC0",OpenGameArt+"shop-theme",true),
        new("jazzy-blues","Jazzy Blues","LushoGames","CC0",OpenGameArt+"jazzy-blues",true),
        new("chill-lofi-inspired","Chill lofi inspired","omfgdude","CC0",OpenGameArt+"chill-lofi-inspired",true),
        new("good-morning","Good Morning","Cakeflaps / You’re Perfect Studio","CC0",OpenGameArt+"good-morning",true),
        new("meadow-thoughts","Meadow Thoughts","Écrivain","CC0",OpenGameArt+"meadow-thoughts",true),
        new("another-august","Another August","The Cynic Project (cynicmusic)","CC0",OpenGameArt+"another-august",true),
        new("first-light-particles","First Light Particles","Yoiyami","CC0","https://opengameart.org/node/182244",true),
        new("loop-town","Loop Town","Fupi","CC0",OpenGameArt+"loop-town",true),
        new("bossa-nova","Bossa Nova","Joth","CC0",OpenGameArt+"bossa-nova",true),
        new("hush-hamlet","Hush Hamlet","Zane Little Music","CC0",OpenGameArt+"hush-hamlet",true)
    };

    internal static int IndexOf(string id)
    {
        for(int i=0;i<Tracks.Length;i++)
            if(Tracks[i].Id==id)return i;
        return -1;
    }

    internal static Track Get(string id)
    {
        int index=IndexOf(id);
        return Tracks[index<0?0:index];
    }
}

[Serializable]
internal sealed class CampusRadioList
{
    public string id, name;
    public List<string> tracks=new();
}

[Serializable]
internal sealed class CampusRadioState
{
    const string Key="polytech.options.radio.v1";
    const string LegacyKey="polytech.options.track";
    const string Single="single";
    internal const int ListLimit=20, NameLimit=28;
    public string source="", track="";
    public bool paused;
    public List<CampusRadioList> lists=new();
    internal CampusRadioList ActiveList=>Find(source);
    internal string SourceName=>ActiveList?.name??(source==Single?"Один трек":"Радио кампуса");
    internal bool RepeatsOne=>source==Single || ActiveList?.tracks.Count==1;

    internal static CampusRadioState Load()
    {
        CampusRadioState state=null;
        string saved=PlayerPrefs.GetString(Key);
        if(!string.IsNullOrEmpty(saved))
        {
            try{state=JsonUtility.FromJson<CampusRadioState>(saved);}
            catch(ArgumentException){}
        }
        if(state==null)
        {
            state=new CampusRadioState();
            string legacyTrack=PlayerPrefs.GetString("polytech.options.trackId");
            if(!PlayerPrefs.HasKey("polytech.options.trackId"))
                legacyTrack=PlayerPrefs.GetInt(LegacyKey) switch {1=>"peaceful-ville",2=>"forget-me-not",4=>"bossa-antigua",_=>""};
            if(CampusRadioLibrary.IndexOf(legacyTrack)>=0)
            {
                state.source=Single;
                state.track=legacyTrack;
            }
        }
        state.Normalize();
        return state;
    }

    internal void Save()
    {
        PlayerPrefs.SetString(Key,JsonUtility.ToJson(this));
        CampusPreferences.Save();
    }

    void Normalize()
    {
        lists??=new List<CampusRadioList>();
        var ids=new HashSet<string>();
        lists.RemoveAll(item=>item==null || string.IsNullOrEmpty(item.id) || item.id==Single || !ids.Add(item.id));
        if(lists.Count>ListLimit)lists.RemoveRange(ListLimit,lists.Count-ListLimit);
        foreach(var item in lists)
        {
            item.name=CleanName(item.name);
            if(item.name.Length==0)item.name="Мой плейлист";
            item.tracks??=new List<string>();
            var tracks=new HashSet<string>();
            item.tracks.RemoveAll(id=>CampusRadioLibrary.IndexOf(id)<0 || !tracks.Add(id));
        }
        if(CampusRadioLibrary.IndexOf(track)<0)track="";
        var active=ActiveList;
        if(active!=null && active.tracks.Count>0)
        {
            if(!active.tracks.Contains(track))track=active.tracks[0];
        }
        else if(source!=Single || track.Length==0)source="";
    }

    internal CampusRadioList Find(string id)
    {
        if(string.IsNullOrEmpty(id) || id==Single)return null;
        return lists.Find(item=>item.id==id);
    }

    internal bool Play(CampusRadioList list, string id=null)
    {
        if(list!=null && list.tracks.Count==0)return false;
        source=list?.id??"";
        if(list==null)
        {
            if(CampusRadioLibrary.IndexOf(id)>=0)track=id;
        }
        else if(id!=null && list.tracks.Contains(id))track=id;
        else if(!list.tracks.Contains(track))track=list.tracks[0];
        paused=false;
        Save();
        return true;
    }

    internal void Advance(int direction)
    {
        if(source==Single)return;
        var active=ActiveList;
        if(active==null)
        {
            int count=CampusRadioLibrary.Tracks.Length;
            int index=CampusRadioLibrary.IndexOf(track);
            track=CampusRadioLibrary.Tracks[(Mathf.Max(0,index)+direction+count)%count].Id;
        }
        else
        {
            int count=active.tracks.Count;
            int index=active.tracks.IndexOf(track);
            track=active.tracks[(Mathf.Max(0,index)+direction+count)%count];
        }
        Save();
    }

    internal static string CleanName(string name)
    {
        string clean=(name??"").Replace('\r',' ').Replace('\n',' ').Trim();
        return clean.Length>NameLimit?clean.Substring(0,NameLimit):clean;
    }

    internal CampusRadioList Create(string name)
    {
        if(lists.Count>=ListLimit)return null;
        name=CleanName(name);
        if(name.Length==0)name="Плейлист "+(lists.Count+1);
        var item=new CampusRadioList{id=Guid.NewGuid().ToString("N"),name=name};
        lists.Add(item);
        Save();
        return item;
    }

    internal void Rename(CampusRadioList list, string name)
    {
        name=CleanName(name);
        if(name.Length==0)return;
        list.name=name;
        Save();
    }

    internal void ToggleTrack(CampusRadioList list, string id)
    {
        int index=list.tracks.IndexOf(id);
        if(index<0)list.tracks.Add(id);
        else
        {
            list.tracks.RemoveAt(index);
            if(source==list.id)
            {
                if(list.tracks.Count==0)source="";
                else if(track==id)track=list.tracks[index%list.tracks.Count];
            }
        }
        Save();
    }

    internal void Move(CampusRadioList list, int from, int to)
    {
        if(to<0 || to>=list.tracks.Count)return;
        (list.tracks[to],list.tracks[from])=(list.tracks[from],list.tracks[to]);
        Save();
    }

    internal void Delete(CampusRadioList list)
    {
        lists.Remove(list);
        if(source==list.id)source="";
        Save();
    }
}
