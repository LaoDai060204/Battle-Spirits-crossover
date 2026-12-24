using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace BattleSpiritsCrossover {
 // Sculpt.py packs one pair of depth samples per UV and one copy of the
 // front topology. Rebuild the reverse winding and closed contour here.
 static class SculptMesh {
  [Serializable] sealed class Rig { public FigureRecipe.Joint[] bones=Array.Empty<FigureRecipe.Joint>(); }

  public static Mesh Read(FigureRecipe r,TextAsset asset){
   using(var bytes=new MemoryStream(Convert.FromBase64String(asset.text)))
   using(var zip=new GZipStream(bytes,CompressionMode.Decompress))
   using(var input=new BinaryReader(new BufferedStream(zip,16384))){
    int header=input.ReadInt32(),width=input.ReadInt32(),height=input.ReadInt32();
    int count=input.ReadInt32(),triangles=input.ReadInt32(),border=input.ReadInt32();
    if(header<=0||header>262144||width<=0||height<=0||width>255||height>255||
       count<3||count>32767||triangles<1||triangles>2*count||border<3||border>count)
     throw new InvalidDataException(r.code+" invalid sculpt dimensions");
    var joints=JsonUtility.FromJson<Rig>(Encoding.UTF8.GetString(input.ReadBytes(header))).bones;
    var points=new Vector3[count*2];
    var uv=new Vector2[points.Length];
    var colors=new Color32[points.Length];
    var skin=new BoneWeight[points.Length];
    var binds=new Matrix4x4[joints.Length];
    var bounds=new Bounds[joints.Length];
    var used=new bool[joints.Length];
    for(int i=0;i<joints.Length;i++){
     binds[i]=Matrix4x4.Translate(-joints[i].Position);
     if(joints[i].parent>=i||joints[i].keys.Length!=156)throw new InvalidDataException(r.code+" invalid joint");
    }
    float scale=3f/Math.Max(width,height);
    for(int i=0;i<count;i++){
     float x=input.ReadByte()+.5f,y=input.ReadByte()+.5f;
     uv[i]=uv[i+count]=new Vector2(x/width,1-y/height);
     Vector3 Point()=>new Vector3((x-width*.5f)*scale,(height-y)*scale,(input.ReadByte()-128)*3f/320);
     points[i]=Point();points[i+count]=Point();
     int a=input.ReadByte(),b=input.ReadByte(),c=input.ReadByte();
     int wa=input.ReadByte(),wb=input.ReadByte(),wc=255-wa-wb;
     if(wc<0||points[i].z>=points[i+count].z)throw new InvalidDataException(r.code+" invalid depth or skin");
     skin[i]=skin[i+count]=new BoneWeight{boneIndex0=a,boneIndex1=b,boneIndex2=c,
      weight0=wa/255f,weight1=wb/255f,weight2=wc/255f};
     var tint=new Color32(input.ReadByte(),input.ReadByte(),input.ReadByte(),0);
     colors[i+count]=tint;tint.a=255;colors[i]=tint;
     void Include(int joint){
      Vector3 p=points[i]-joints[joint].Position;
      if(!used[joint])bounds[joint]=new Bounds(p,Vector3.zero);
      else bounds[joint].Encapsulate(p);
      bounds[joint].Encapsulate(points[i+count]-joints[joint].Position);
      used[joint]=true;
     }
     Include(a);if(wb>0)Include(b);if(wc>0)Include(c);
    }
    var indices=new int[(triangles+border)*6];
    int cursor=0;
    void Face(int a,int b,int c){
     indices[cursor++]=a;indices[cursor++]=b;indices[cursor++]=c;
    }
    int Index(){
     int n=input.ReadUInt16();
     if(n>=count)throw new InvalidDataException(r.code+" invalid vertex");
     return n;
    }
    for(int i=0;i<triangles;i++){
     int a=Index(),b=Index(),c=Index();
     Face(a,b,c);Face(c+count,b+count,a+count);
    }
    for(int i=0;i<border;i++){
     int a=Index(),b=Index();
     Face(b,a,a+count);Face(b,a+count,b+count);
    }
    var mesh=new Mesh{name=r.code+" / Sculpt"};
    mesh.vertices=points;mesh.uv=uv;mesh.colors32=colors;mesh.triangles=indices;
    mesh.bindposes=binds;mesh.boneWeights=skin;
    mesh.RecalculateNormals();mesh.RecalculateBounds();
    // Only measure the bottom fifth. Wings and weapons can span the full portrait.
    var bounds3D=mesh.bounds;
    float left=bounds3D.max.x,right=bounds3D.min.x;
    for(int i=0;i<count;i++)if(points[i].y<=bounds3D.min.y+bounds3D.size.y*.2f){
     left=Mathf.Min(left,points[i].x);right=Mathf.Max(right,points[i].x);
    }
    r.baseWidth=Mathf.Clamp(.32f+(right-left)/Mathf.Max(.01f,Mathf.Max(bounds3D.size.x,bounds3D.size.y)),.4f,1.06f);
    r.bones=joints;r.zones=bounds;
    return mesh;
   }
  }
 }
}
