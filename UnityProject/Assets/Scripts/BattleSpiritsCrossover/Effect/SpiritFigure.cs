using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.UI;

namespace BattleSpiritsCrossover {
 public enum FigureMove { Summon, Idle, Attack, Guard }

 [Serializable] public class FigureLibrary {
  public FigureRecipe[] rigs;
  public static FigureLibrary Read(){
   var pack=Resources.Load<TextAsset>("BSC/Figurines");
   if(!pack)return null;
   using(var stream=new MemoryStream(Convert.FromBase64String(pack.text)))
   using(var unzip=new GZipStream(stream,CompressionMode.Decompress))
   using(var reader=new StreamReader(unzip))
    return JsonUtility.FromJson<FigureLibrary>(reader.ReadToEnd());
  }
 }

 [Serializable] public class FigureRecipe {
  [Serializable] public class Joint {
   public string name;
   public int parent;
   public float[] p;
   public int[] keys;
   public Vector3 Position=>new Vector3(p[0],p[1],p[2]);
   public Vector3 Sample(FigureMove move,float time){
    float k=Mathf.Clamp01(time)*12;
    int frame=Mathf.Min(11,(int)k);
    int i=((int)move*13+frame)*3;
    return Vector3.Lerp(new Vector3(keys[i],keys[i+1],keys[i+2]),
     new Vector3(keys[i+3],keys[i+4],keys[i+5]),k-frame)*.1f;
   }
  }
  public string code,form;
  public int bpm,contact,arc;
  public string[] colors;
  public Joint[] bones;
  public int[] parts;
  [NonSerialized] public Mesh cached;
  [NonSerialized] public Texture2D artwork;
  [NonSerialized] public Material finish;
  public Material Painted(Material source){
   if(!artwork)return source;
   if(!finish){
    finish=new Material(source){name=code+" / Card paint",mainTexture=artwork};
    finish.SetFloat("_Illustrated",1);
   }
   return finish;
  }
  [NonSerialized] public Bounds[] zones;
  [NonSerialized] public float baseWidth=.66f;

  public SkinnedMeshRenderer Assemble(GameObject obj,Material surface,Mesh shape){
   var joints=new Transform[bones.Length];
   for(int i=0;i<bones.Length;i++){
    var j=bones[i];
    var tr=joints[i]=new GameObject(j.name+"_"+i).transform;
    tr.SetParent(j.parent<0?obj.transform:joints[j.parent],false);
    tr.localPosition=j.Position-(j.parent<0?Vector3.zero:bones[j.parent].Position);
   }
   var skin=obj.AddComponent<SkinnedMeshRenderer>();
   skin.bones=joints;skin.rootBone=joints[0];skin.sharedMesh=shape;
   skin.sharedMaterial=surface;
   skin.updateWhenOffscreen=true;
   skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   skin.receiveShadows=false;
   return skin;
  }

  // One indexed skinned mesh. Closed latitude bands and two shared poles per
  // armour piece keep the inside hidden from all angles including the back.
  public Mesh Build(){
   var sculpt=Resources.Load<TextAsset>("BSC/Sculpt/"+code);
   var paintTexture=Resources.Load<Texture2D>("BSC/Models/"+code);
   if(sculpt&&paintTexture){
    var result=SculptMesh.Read(this,sculpt);
    artwork=paintTexture;
    return result;
   }
   Debug.LogWarning("Missing sculpt or texture for "+code+". Loading original rig.");

   var verts=new List<Vector3>();
   var faces=new List<int>();
   var weights=new List<BoneWeight>();
   var paint=new List<Color32>();
   var palette=new Color[colors.Length];
   for(int i=0;i<colors.Length;i++)ColorUtility.TryParseHtmlString("#"+colors[i],out palette[i]);
   const int n=12;
   for(int i=0;i<parts.Length;i+=12){
    int bone=parts[i]/1000;
    Color32 color=palette[parts[i+1]/1000];
    var weight=new BoneWeight{boneIndex0=bone,weight0=1};
    Vector3 a=new Vector3(parts[i+2],parts[i+3],parts[i+4])*.001f;
    Vector3 b=new Vector3(parts[i+5],parts[i+6],parts[i+7])*.001f;
    // A raised triangular panel with a shallow ridge on both sides.
    // Independent face vertices keep armour creases sharp after RecalculateNormals.
    if(parts[i+11]==2000){
     Vector3 c=new Vector3(parts[i+8],parts[i+9],parts[i+10])*.001f;
     Vector3 axis=Vector3.Cross(b-a,c-a);
     if(axis.sqrMagnitude<1e-14f)continue;
     Vector3 mid=(a+b+c)/3f,offset=axis.normalized*Mathf.Min(.038f,Mathf.Sqrt(axis.magnitude)*.12f);
     void Panel(Vector3 u,Vector3 v,Vector3 apex){
      int start=verts.Count;
      verts.Add(u);verts.Add(v);verts.Add(apex);
      for(int j=0;j<3;j++){faces.Add(start+j);weights.Add(weight);paint.Add(color);}
     }
     Panel(a,b,mid+offset);Panel(b,c,mid+offset);Panel(c,a,mid+offset);
     Panel(b,a,mid-offset);Panel(c,b,mid-offset);Panel(a,c,mid-offset);
     continue;
    }
    bool rod=parts[i+11]!=0;
    Quaternion q=rod?Quaternion.FromToRotation(Vector3.up,b-a):Quaternion.identity;
    int rings=rod?2:7;
    int first=verts.Count;
    void Add(Vector3 p){verts.Add(p);weights.Add(weight);paint.Add(color);}
    void Tri(int x,int y,int z){faces.Add(x);faces.Add(y);faces.Add(z);}
    Add(rod?a-q*Vector3.up*.012f:a-Vector3.up*b.y);
    for(int j=0;j<rings;j++){
     float angle=(j+1)*Mathf.PI/(rings+1);
     float r=rod?Mathf.Max(.004f,parts[i+8+j]*.001f):Mathf.Sin(angle);
     for(int k=0;k<n;k++){
      float u=k*2*Mathf.PI/n;
      float x=r*Mathf.Cos(u),z=r*Mathf.Sin(u);
      Add(rod?(j==0?a:b)+q*new Vector3(x,0,z*parts[i+10]*.001f):
       a+new Vector3(b.x*x,-Mathf.Cos(angle)*b.y,b.z*z));
      int m=first+1+j*n+k,next=first+1+j*n+(k+1)%n;
      if(j==0)Tri(first,m,next);
      else {Tri(m-n,m,next);Tri(m-n,next,next-n);}
      if(j==rings-1)Tri(first+1+rings*n,next,m);
     }
    }
    Add(rod?b+q*Vector3.up*.012f:a+Vector3.up*b.y);
   }
   zones=new Bounds[bones.Length];
   var used=new bool[bones.Length];
   for(int i=0;i<verts.Count;i++){
    int j=weights[i].boneIndex0;
    var point=verts[i]-bones[j].Position;
    if(!used[j])zones[j]=new Bounds(point,Vector3.zero);
    else zones[j].Encapsulate(point);
    used[j]=true;
   }
   var mesh=new Mesh{name=code+" • "+form};
   var binds=new Matrix4x4[bones.Length];
   for(int i=0;i<binds.Length;i++)binds[i]=Matrix4x4.Translate(-bones[i].Position);
   mesh.SetVertices(verts);mesh.SetTriangles(faces,0);mesh.SetColors(paint);
   mesh.bindposes=binds;mesh.boneWeights=weights.ToArray();
   mesh.RecalculateNormals();mesh.RecalculateBounds();
   return mesh;
  }
 }

 // Isolated orthographic stages feed the existing masked UI. Only the stage
 // being captured is active; the camera and immutable meshes are shared.
 [RequireComponent(typeof(RawImage))]
 [DefaultExecutionOrder(100)]
 public sealed class SpiritFigure:MonoBehaviour {
  static Dictionary<string,FigureRecipe> recipes;
  static Material enamel;
  static Camera lens;
  FigureRecipe recipe;
  GameObject actor;
  Transform[] joints;
  RenderTexture output;
  RawImage display;
  bool dirty;
  SkinnedMeshRenderer skin;
  public bool Airborne {get;private set;}
  public float Footprint {get;private set;}
  public void LightStage(Color hue,bool exhausted){
   if(!skin)return;
   var finish=skin.sharedMaterial;
   if(!finish||!finish.HasProperty("_EdgeColor"))return;
   var props=new MaterialPropertyBlock();
   props.SetColor("_EdgeColor",hue);
   props.SetFloat("_Rest",exhausted?1:0);
   skin.SetPropertyBlock(props);
   dirty=true;
  }
  static Shader StageShader(){
   var stage=Resources.Load<Shader>("BSCSpiritStage");
   return stage&&stage.isSupported?stage:Resources.Load<Shader>("BSC/Enamel");
  }
  float showAt=-1;
  int lastFrame=-1;
  public void Turntable(float delay){
   showAt=Time.unscaledTime+delay;
   lastFrame=-1;
   if(display)display.enabled=false;
  }
  void Update(){
   if(showAt<0||Time.unscaledTime<showAt)return;
   float elapsed=Time.unscaledTime-showAt;
   int frame=(int)(elapsed*30);
   if(lastFrame==frame)return;
   lastFrame=frame;
   if(!actor||!display)return;
   display.enabled=true;
   Play(FigureMove.Idle,Mathf.Repeat(elapsed/Period,1));
   actor.transform.rotation=Quaternion.Euler(-4,elapsed*36,0);
  }
  public float Contact=>recipe.contact>0?recipe.contact/12f:.75f;
  public float Arc=>recipe.arc;
  public float Period=>60f/recipe.bpm;
  public static void Release(){
   if(lens)Destroy(lens.gameObject);
   if(enamel)Destroy(enamel);
   if(recipes!=null)foreach(var r in recipes.Values){if(r.cached)Destroy(r.cached);if(r.finish)Destroy(r.finish);}
   lens=null;enamel=null;recipes=null;warnings.Clear();failed.Clear();
  }
  static readonly HashSet<string> warnings=new HashSet<string>();
  static SpiritFigure Unavailable(string reason){
   if(warnings.Add(reason))Debug.LogWarning("BSC Spirit 3D unavailable. Using card: "+reason);
   return null;
  }
  public static SpiritFigure Attach(RawImage image,string code,bool field,bool lite){
   if(!Ready(code))return null;
   try{return CreateFigure(image,code,field,lite);}
   catch(Exception e){
    if(image.TryGetComponent<SpiritFigure>(out var broken)){broken.enabled=false;broken.ReleaseInstance();Destroy(broken);}
    failed.Add(code);
    return Unavailable(code+" "+e.Message);
   }
  }
  static readonly HashSet<string> failed=new HashSet<string>();
  public static bool Ready(string code){
   if(failed.Contains(code))return false;
   try{
    if(recipes==null){
     var data=FigureLibrary.Read();
     var loaded=new Dictionary<string,FigureRecipe>();
     if(data?.rigs!=null)foreach(var item in data.rigs)
      if(item!=null&&!string.IsNullOrEmpty(item.code))loaded[item.code]=item;
     recipes=loaded;
    }
    if(!recipes.TryGetValue(code,out var r))throw new InvalidDataException("missing recipe");
    if(r.cached)return true;
    var shader=StageShader();
    if(!shader||!shader.isSupported||!SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGB32))
     throw new InvalidOperationException("unsupported 3D rendering");
    if(!Resources.Load<TextAsset>("BSC/Sculpt/"+code)||!Resources.Load<Texture2D>("BSC/Models/"+code))
     throw new InvalidDataException("missing sculpt or paint");
    r.cached=r.Build();
    if(!r.cached||r.bones==null||r.bones.Length==0||r.bpm<=0)throw new InvalidDataException("invalid rig");
    return true;
   }catch(Exception e){
    if(recipes==null)recipes=new Dictionary<string,FigureRecipe>();
    failed.Add(code);Unavailable(code+" "+e.Message);return false;
   }
  }
  static SpiritFigure CreateFigure(RawImage image,string code,bool field,bool lite){
   var r=recipes[code];
   if(!enamel){
    var shader=StageShader();
    if(!shader||!shader.isSupported)return Unavailable("BSC/Enamel missing or unsupported");
    enamel=new Material(shader);
   }
   if(!lens){
    lens=new GameObject("Miniature camera").AddComponent<Camera>();
    lens.enabled=false;lens.orthographic=true;lens.nearClipPlane=.1f;lens.farClipPlane=12;
    lens.clearFlags=CameraClearFlags.SolidColor;lens.backgroundColor=Color.clear;
    lens.cullingMask=1<<30;lens.allowHDR=false;lens.aspect=1f;lens.useOcclusionCulling=false;
    lens.transform.position=new Vector3(0,-100,0);
   }
   int size=field?(lite?192:384):(lite?384:1024);
   var fig=image.gameObject.AddComponent<SpiritFigure>();
   fig.display=image;
   var target=fig.output=new RenderTexture(size,size,24,RenderTextureFormat.ARGB32);
   if(!target.Create()){
    throw new InvalidOperationException("render target allocation failed");
   }
   fig.recipe=r;
   fig.actor=new GameObject(code){layer=30};
   fig.actor.SetActive(false);
   fig.skin=r.Assemble(fig.actor,r.Painted(enamel),r.cached);
   fig.joints=fig.skin.bones;
   fig.Airborne=r.form=="comet"||r.form=="eye";
   foreach(var joint in r.bones)if(joint.name=="Wing")fig.Airborne=true;
   fig.Footprint=r.baseWidth;
   fig.output.filterMode=FilterMode.Bilinear;
   image.texture=fig.output;
   fig.Play(FigureMove.Idle,0);
   return fig;
  }
  public void Play(FigureMove move,float t){
   for(int i=0;i<joints.Length;i++)
    joints[i].localRotation=Quaternion.Euler(recipe.bones[i].Sample(move,t));
   float facing=recipe.form=="turbo"?60:recipe.form=="drill"||recipe.form=="shark"?44:20;
   float turn=Mathf.Sin(t*Mathf.PI*2);
   actor.transform.rotation=recipe.artwork
    ? Quaternion.Euler(-2,turn*(move==FigureMove.Idle?5:12),0)
    : Quaternion.Euler(-6,facing+turn*9,0);
   dirty=true;
  }
  void LateUpdate(){
   if(!lens||!actor||!display||!display.enabled||!output)return;
   if(!output.IsCreated()){
    if(!output.Create())return;
   }else if(!dirty)return;
   // Fit the actual articulated bounds, including rotated wing tips.
   actor.transform.position=Vector3.zero;
   Bounds bounds=new Bounds(joints[0].position,Vector3.zero);
   for(int i=0;i<joints.Length;i++){
    var m=joints[i].localToWorldMatrix;
    var b=recipe.zones[i];
    Vector3 c=m.MultiplyPoint3x4(b.center),e=b.extents;
    float x=Mathf.Abs(m.m00)*e.x+Mathf.Abs(m.m01)*e.y+Mathf.Abs(m.m02)*e.z;
    float y=Mathf.Abs(m.m10)*e.x+Mathf.Abs(m.m11)*e.y+Mathf.Abs(m.m12)*e.z;
    bounds.Encapsulate(c+new Vector3(x,y,0));
    bounds.Encapsulate(c-new Vector3(x,y,0));
   }
   lens.orthographicSize=Mathf.Max(bounds.extents.x,bounds.extents.y)*1.045f;
   actor.transform.position=lens.transform.position+Vector3.forward*6-bounds.center;
   actor.SetActive(true);
   lens.targetTexture=output;
   try{lens.Render();dirty=false;}
   finally{lens.targetTexture=null;actor.SetActive(false);}
  }
  void OnDestroy()=>ReleaseInstance();
  void ReleaseInstance(){
   if(actor)Destroy(actor);
   actor=null;
   if(display&&display.texture==output)display.texture=null;
   if(output){output.Release();Destroy(output);}
   output=null;
  }
 }
}
