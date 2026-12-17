using System;
using System.IO;
using System.Threading.Tasks;

namespace BattleSpiritsCrossover {
 // Both the portable exporter and Unity use this exact layout. The first row
 // is the bottom scanline, so the player can upload the frame without a copy.
 public static class MotionAtlas {
  public const int W=1920,H=1080,Fps=30,Frames=270,Stride=W*H*3,Header=32;
  public const long Length=Header+(long)Stride*Frames;
  public static readonly string[] Names={"Solar Forge","Tidal Engine","Violet Sanctum","Jade Horizon",
   "Dragon Circuit","Glacial Gate","Eclipse Choir","Verdant Canopy",
   "Ember Crown","Astral Tides","Amethyst Depths","Northern Lights"};
  public static string FileName(int i)=>"Club-"+(i+1).ToString("00")+".bsc";
  public static bool Valid(Stream s,int id){
   if(s.Length!=Length)return false;
   s.Position=0;
   using(var r=new BinaryReader(s,System.Text.Encoding.UTF8,true)){
    foreach(int x in new[]{0x31435342,id,W,H,Fps,Frames,Stride,1})if(r.ReadInt32()!=x)return false;
   }
   return true;
  }
  public static bool Exists(string dir,int id){
   try{using(var s=File.OpenRead(Path.Combine(dir,FileName(id))))return Valid(s,id);}
   catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
  }
  public static void Bake(int id,string dir,Func<int,bool> cancel=null){
   if(id<0||id>=Names.Length)throw new ArgumentOutOfRangeException(nameof(id));
   Directory.CreateDirectory(dir);
   var path=Path.Combine(dir,FileName(id));
   if(Exists(dir,id))return;
   if(File.Exists(path))throw new IOException("Invalid file, move it aside first: "+path);
   string tmp=path+"."+Guid.NewGuid().ToString("N")+".partial";
   try{
    var render=new ArenaRenderer(id);
    var frame=new byte[Stride];
    using(var s=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None,65536,FileOptions.SequentialScan)){
     using(var w=new BinaryWriter(s,System.Text.Encoding.UTF8,true)){
      foreach(int x in new[]{0x31435342,id,W,H,Fps,Frames,Stride,1})w.Write(x);
     }
     for(int k=0;k<Frames;k++){
      if(cancel!=null&&cancel(k))throw new OperationCanceledException();
      render.Render(k,frame);
      s.Write(frame,0,frame.Length);
     }
    }
    using(var input=File.OpenRead(tmp))if(!Valid(input,id))throw new IOException("Incomplete render");
    File.Move(tmp,path);
   }finally{if(File.Exists(tmp))File.Delete(tmp);}
  }
 }
}
