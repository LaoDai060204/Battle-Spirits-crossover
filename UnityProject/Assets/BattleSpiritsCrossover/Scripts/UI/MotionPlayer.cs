using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  public static string MediaPath=>Path.GetFullPath(Path.Combine(Application.dataPath,"..","MotionHD"));
  MotionPlayer player;
  string mediaWarning;
  void SetMotion(int id,float shade){
   if(Get("motion",1)==0||!MotionAtlas.Exists(MediaPath,id)){ReleaseMotion();return;}
   if(player==null||player.Id!=id){
    ReleaseMotion();
    try{player=new MotionPlayer(MediaPath,id);}
    catch(Exception e){MediaError(e);return;}
   }
   var screen=Img(root,player.Texture,0,0,1600,900,new Color(shade,shade,shade,1));
   player.Layer=screen;
   screen.enabled=player.Ready;
  }
  void ReleaseMotion(){if(player!=null)player.Dispose();player=null;}
  void MediaError(Exception e){
   ReleaseMotion();Set("motion",0);
   mediaWarning="Motion disabled. Check the MotionHD folder.";
   Debug.LogWarning(mediaWarning+" "+e.Message);
  }
  void Animate(){
   if(player==null)return;
   try{player.Tick();}catch(Exception e){MediaError(e);}
  }
  void MotionSettings(){
   int installed=0;
   for(int i=0;i<12;i++)if(MotionAtlas.Exists(MediaPath,i))installed++;
   Txt(root,mediaWarning??("MOTION HD    /    "+installed+" OF 12 INSTALLED"),14,814,556,62,22,Teal);
   Btn(Get("motion",1)==1?"HD ON":"HD OFF",1052,823,252,56,()=>{
    Set("motion",1-Get("motion",1));mediaWarning=null;Refresh();
   });
  }
 }
 // A single asynchronous read at a time. Late frames are skipped, never queued.
 sealed class MotionPlayer:IDisposable {
  public readonly int Id;
  public readonly Texture2D Texture;
  public RawImage Layer;
  public bool Ready{get;private set;}
  readonly FileStream file;
  readonly byte[] buffer=new byte[MotionAtlas.Stride];
  readonly float started;
  Task read;
  int requested=-1;
  public MotionPlayer(string dir,int id){
   Id=id;started=Time.unscaledTime;
   file=new FileStream(Path.Combine(dir,MotionAtlas.FileName(id)),FileMode.Open,FileAccess.Read,FileShare.Read,4096,FileOptions.Asynchronous);
   try{
    if(!MotionAtlas.Valid(file,id))throw new InvalidDataException("Bad motion header");
    Texture=new Texture2D(MotionAtlas.W,MotionAtlas.H,TextureFormat.RGB24,false);
    Texture.wrapMode=TextureWrapMode.Clamp;
   }catch{file.Dispose();throw;}
  }
  async Task LoadFrame(int frame){
   file.Position=MotionAtlas.Header+(long)frame*MotionAtlas.Stride;
   int used=0;
   while(used<buffer.Length){
    int n=await file.ReadAsync(buffer,used,buffer.Length-used).ConfigureAwait(false);
    if(n==0)throw new EndOfStreamException();
    used+=n;
   }
  }
  public void Tick(){
   if(read!=null){
    if(!read.IsCompleted)return;
    read.GetAwaiter().GetResult();read=null;
    Texture.LoadRawTextureData(buffer);Texture.Apply(false,false);
    Ready=true;if(Layer!=null)Layer.enabled=true;
   }
   int frame=Mathf.FloorToInt((Time.unscaledTime-started)*MotionAtlas.Fps)%MotionAtlas.Frames;
   if(requested==frame)return;
   requested=frame;read=LoadFrame(frame);
  }
  public void Dispose(){
   if(Layer!=null)Layer.enabled=false;
   UnityEngine.Object.Destroy(Texture);
   if(read==null)file.Dispose();
   else read.ContinueWith(t=>{if(t.IsFaulted)GC.KeepAlive(t.Exception);file.Dispose();},TaskScheduler.Default);
  }
 }
}
