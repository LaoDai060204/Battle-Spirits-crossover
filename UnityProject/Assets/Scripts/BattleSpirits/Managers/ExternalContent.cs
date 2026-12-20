using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  ContentFiles files;
  readonly List<AudioClip> looseSounds=new List<AudioClip>();
  [Serializable] class MatchLog {
   public int seed,turn,hero,rival,version;
   public List<ReplayFrame> frames=new List<ReplayFrame>();
   public string player,opponent,mode,result;
   public string[] events;
  }
  MatchLog matchLog;
  void BeginMatch(){
   int seed=Environment.TickCount;
   var a=Read(side);
   var b=(!smoke?files.Deck(db,Rival,"Data/Windbot/Decks"):null)??db.Recipe(Rival);
   duel=new Duel(db,a,b,seed);
   lastFrame=null;
   matchLog=new MatchLog{version=2,hero=avatar,rival=enemy,seed=seed,player=DeckFile.Encode(db,a),opponent=DeckFile.Encode(db,b),
    mode=relayLeg!=0?"tag"+relayLeg:story?"story":league?"league":practiceRound?"free":Get("clubPlus")==1?"clubPlus":"free"};
  }
  void SaveMatch(){
   if(smoke||matchLog==null||!files.Enabled("recordMatches"))return;
   RecordBoard();
   matchLog.turn=duel.turn;matchLog.result=won?"win":"loss";matchLog.events=duel.history.ToArray();
   files.Write("replay/"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N")+".json",JsonUtility.ToJson(matchLog,true));
   matchLog=null;
  }
  Texture2D Picture(string code,params string[] folders){
   foreach(var folder in folders){
    string path=files.PathOf(folder+"/"+code+".png");
    if(!File.Exists(path))continue;
    bool print=folder=="Picture/DIY"||folder=="Picture/CardGenerated"||folder=="Picture/Art";
    var source=new Texture2D(2,2,TextureFormat.RGBA32,print,false);
    try{
     if(new FileInfo(path).Length<=33554432&&ImageConversion.LoadImage(source,File.ReadAllBytes(path),true)){
      source.name=code;source.filterMode=print?FilterMode.Trilinear:FilterMode.Bilinear;
      if(print)source.mipMapBias=-.35f;
      source.wrapMode=TextureWrapMode.Clamp;
      decodedPrints.Add(source);
      return source;
     }
     Debug.LogWarning("Invalid print "+path);
    }catch(Exception e){Debug.LogWarning(path+" / "+e.Message);}
    Destroy(source);
   }
   return null;
  }
  IEnumerator LoadSounds(){
   if(smoke||!files.Enabled("externalSound"))yield break;
   string[] keys={"chipLay1","cardSlide1","cardPlace1","cardFan1","chipsCollide1","chipsHandle2"};
   Action<AudioClip>[] assign={c=>clickSample=c,c=>drawSample=c,c=>placement=c,c=>summonSample=c,c=>impactSample=c,c=>lifeSample=c};
   for(int i=0;i<keys.Length+bank.Length;i++){
    int slot=i-keys.Length;
    string key=slot<0?keys[i]:"Club/"+(ClubCue)slot;
    var path=files.PathOf("Sound/SFX/"+key+".ogg");
    if(!File.Exists(path))continue;
    using(var request=UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri,AudioType.OGGVORBIS)){
     yield return request.SendWebRequest();
     if(request.result!=UnityWebRequest.Result.Success){Debug.LogWarning(request.error);continue;}
     var clip=DownloadHandlerAudioClip.GetContent(request);
     if(!clip)continue;
     if(clip.length<.04f||clip.length>5){Destroy(clip);continue;}
     looseSounds.Add(clip);
     if(slot<0)assign[i](clip);else bank[slot]=clip;
    }
   }
  }
  void OverrideMotifs(){
   if(smoke)return;
   foreach(string name in new[]{"specials/CardSignatures.json","expansions/Effects.json"}){
    var book=files.Json<SignatureBook>(name);
    if(book?.entries==null)continue;
    foreach(var spec in book.entries)
     if(spec!=null&&spec.Parse()&&motifs.ContainsKey(spec.code))motifs[spec.code]=spec;
   }
  }
 }
}
