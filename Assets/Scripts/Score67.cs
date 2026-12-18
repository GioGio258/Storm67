using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public partial class Frontline
{
    // Only streaming clip headers are retained. Two 2D voices overlap during a fade.
    static readonly string[] scoreKeys={
        "wake","strip","menu","carrier","deploy","sector1","sector2","sector3","final",
        "ahead","behind","press","hold","extraAttack","extraDefend",
        "win","loss","breakWin","breakLoss","report"
    };
    readonly Dictionary<string,AudioClip> scoreClips=new Dictionary<string,AudioClip>();
    AudioSource[] scoreVoices;
    readonly float[] scoreFaders=new float[2];
    readonly Dictionary<AudioClip,int> scoreResume=new Dictionary<AudioClip,int>();
    int scoreChannel,scoreLeader=-1,scorePhase=-1;
    string scoreSection;
    bool scoreTail;
    float scoreStart;
    string MapTheme=>arena==0?"wake":"strip";

    void StartLocalScore(){
        if(vr||Command("-stockmusic"))return;
        foreach(var clip in Resources.LoadAll<AudioClip>("LocalScore67"))
            scoreClips[clip.name]=clip;
        foreach(string key in scoreKeys){
            if(!scoreClips.TryGetValue(key,out var clip)||clip.channels!=2||clip.length<1){
                if(scoreClips.Count>0)Debug.LogWarning("S67_SCORE incomplete: "+key);
                scoreClips.Clear();return; // AudioSetup still provides the original theme.
            }
        }
        scoreVoices=new AudioSource[2];
        for(int i=0;i<2;i++){
            var voice=scoreVoices[i]=gameObject.AddComponent<AudioSource>();
            voice.spatialBlend=0;voice.playOnAwake=false;voice.volume=0;
            voice.priority=8;voice.ignoreListenerPause=true;
        }
        ScoreFrame(0);
    }

    // Keep the selected lead through a close race instead of alternating on each casualty.
    string ScoreChoice(out float level,out string tail){
        tail=null;
        level=.60f;
        if(!playing){
            if(page==Page.Setup)return tempArena==0?"wake":"strip";
            if(page==Page.Options||page==Page.Record||page==Page.Guide||page==Page.Studio){
                level=.45f;return "menu";
            }
            return MapTheme;
        }
        if(walking){level=.25f;return MapTheme;}
        if(winner>=0){
            if(winner==2)return "report";
            tail="report";
            if(Assault)return winner==side?"breakWin":"breakLoss";
            return winner==side?"win":"loss";
        }
        if(player.lives==0){level=.52f;return MapTheme;}
        if(scorePhase!=stage){scoreLeader=-1;scorePhase=stage;}
        if(Assault&&overtime){
            level=.40f;
            return side==0?"extraAttack":"extraDefend";
        }
        bool urgent=remaining<=60||tickets[0]<=initialTickets*.20f||
            (!Assault&&tickets[1]<=initialTickets*.20f);
        if(urgent){
            level=.33f;
            if(Assault){
                // Low attacking reserves favor the defenders. On the final point,
                // an attack already capturing the flag can reverse the advantage.
                bool closing=stage==SectorTotal-1&&controlled[0]+1==stageEnd;
                bool pressing=closing&&(sites[FirstActive].Hot||sites[FirstActive+1].Hot);
                if(scoreLeader<0)scoreLeader=pressing?0:1;
                return scoreLeader==side?"press":"hold";
            }
            float gap=tickets[0]-tickets[1];
            if(scoreLeader<0||Abs(gap)>Max(4,initialTickets*.035f))
                scoreLeader=gap==0?(controlled[0]>=controlled[1]?0:1):gap>0?0:1;
            return scoreLeader==side?"ahead":"behind";
        }
        // Opening, sector changes and results play once before settling into a quieter loop.
        tail=MapTheme;level=.31f;
        if(Assault&&stage>0){
            if(stage==SectorTotal-1)return "final";
            return stage==1?"sector1":stage==2?"sector2":"sector3";
        }
        return arena==0?"carrier":"deploy";
    }

    void StopScoreVoice(AudioSource voice){
        if(!voice.clip)return;
        if(voice.loop&&(voice.clip.name=="wake"||voice.clip.name=="strip"||voice.clip.name=="menu"))
            scoreResume[voice.clip]=voice.timeSamples;
        voice.Stop();voice.clip=null;
    }

    void ScoreFrame(float dt){
        string section=ScoreChoice(out float target,out string tail);
        if(section!=scoreSection){
            scoreSection=section;scoreTail=false;
        }
        var current=scoreVoices[scoreChannel];
        if(tail!=null&&!scoreTail&&current.clip==scoreClips[section]&&
           (current.time>=current.clip.length-1.25f||
            (!current.isPlaying&&current.clip.loadState==AudioDataLoadState.Loaded&&Time.unscaledTime-scoreStart>1f)))
            scoreTail=true;
        if(scoreTail)target=tail=="report"?.46f:.16f;
        string key=scoreTail?tail:section;
        var clip=scoreClips[key];
        if(current.clip!=clip){
            // Reuse the outgoing voice if the user returns during a menu transition.
            int other=1-scoreChannel;
            if(scoreVoices[other].clip==clip||scoreFaders[other]<=scoreFaders[scoreChannel])
                scoreChannel=other;
            current=scoreVoices[scoreChannel];
            if(current.clip!=clip){
                StopScoreVoice(current);
                scoreFaders[scoreChannel]=0;current.volume=0;current.clip=clip;
                current.loop=tail==null||scoreTail;
                if(current.loop&&scoreResume.TryGetValue(clip,out int resume)&&resume>0&&resume<clip.samples)
                    current.timeSamples=resume;
                current.Play();
                scoreStart=Time.unscaledTime;
            }
            if(exam&&Command("-score"))Debug.Log($"S67_SCORE {key} loop={current.loop} page={page}");
        }
        // Deployment and results stop the simulation clock. Music uses real time
        // and the same independent music and master sliders as the original mix.
        if(playing&&AudioListener.pause&&player.lives>0)target*=.58f;
        float blend=1f-Exp(-3.1f*Min(dt,.12f));
        for(int i=0;i<2;i++){
            var voice=scoreVoices[i];
            scoreFaders[i]=Lerp(scoreFaders[i],i==scoreChannel?target:0,blend);
            voice.volume=musicLevel*scoreFaders[i];
            if(i!=scoreChannel&&scoreFaders[i]<.001f)StopScoreVoice(voice);
        }
    }
}
