using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static Clay;

public partial class Frontline
{
#pragma warning disable 0649
    [Serializable] sealed class RemadeMap67 {
        public int schema,rawLength,parts;
        public RemadeDoor67[] doors;
        public RemadeDeck67[] decks;
    }
    [Serializable] sealed class RemadeDeck67 {public float x,z,width,depth,top;}
    [Serializable] sealed class RemadeDoor67 {
        public float x,y,z,yaw,width,height;
        public int side,tint;
    }
#pragma warning restore 0649
    RemadeMap67 remadeMap;
    readonly Dictionary<(int,int),List<RemadeDeck67>> remadeDeckCells=new Dictionary<(int,int),List<RemadeDeck67>>();
    static int DeckCell67(float norm)=>Mathf.FloorToInt(norm/16);
    void IndexRemadeFloors(){
        foreach(var d in remadeMap.decks){
            if(!(d.width>=1&&d.width<=128&&d.depth>=1&&d.depth<=128)||
                Mathf.Abs(d.x)>320||Mathf.Abs(d.z)>256||Mathf.Abs(d.top)>80)
                throw new InvalidDataException("重制地图甲板参数不合法");
            for(int x=DeckCell67(d.x-d.width*.5f);x<=DeckCell67(d.x+d.width*.5f);x++)
            for(int z=DeckCell67(d.z-d.depth*.5f);z<=DeckCell67(d.z+d.depth*.5f);z++){
                if(!remadeDeckCells.TryGetValue((x,z),out var local))remadeDeckCells[(x,z)]=local=new List<RemadeDeck67>();
                local.Add(d);
            }
        }
    }
    bool Remade=>remadeMap!=null;
    Stream OpenRemadeSector(){
        // Explicit recovery mode and the existing headset-specific path remain
        // separate from the new desktop maps. Never override StreamingAssets.
        if(vr||Command("-s67-legacy-maps"))return null;
        string key="Tide/Remade67/"+(arena==0?"Wake":"Strip");
        var book=Resources.Load<TextAsset>(key);
        if(!book)return null;
        remadeMap=JsonUtility.FromJson<RemadeMap67>(book.text);
        if(remadeMap==null||remadeMap.schema!=1||remadeMap.doors==null||remadeMap.doors.Length>2048||remadeMap.decks==null||remadeMap.decks.Length>1024)
            throw new InvalidDataException("重制地图清单版本不匹配");
        byte[] Read(int number){
            var data=Resources.Load<TextAsset>(key+"_"+number.ToString("D2",System.Globalization.CultureInfo.InvariantCulture));
            if(!data)return null;
            var bytes=data.bytes;
            Resources.UnloadAsset(data);return bytes;
        }
        IndexRemadeFloors();
        var stream=RemadePayload67.Open(remadeMap.rawLength,remadeMap.parts,Read);
        Debug.Log($"S67_REMADE {arena} bytes={stream.Length} doors={remadeMap.doors.Length}");
        return stream;
    }
    bool RemadeFloor(float x,float z,out float y,float? near=null){
        y=float.NegativeInfinity;
        // A city skybridge and the street under it are different walk surfaces.
        // The plan-view Height is street grade; contacts may select its upper deck.
        if(!Remade||arena==1&&!near.HasValue||
           !remadeDeckCells.TryGetValue((DeckCell67(x),DeckCell67(z)),out var local))return false;
        foreach(var d in local){
            if(Math.Abs(x-d.x)>d.width*.5f||Math.Abs(z-d.z)>d.depth*.5f)continue;
            if(near.HasValue&&Math.Abs(near.Value-d.top)>1.55f)continue;
            y=Math.Max(y,d.top);
        }
        return !float.IsNegativeInfinity(y);
    }
    float RemadeContactGround(Vector3 p)=>RemadeFloor(p.x,p.z,out var deck,p.y)?deck:Soil(p.x,p.z);
    IEnumerator RemadeTrial(){
        Check(Remade,"load newly authored map package, no stock fallback");
        if(!Remade)yield break;
        Check(sites.Length==(arena==0?(Assault?10:7):(Assault?6:5)),"new map preserves mode's published flag count");
        Check(remadeMap.decks.Length>=3&&siteDoors.Count>=8,"playable deck and interactive entrance objects");
        if(Naval){
            for(int i=0;i<4;i++)Check(launches[i]!=null&&transfers[i]!=null&&launches[i].linear&&transfers[i].linear,
                "preserved two-part stock cable to reconstructed coast "+i);
        }else{
            Check(cables.TrueForAll(c=>c.authored),"the rebuilt city adds no stock zipline");
            if(HotelBreach)Check(rotundaBuilt,"golden 2B rotunda remains on its gameplay origin");
        }
        foreach(var d in siteDoors)Check(d.panel&&d.solid&&d.solid.enabled,"visible door and matching collider");
        Debug.Log($"S67_REMADE_RUNTIME {Location} {ModeName} {sites.Length} flags {siteDoors.Count} controlled doors");
        yield return null;
    }
    void RemadeDoors(){
        foreach(var d in remadeMap.doors){
            if(d.width<.85f||d.width>4.1f||d.height<1.9f||d.height>3.8f||Math.Abs(d.x)>320||Math.Abs(d.z)>256)
                throw new InvalidDataException("重制地图门板参数不合法");
            if(HotelBreach){
                var p=Y(10)*(XZ(d.x,d.z)-Palace(0,0,0));
                if(Math.Abs(p.x)<48&&p.z> -35.9f&&p.z<25.9f)continue;
            }
            AddSiteDoor(V(d.x,d.y,d.z),d.yaw,d.width,d.height,d.side<0?-1:1,d.tint);
        }
    }
}
