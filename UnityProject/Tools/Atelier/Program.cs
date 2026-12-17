using System;
using System.IO;
using System.Security.Cryptography;
using BattleSpiritsCrossover;
class Atelier {
 static int Main(string[] a){
  if(a.Length!=2){Console.Error.WriteLine("Usage: Atelier 1..12|all output-directory");return 2;}
  int only=a[0]=="all"?-1:int.Parse(a[0])-1;
  if(only>=12||only<0&&a[0]!="all")return 2;
  for(int id=0;id<12;id++){
   if(only!=-1&&only!=id)continue;
   MotionAtlas.Bake(id,a[1]);
   var file=MotionAtlas.FileName(id);
   using var s=File.OpenRead(Path.Combine(a[1],file));
   if(!MotionAtlas.Valid(s,id))throw new IOException(file);
   s.Position=0;
   var hash=Convert.ToHexString(SHA256.HashData(s)).ToLowerInvariant();
   Console.WriteLine(hash+"  "+file);
   File.WriteAllText(Path.Combine(a[1],file+".sha256"),hash+"  "+file+"\n");
  }
  return 0;
 }
}
