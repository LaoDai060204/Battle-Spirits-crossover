using UnityEngine;
using UnityEngine.UI;
namespace BattleSpiritsCrossover {
 // Simulate in Unity. Submit the whole particle cloud as one masked UI mesh.
 [RequireComponent(typeof(CanvasRenderer))]
 public sealed class PlaymatDust:MaskableGraphic {
  readonly ParticleSystem.Particle[] buffer=new ParticleSystem.Particle[72];
  ParticleSystem systemFx;
  Texture halo;
  int count;
  bool onField,configured;
  float pressureGain;
  public override Texture mainTexture=>halo?halo:Texture2D.whiteTexture;
  public void Init(Texture sprite){
   raycastTarget=false;
   halo=sprite;
   if(systemFx)return;
   var host=new GameObject("Drift simulation");
   host.transform.SetParent(transform,false);
   systemFx=host.AddComponent<ParticleSystem>();
   systemFx.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
   // Only the UI mesh draws these particles. A simulation-only host may lack a renderer.
   if(host.TryGetComponent<ParticleSystemRenderer>(out var renderer))renderer.enabled=false;
   var main=systemFx.main;
   main.playOnAwake=false;main.loop=true;main.useUnscaledTime=true;
   main.simulationSpace=ParticleSystemSimulationSpace.Local;
   main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
   main.startLifetime=new ParticleSystem.MinMaxCurve(4f,8f);
   main.startSpeed=0;main.startSize=new ParticleSystem.MinMaxCurve(7,24);
   var shape=systemFx.shape;shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Box;
   shape.scale=new Vector3(1560,820,1);
   var drift=systemFx.velocityOverLifetime;drift.enabled=true;drift.space=ParticleSystemSimulationSpace.Local;
   drift.x=new ParticleSystem.MinMaxCurve(-14,14);
   drift.y=new ParticleSystem.MinMaxCurve(13,46);
   drift.z=new ParticleSystem.MinMaxCurve(0,0);
  }
  public void ResetCloud(){
   configured=false;
   if(systemFx)systemFx.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
   count=0;SetVerticesDirty();
  }
  public void Configure(Color tint,int quality,bool battle){
   ResetCloud();
   onField=battle;
   if(!systemFx||quality==0)return;
   var main=systemFx.main;
   main.simulationSpeed=battle?.55f:1;
   main.maxParticles=battle?(quality==1?8:20):(quality==1?24:72);
   tint.a=battle?.13f:.54f;
   main.startColor=tint;
   var emission=systemFx.emission;
   emission.rateOverTime=main.maxParticles/6f;
   configured=true;
   if(isActiveAndEnabled)StartCloud();
  }
  void StartCloud(){
   systemFx.Play();systemFx.Emit(systemFx.main.maxParticles/2);
  }
  protected override void OnEnable(){
   base.OnEnable();
   if(configured&&systemFx)StartCloud();
  }
  public void Sample(float tension){
   if(!configured||!isActiveAndEnabled||!systemFx)return;
   var main=systemFx.main;
   pressureGain=Mathf.SmoothStep(0,1,tension);
   float speed=onField?.55f+.05f*pressureGain:1;
   if(!Mathf.Approximately(main.simulationSpeed,speed))main.simulationSpeed=speed;
   count=systemFx.GetParticles(buffer);
   SetVerticesDirty();
  }
  protected override void OnPopulateMesh(VertexHelper vh){
   vh.Clear();
   for(int i=0;i<count;i++){
    var item=buffer[i];
    Vector2 p=item.position;
    float life=1-item.remainingLifetime/item.startLifetime;
    // Stable seed selects depth even as the native particle buffer reorders.
    // Counteract vertical velocity for large, out-of-focus foreground lights.
    bool near=(item.randomSeed&3u)==0;
    float elapsed=item.startLifetime-item.remainingLifetime;
    if(near)p-=new Vector2(item.totalVelocity.x,item.totalVelocity.y)*(.72f*elapsed);
    float shimmer=.5f+.5f*Mathf.Sin(life*(near?6:16)+item.randomSeed%19u);
    float w=near?19+item.startSize*.75f:2+item.startSize*.19f;
    Color c=item.startColor;c.a*=Mathf.Clamp01(6*Mathf.Min(life,1-life));
    c.a*=near?.12f+.10f*shimmer:.6f+.72f*shimmer;
    if(onField){
     // Keep glints along the rails and soften them under Spirit stat labels.
     float rail=Mathf.Abs(p.y-35);
     float edge=Mathf.Max(Mathf.Abs(p.x)/628f,rail/285f);
     if(edge<.72f)continue;
     c.a*=Mathf.SmoothStep(0,1+.12f*pressureGain,(edge-.72f)*3.1f);
     w*=.78f;
    }
    Quad(vh,p,w,w,c);
    if(!near&&!onField&&item.startSize>17){
     Quad(vh,p,w*2.8f,w*2.8f,new Color(c.r,c.g,c.b,c.a*.27f));
     c.a*=.84f;
     Quad(vh,p,w*1.45f,2,c);Quad(vh,p,2,w*1.45f,c);
    }
   }
  }
  static void Quad(VertexHelper v,Vector2 p,float w,float h,Color c){
   int i=v.currentVertCount;
   v.AddVert(p+new Vector2(-w,-h),c,Vector2.zero);
   v.AddVert(p+new Vector2(-w,h),c,Vector2.up);
   v.AddVert(p+new Vector2(w,h),c,Vector2.one);
   v.AddVert(p+new Vector2(w,-h),c,Vector2.right);
   v.AddTriangle(i,i+1,i+2);v.AddTriangle(i,i+2,i+3);
  }
  protected override void OnDisable(){
   if(systemFx)systemFx.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
   count=0;base.OnDisable();
  }
 }
}
