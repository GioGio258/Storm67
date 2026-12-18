using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;

public partial class Frontline
{
    // -s67-menu -score switches real game pages. No preference changes or screenshots.
    IEnumerator ExpectScore(string key,bool loop=true){
        yield return new WaitForSecondsRealtime(.34f);
        var source=scoreVoices[scoreChannel];
        Check(source.clip&&source.clip.name==key&&source.loop==loop,"music selection "+key);
        int before=source.timeSamples;
        var pcm=new float[2048];source.GetOutputData(pcm,0);
        yield return new WaitForSecondsRealtime(.18f);
        Check(source.isPlaying&&source.timeSamples!=before&&source.volume>0,"stream advances "+key);
        source.GetOutputData(pcm,0);
        float peak=0;foreach(float value in pcm)peak=Max(peak,Abs(value));
        Debug.Log($"S67_STREAM {key} t={source.time:F2} gain={source.volume:F3} peak={peak:E2} virtual={source.isVirtual}");
    }

    IEnumerator ScoreCheck(){
        Time.captureDeltaTime=0;
        if(Command("-stockmusic")){
            Check(scoreVoices==null&&music&&music.clip.name=="风眼"&&music.isPlaying,"original theme fallback");
            yield break;
        }
        Check(scoreVoices!=null&&scoreClips.Count==scoreKeys.Length,"local soundtrack loaded");
        if(scoreVoices==null)yield break;
        foreach(string key in scoreKeys){
            var track=scoreClips[key];
            Check(track.channels==2&&track.loadType==AudioClipLoadType.Streaming&&track.frequency==48000,
                "stereo streaming "+key+" "+track.loadType+" "+track.frequency);
        }
        // A zero listener gain virtualizes the mixer. Probe at very low gain only in this test.
        float savedGain=AudioListener.volume;
        AudioListener.volume=.002f;musicLevel=.55f;
        yield return ExpectScore(MapTheme);
        PageTo(Page.Guide);
        yield return ExpectScore("menu");
        Check(scoreVoices[0].volume>0&&scoreVoices[1].volume>0,"two voices overlap");
        PageTo(Page.Lobby);ShowSetup();tempArena=1-arena;
        yield return ExpectScore(arena==0?"strip":"wake");
        PageTo(Page.Lobby);
        yield return ExpectScore(MapTheme);
        freezeAI=true;EnterRound();
        Check(AudioListener.pause&&Time.timeScale==0,"deployment paused");
        yield return ExpectScore(MapTheme);
        deployId=-1;Deploy();
        Check(player.lives==1&&page==Page.Play,"first spawn");
        yield return ExpectScore(arena==0?"carrier":"deploy",false);
        scoreVoices[scoreChannel].time=scoreVoices[scoreChannel].clip.length-.77f;
        yield return ExpectScore(MapTheme);
        Pause();musicLevel=0;yield return null;yield return null;
        Check(scoreVoices[0].volume==0&&scoreVoices[1].volume==0,"slider mutes both channels while paused");
        musicLevel=.55f;
        if(Assault){
            while(stage<SectorTotal-1){
                NextStage();
                yield return ExpectScore(stage==SectorTotal-1?"final":"sector"+stage,false);
            }
            tickets[0]=1;
            yield return ExpectScore(side==0?"hold":"press");
            lastStand=20;grace=5;
            yield return ExpectScore(side==0?"extraAttack":"extraDefend");
        }else{
            tickets[1-side]=initialTickets*.12f;
            yield return ExpectScore("ahead");
            tickets[side]=1;
            yield return ExpectScore("behind");
        }
        bool won=Command("-won");
        Finish(won?side:1-side,"音乐测试");
        yield return ExpectScore(Assault?(won?"breakWin":"breakLoss"):(won?"win":"loss"),false);
        scoreVoices[scoreChannel].time=scoreVoices[scoreChannel].clip.length-.77f;
        yield return ExpectScore("report");
        AudioListener.volume=savedGain;
        Check(Time.timeScale==0&&page==Page.Results,"results music continues on the unscaled clock");
    }
}
