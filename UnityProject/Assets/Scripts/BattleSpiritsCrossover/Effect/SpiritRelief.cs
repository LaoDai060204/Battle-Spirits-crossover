using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace BattleSpiritsCrossover {
 [Serializable] public class ReliefBook {
  [Serializable] public class Entry {public string code,samples;}
  public Entry[] entries;
  public Dictionary<string,byte[]> Decode(){
   var map=new Dictionary<string,byte[]>();
   foreach(var row in entries){
    var data=Convert.FromBase64String(row.samples);
    if(data.Length!=33*33)throw new FormatException(row.code);
    map.Add(row.code,data);
   }
   return map;
  }
 }
 // Orthographic UI surface. Keep the original UVs and project a lit height field
 // in local space so the silhouette still obeys Canvas masks and draw order.
 [RequireComponent(typeof(RawImage))]
 public sealed class SpiritRelief:BaseMeshEffect {
  [Range(0,.25f)] public float depth=.132f;
  byte[] heights;
  public SpiritFigure figure;
  public FigureMove move=FigureMove.Idle;
  Color tint;
  float yaw,pitch,shine,age;
  bool detail,fracture;
  public void Configure(byte[] map,Color hue,bool full,bool breakApart=false){
   heights=map;tint=hue;detail=full;fracture=breakApart;
   graphic.SetVerticesDirty();
  }
  public void Pose(float angle,float tilt,float flash,float travel){
   if(!enabled)return;
   if(figure){
    figure.Play(move,move==FigureMove.Idle?Mathf.Repeat(Time.unscaledTime/figure.Period,1):travel);
    return;
   }
   yaw=angle;pitch=tilt;shine=flash;age=travel;
   graphic.SetVerticesDirty();
  }
  public override void ModifyMesh(VertexHelper v){
   if(figure||!IsActive())return;
   Rect r=graphic.rectTransform.rect;
   if(fracture){Shatter(v,r);return;}
   if(heights==null)return;
   v.Clear();
   int step=detail?1:2,n=32/step;
   Quaternion rot=Quaternion.Euler(pitch,yaw,0);
   float radius=depth*Mathf.Min(r.width,r.height);
   Vector3 sun=new Vector3(-.5f+.8f*age,.72f,-1).normalized;
   for(int j=0;j<=n;j++)for(int i=0;i<=n;i++){
    int index=j*step*33+i*step;
    float x=i/(float)n,y=j/(float)n;
    float z=heights[index]*(radius/255);
    var p=rot*new Vector3((x-.5f)*r.width,(y-.5f)*r.height,-z);
    float perspective=1/(1+p.z/Mathf.Max(1,3.7f*Mathf.Max(r.width,r.height)));
    p.x=p.x*perspective+r.center.x;p.y=p.y*perspective+r.center.y;
    float dx=(heights[index+(i<n?step:0)]-heights[index-(i>0?step:0)])*radius*n/(510*Mathf.Max(1,r.width));
    float dy=(heights[index+(j<n?33*step:0)]-heights[index-(j>0?33*step:0)])*radius*n/(510*Mathf.Max(1,r.height));
    Vector3 normal=rot*new Vector3(-dx,-dy,-1).normalized;
    float diffuse=Mathf.Clamp01(Vector3.Dot(sun,normal));
    float edge=1-Mathf.Abs(normal.z);
    float glint=Mathf.Clamp01(1-6*Mathf.Abs(y-.3f*x-(age*1.5f-.48f)));
    Color shade=Color.Lerp(new Color(.52f,.58f,.68f),Color.white,Mathf.Clamp01(.18f+diffuse*1.12f));
    shade=Color.Lerp(shade,tint,edge*.62f);
    shade=Color.Lerp(shade,Color.white,glint*shine);
    v.AddVert(p,shade*graphic.color,new Vector2(x,y));
    if(i==0||j==0)continue;
    int k=j*(n+1)+i,b=k-(n+1);
    v.AddTriangle(b-1,k-1,k);v.AddTriangle(b-1,k,b);
   }
  }
  static float Noise(int i)=>Mathf.Repeat(Mathf.Sin(i*12.9898f+8.13f)*4375.58f,1);
  static Vector2 Corner(int i,int j,int cols,int rows){
   int k=i+j*31;
   float x=i==0||i==cols?0:(Noise(k)-.5f)*.78f;
   float y=j==0||j==rows?0:(Noise(k+91)-.5f)*.78f;
   return new Vector2((i+x)/cols,(j+y)/rows);
  }
  void Shatter(VertexHelper v,Rect r){
   v.Clear();int cols=detail?6:3,rows=detail?8:4;
   for(int y=0;y<rows;y++)for(int x=0;x<cols;x++){
    var a=Corner(x,y,cols,rows);var b=Corner(x+1,y,cols,rows);
    var c=Corner(x+1,y+1,cols,rows);var d=Corner(x,y+1,cols,rows);
    int k=(x+cols*y)*2;
    Fragment(v,r,a,d,c,k);Fragment(v,r,a,c,b,k+1);
   }
  }
  void Fragment(VertexHelper v,Rect r,Vector2 a,Vector2 b,Vector2 c,int seed){
   Vector2 uv=(a+b+c)/3;
   Vector2 axis=uv-Vector2.one*.5f;
   float t=Mathf.Clamp01((age-axis.magnitude*.18f)*1.14f);
   float rnd=Noise(seed+31);
   var drift=axis.normalized*(t*(55+130*rnd))+Vector2.up*(t*(85+Noise(seed)*65)-210*t*t);
   var spin=Quaternion.Euler(t*(rnd-.5f)*490,t*Noise(seed+2)*370,t*(rnd-.5f)*390);
   var center=r.min+Vector2.Scale(uv,r.size)+drift;
   var col=Color.Lerp(Color.white,tint,t*.7f);col.a=1-Mathf.SmoothStep(0,1,(t-.42f)/.58f);
   int start=v.currentVertCount;
   for(int i=0;i<3;i++){
    var tex=i==0?a:i==1?b:c;
    var p=spin*(Vector3)Vector2.Scale(tex-uv,r.size)*(1-t*.68f);
    v.AddVert((Vector3)center+p,col,tex);
   }
   v.AddTriangle(start,start+1,start+2);
  }
 }
}
