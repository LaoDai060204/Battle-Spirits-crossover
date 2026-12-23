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
   0x38d6c2,0x327dea,0xa166df,0x37c6a1,0xf35b32,0x8dc8ec,
   0xc353f6,0x25c478,0xfac34e,0x435deb,0xd15ac6,0xc9ddec
  };
  static readonly int[] MatReflections={
   0x6595d9,0x57d9ff,0xeeaff6,0xb6ee91,0xffb15c,0xcef5ff,
   0xf582ce,0x94ffdf,0xffeeb6,0x8dafff,0xb0a4ff,0x90ccff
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
   fallback=Node(layer,"Facets",U("LiveBackdrop/Node_Facets")).gameObject.GetComponent<FacetBackdrop>();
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
   motes=Node(layer,"Stardust",U("LiveBackdrop/Node_Stardust")).gameObject.GetComponent<PlaymatDust>();
   motes.Init(glow);
   // One small alpha ramp under the HUD. Also works on the shader fallback.
   edgeRamp=Paint(256,144,(u,v)=>{
    float x=Mathf.Abs(2*u-1),y=Mathf.Abs(2*v-1);
    float distance=Mathf.Max(x,y)+.13f*Mathf.Min(x,y);
    return new Color(1,1,1,Mathf.SmoothStep(0,1,(distance-.73f)/.37f));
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
   if(!battle){tension=0;edgeShade.enabled=false;}
   bloom.rectTransform.anchoredPosition=new Vector2(battle?800:470,-450);
   bloom.color=new Color(tone.r,tone.g,tone.b,battle?.048f:.18f);
   breathing.Stop();
   surface.color=battle?Color.Lerp(new Color(.83f,.87f,.91f),new Color(.73f,.84f,.97f),tension):White;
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

  void TickPlaymat(){
   if(theme<0)return;
   float now=Time.unscaledTime;
   if(inDuel){
    bool pressed=page=="Battle"&&duel!=null&&(duel.me.life<=2||duel.bot.life<=2);
    float nextTension=Mathf.MoveTowards(tension,pressed?1:0,Time.unscaledDeltaTime*3);
    if(tension!=nextTension){
     tension=nextTension;
     edgeShade.enabled=tension>0;
     edgeShade.color=Color.Lerp(new Color32(11,18,32,0),new Color32(11,18,32,148),tension);
     surface.color=Color.Lerp(new Color(.83f,.87f,.91f),new Color(.73f,.84f,.97f),tension);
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
   backgroundMaterial.SetFloat(MatClock,detail==0?0:now);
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
