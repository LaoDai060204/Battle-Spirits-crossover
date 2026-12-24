using UnityEngine;
using UnityEngine.UI;

namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  static readonly string[] ThemeNames={
   "Solar Forge","Tidal Engine","Violet Sanctum","Jade Horizon",
   "Dragon Circuit","Glacial Gate","Eclipse Choir","Verdant Canopy",
   "Ember Crown","Astral Tides","Amethyst Depths","Northern Lights"
  };
  static readonly int[] Palette={
   0xff6528,0x169fff,0x865aff,0x00dda4,0xf42751,0x42caff,
   0xa245ff,0x62ef70,0xff3934,0x386aff,0xda4deb,0x07eeb7
  };
  static Color ThemeColor(int id){
   int rgb=Palette[id];
   return new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
  }
  // Existing saved mat slots. RivalMat maps Yellow, Blue, Red, Purple, White, Green
  // to 8, 1, 4, 2, 11, 7 respectively. Banner dyes remain independent.
  static readonly int[] MatLights={
   0x40b9ae,0x477bd2,0x9462c8,0x41b59c,0xe45742,0x8ab6d4,
   0xad5cdb,0x38b37a,0xe2aa45,0x5060d1,0xb864b3,0xabc6df
  };
  static readonly int[] MatReflections={
   0x799bd0,0x70c7ed,0xd597ea,0xadd392,0xff996b,0xbbe2f2,
   0xe385c0,0x81e6c4,0xf5d699,0x8aa9ed,0xaba3ec,0x8eb9eb
  };
  static Color MatRGB(int rgb)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
  internal static Color MatColor(int id)=>MatRGB(MatLights[Mathf.Clamp(id,0,MatLights.Length-1)]);
  static readonly int MatClock=Shader.PropertyToID("_Clock");
  Material backgroundMaterial;
  RenderTexture backgroundFrame;
  RawImage surface,bloom,edgeShade;
  Texture2D edgeRamp;
  float tension;
  FacetBackdrop fallback;
  PlaymatDust motes;
  Animation breathing;
  AnimationClip breath;
  int theme=-1,detail=-1;
  bool inDuel;
  float nextDraw;

  void InitPlaymat(){
   var layer=Node(stage,"Live playmat",U("LiveBackdrop/Node_Live_playmat"));
   fallback=EnsureUI<FacetBackdrop>(Node(layer,"Facets",U("LiveBackdrop/Node_Facets")));
   fallback.raycastTarget=false;
   var shader=Resources.Load<Shader>("BSC/LivePlaymat");
   if(shader && shader.isSupported && SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGB32))
    {
     var preset=Resources.Load<Material>("BSC/PlaymatBase");
     backgroundMaterial=preset && preset.shader==shader ? new Material(preset) : new Material(shader);
    }
   surface=Img(layer,null,U("LiveBackdrop/Img_null"));
   surface.enabled=false;
   bloom=Img(layer,glow,U("LiveBackdrop/Img_glow"));
   breathing=bloom.gameObject.AddComponent<Animation>();
   breathing.playAutomatically=false;
   breath=new AnimationClip {legacy=true,wrapMode=WrapMode.Loop,name="Halo"};
   var curve=new AnimationCurve(new Keyframe(0,.78f),new Keyframe(3.6f,1.18f),new Keyframe(7.2f,.78f));
   breath.SetCurve("",typeof(Transform),"localScale.x",curve);
   breath.SetCurve("",typeof(Transform),"localScale.y",curve);
   breathing.AddClip(breath,breath.name);
   motes=EnsureUI<PlaymatDust>(Node(layer,"Stardust",U("LiveBackdrop/Node_Stardust")));
   motes.Init(glow);
   // One small alpha ramp under the HUD. Also works on the shader fallback.
   edgeRamp=Paint(256,144,(u,v)=>{
    // Center the clear area on the combat divider at y=414.
    float x=Mathf.Abs(2*u-1),y=Mathf.Abs(2*v-1.08f);
    float distance=Mathf.Sqrt(x*x+y*y-.72f*x*x*y*y);
    return new Color(1,1,1,Mathf.SmoothStep(0,1,(distance-.58f)/.48f));
   });
   edgeShade=Tile(layer,800,450,1600,900,Color.clear,edgeRamp);
   edgeShade.enabled=false;
  }

  void PlaymatSettings(){
   string mode=detail==0?"STATIC":detail==1?"LITE":"FULL";
   Btn("BACKGROUND   /   "+mode,U("Customization/Btn_BACKGROUND"),()=>{
    Set("backgroundQuality",(detail+1)%3);
    Refresh();
   });
  }

  void SetPlaymat(int id,bool battle){
   int q=Mathf.Clamp(Get("backgroundQuality",1),0,2);
   id=Mathf.Clamp(id,0,ThemeNames.Length-1);
   if(theme==id && detail==q && inDuel==battle)return;
   detail=q; theme=id; inDuel=battle;
   Color tone=ThemeColor(id),rim=ThemeColor((id+5)%Palette.Length);
   if(battle){
    tone=MatColor(id);
    rim=MatRGB(MatReflections[id]);
   }
   fallback.SetLighting(tone,rim,battle);
   motes.Configure(battle?Color.Lerp(rim,new Color32(185,235,251,255),.26f):rim,q,battle);
   edgeShade.enabled=battle;
   if(!battle)tension=0;
   else edgeShade.color=MatShade(tension);
   bloom.rectTransform.anchoredPosition=new Vector2(battle?800:470,-450);
   bloom.color=new Color(tone.r,tone.g,tone.b,battle?.021f:.18f);
   breathing.Stop();
   surface.color=battle?Color.Lerp(new Color(.76f,.83f,.89f),new Color(.74f,.81f,.9f),tension):White;
   fallback.color=surface.color;
   bloom.enabled=q>0;
   if(q>0)breathing.Play(breath.name);
   // Leaving STATIC must restart sample ticks even on the fallback path.
   nextDraw=0;
   if(!backgroundMaterial)return;
   int w=q==2?1280:q==1?800:960;
   if(!backgroundFrame || backgroundFrame.width!=w){
    DropFrame();
    backgroundFrame=new RenderTexture(w,w*9/16,0,RenderTextureFormat.ARGB32){
     name="Playmat",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,
     useMipMap=false,autoGenerateMips=false
    };
   }
   backgroundMaterial.SetFloat("_Theme",id);
   backgroundMaterial.SetFloat("_Field",battle?1:0);
   backgroundMaterial.SetColor("_Tone",tone);
   backgroundMaterial.SetColor("_Rim",Get("style0")==1?Gold:rim);
   TickPlaymat();
  }

  static Color MatShade(float t)=>Color.Lerp(new Color32(6,11,20,119),new Color32(6,10,19,181),t);
  void TickPlaymat(){
   if(theme<0)return;
   float now=Time.unscaledTime;
   if(inDuel){
    bool pressed=page=="Battle"&&duel!=null&&(duel.me.life<=2||duel.bot.life<=2);
    float nextTension=Mathf.MoveTowards(tension,pressed?1:0,Time.unscaledDeltaTime*(pressed?1.5f:1.25f));
    if(tension!=nextTension){
     tension=nextTension;
     edgeShade.color=MatShade(tension);
     surface.color=Color.Lerp(new Color(.76f,.83f,.89f),new Color(.74f,.81f,.9f),tension);
     fallback.color=surface.color;
    }
   }
   bool lost=backgroundFrame && !backgroundFrame.IsCreated();
   if(!lost && now<nextDraw)return;
   nextDraw=detail==0?float.PositiveInfinity:now+1f/(detail==1?20:30)-.0001f;
   if(detail!=0)motes.Sample(tension);
   if(!backgroundFrame||!backgroundMaterial)return;
   if(lost && !backgroundFrame.Create()){
    DropFrame();
    return;
   }
   backgroundMaterial.SetFloat(MatClock,detail==0?0:inDuel?now*.48f:now);
   var previous=RenderTexture.active;
   try { Graphics.Blit(Texture2D.whiteTexture,backgroundFrame,backgroundMaterial,0); }
   finally { RenderTexture.active=previous; }
   if(!surface.enabled){
    surface.texture=backgroundFrame;
    surface.enabled=true;
    fallback.enabled=false;
   }
  }

  void DropFrame(){
   if(surface){surface.enabled=false;surface.texture=null;}
   if(fallback)fallback.enabled=true;
   if(!backgroundFrame)return;
   backgroundFrame.Release();
   Destroy(backgroundFrame);
   backgroundFrame=null;
  }
  void ReleasePlaymat(){
   theme=-1;
   if(motes)motes.ResetCloud();
   if(breathing){breathing.Stop();if(breath)breathing.RemoveClip(breath);}
   DropFrame();
   if(backgroundMaterial)Destroy(backgroundMaterial);
   if(breath)Destroy(breath);
   if(edgeRamp)Destroy(edgeRamp);
  }
 }
}
