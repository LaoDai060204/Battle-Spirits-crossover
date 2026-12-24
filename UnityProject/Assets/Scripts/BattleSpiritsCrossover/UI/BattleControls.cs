using UnityEngine;
using System.Linq;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  void InPlayPrint(Piece u){
   int id=u.id;
   const float width=512;
   var panel=Node(root,"Inspection",U("Inspection/Node_Inspection",w:width));
   Box(panel,U("Inspection/Box",w:width+8),new Color(.02f,.02f,.03f,.83f)).raycastTarget=true;
   if(flipped)Sleeve(panel,duel.bot.field.Contains(u)||duel.bot.trash.Contains(u)?RivalSkin:Look("skin"),U("Inspection/Sleeve",w:width));
   else Inspector(panel,id,256,364,512,720);
   Btn("ZOOM ART",U("Inspection/Btn_ZOOM_ART"),()=>{
    var m=DetailPanel();Art(m,id,U("Inspection/Art"),true);
   },false,panel);
   Btn(flipped?"FRONT":"FLIP",U("Inspection/Btn_FRONT"),()=>{flipped=!flipped;Refresh();},false,panel);
   Btn("GLOSSARY",U("Inspection/Btn_GLOSSARY"),()=>{showTerms=!showTerms;Refresh();},showTerms,panel);
   Btn("×",U("Inspection/Btn",x:width-45),ClearPick,false,panel);
   if(showTerms){
    Box(panel,U("Inspection/Box__2",y:-144,w:width-12,h:144),Ink).raycastTarget=true;
    Tile(panel,256,252,500,3,Teal);
    Tile(panel,256,576,464,1,Border);
    Txt(panel,u.card.title,U("Inspection/Txt_ucardtitle",y:-144,w:width-36),Gold);
    var rules=Txt(panel,u.card.Rule+(duel.clubPlus&&!string.IsNullOrEmpty(u.card.clubText)?"\nCLUB+    "+u.card.clubText:""),
     U("Inspection/Txt_Abilityucard",y:-144,w:width-50,h:144),White);
    rules.alignment=TextAnchor.MiddleLeft;
    FitBattleRules(rules,18);
    Txt(panel,"BP   /   Battle power. Tied units both fall.\nLV   /   Level depends on cores assigned.\nREST   /   Cannot attack or block while exhausted.\nFLASH   /   Respond before or after a block.",U("Inspection/Txt_BP_Battle_power_Tied",w:width-38),Teal);
   }
  }
  // Use the authored text rectangle as a hard viewport. A long localized
  // effect can scroll independently without covering a command or phase tag.
  void FitBattleRules(UnityEngine.UI.Text text,int size){
   text.resizeTextForBestFit=false;text.fontSize=size;text.lineSpacing=1.1f;
   text.horizontalOverflow=HorizontalWrapMode.Wrap;
   text.raycastTarget=false;
   var rect=text.rectTransform;
   if(text.preferredHeight+4<=rect.rect.height)return;
   var at=rect.anchoredPosition;
   text.gameObject.SetActive(false);
   ReaderRules(rect.parent,text.text,Mathf.RoundToInt(at.x),Mathf.RoundToInt(-at.y),
    Mathf.FloorToInt(rect.rect.width),Mathf.FloorToInt(rect.rect.height));
  }
  string SkillLine(Piece u){
   switch(u.skill){
    case "challenge":return "A ready defender must block.";
    case "drain3":return u.high&&duel.active.depletedEnemy?"Direct hit deals +1 Life damage.":"Lv2 bonus requires depletion this turn.";
    case "sea":return "Once per turn, exhaust a rival and refresh a Spirit.";
    case "phoenix":return "At Lv2, can deal an extra Life hit after combat.";
    case "fang":return "Attack bonus +2000 BP. At Lv2, draw if holding 5 or fewer.";
    case "rush":case "mono":return u.high?"Lv2 attack bonus +2000 BP.":"Lv2 grants +2000 BP when attacking.";
    case "para":return "Lv2 attack can destroy a Spirit costing 5 or less.";
    case "max":return "Lv2 attack can destroy a Spirit costing 3 or less.";
    case "nurse":return "Lv2 drains an ordinary core. Draw if the target is depleted.";
    case "assassin":return "Lv2 can destroy a blocker costing up to 6 when defeated.";
    case "legacy":return "Draw a card when destroyed.";
    default:return "After a block, compare BP. Equal BP destroys both.";
   }
  }
  void EffectPanel(){
   var d=duel;var u=d.pending;
   bool stop=d.blocker!=null;
   var hue=d.flash?(d.priority==d.me?Gold:Red):Teal;
   var p=Node(root,"Current effect",U("EffectPanel/Node_Current_effect"));
   Box(p,U("EffectPanel/Box"),new Color(.83f,.95f,.94f));
   Box(p,U("EffectPanel/Box__2"),new Color(.09f,.09f,.095f,.97f));
   Tile(p,227,26,444,42,new Color(.02f,.24f,.21f));
   Tile(p,227,25,283,32,new Color(.04f,.48f,.41f),plate);
   Img(p,plate,U("EffectPanel/Img_plate"),Teal);
   Tile(p,227,372,444,50,new Color(.02f,.21f,.20f));
   Tile(p,227,398,444,2,Teal);
   Txt(p,stop?"EFFECT   /   BLOCK":"EFFECT   /   ATTACK",U("EffectPanel/Txt_EFFECT_BLOCK"),Ink);
   Txt(p,u.card.title,U("EffectPanel/Txt_ucardtitle"),Gold);
   Txt(p,d.Power+" BP",U("EffectPanel/Txt_BP"));
   Box(p,U("EffectPanel/Box__3"),Silver);
   string result=stop?d.blocker.card.title+"\n"+d.Defense+" BP\n"+(d.Power>d.Defense?"Attacker leads":d.Power==d.Defense?"Equal power":"Defender leads"):
    d.window==2?(d.Forced?"Block required": "Block or take Life damage")+"\n"+SkillLine(u):
    string.IsNullOrWhiteSpace(u.card.effect)?SkillLine(u):u.card.effect;
   var body=Txt(p,result,U("EffectPanel/Txt_result"),White);
   body.alignment=TextAnchor.UpperLeft;
   FitBattleRules(body,19);
   Tile(p,227,148,399,1,new Color(.83f,.95f,.94f,.32f));
   Tile(p,227,349,444,2,hue);
   Txt(p,d.flash?"FLASH    /    "+(d.priority==d.me?"YOUR MOVE":"CPU"):d.window==2?"DEFENSE":"RESOLVING",U("EffectPanel/Txt_FLASH"),hue);
  }
  Piece[] Options(bool blocking)=>blocking?duel.me.field.Where(duel.Ready).ToArray():duel.me.hand.Where(FlashPayable).Concat(duel.me.field.Where(duel.CanNest)).ToArray();
  bool hasResponse;
  void Reactions(bool blocking,Piece[] list){
   if(list.Length==0)return;
   candidate=CardRail.Index(candidate,list.Length);
   int at=System.Array.IndexOf(list,focus);
   if(at>=0)candidate=at;
   Box(root,U("Reactions/Box",h:-5),new Color(.07f,.07f,.074f,.95f)).raycastTarget=true;
   Box(root,U("Reactions/Box__2"),Teal);
   // The response tray covers the lower field edge while the player has priority.
   PriorityRim(622,true);
   Tile(root,686,639,284,31,new Color(.015f,.51f,.45f),plate);
   Tile(root,671,639,266,31,Teal,plate);
   Tile(root,1030,640,426,30,new Color(.01f,.28f,.24f),plate);
   Tile(root,1192,640,90,26,Teal,plate);
   Label(root,(candidate+1)+" / "+list.Length,1192,640,76,26,Ink,16,true);
   Txt(root,blocking?"CHOOSE A BLOCKER":"FLASH RESPONSE",U("Reactions/Txt_CHOOSE_A_BLOCKER",x:144,y:-2),White);
   int start=Mathf.Clamp(candidate-2,0,Mathf.Max(0,list.Length-5));
   int count=Mathf.Min(5,list.Length);
   for(int j=0;j<count;j++){
    int k=j+start;
    var u=list[k];float x=1030+(j-(count-1)*.5f)*144-52;
    bool selected=candidate==k;
    int drop=selected?0:9;
    // Keep the bottom trim above the command rail, including unselected cards.
    Box(root,U("Reactions/Box__3",x:x-5,y:drop,h:-drop-6),selected?Gold:Border);
    var reaction=Face(root,u.id,U("Reactions/Face",x:x,y:drop),false,()=>{candidate=k;Choose(u);});
    if(blocking&&reaction.TryGetComponent<Pulse>(out var hover))BindMath(hover,u);
    Tile(root,(int)x+52,671+drop,105,21,selected?Gold:Teal,plate);
    Label(root,duel.me.field.Contains(u)?"FIELD":"HAND",(int)x+52,671+drop,86,21,Ink,15,true);
    if(selected){
     int center=(int)x+52;
     var zoom=Tile(root,center,763,103,34,new Color(.01f,.025f,.05f,.96f),plate);
     zoom.name="Reaction Zoom";zoom.raycastTarget=true;
     var button=zoom.gameObject.AddComponent<UnityEngine.UI.Button>();
     button.targetGraphic=zoom;
     var tray=root;
     button.onClick.AddListener(()=>{
      if(!tray||tray!=root||busy||modal||choosing||transitioning||!duel.AwaitingPlayer||duel.PendingChoice)return;
      HideBattleHover();
      ReadPrint(u.id);
     });
     Label(root,"+  Zoom",center,763,95,30,White,18,true).raycastTarget=false;
     Tile(root,center,780,76,2,Gold);
    }
    Img(root,plate,U("Reactions/Img_plate",x:x),Ink);
    Txt(root,blocking?duel.me.BP(u)+" BP":duel.CanNest(u)?"REFRESH":"COST "+duel.me.Quote(u,true).fee,U("Reactions/Txt_BP",x:x),selected?Gold:White);
   }
   if(list.Length>1){
    Btn("<",U("Reactions/Btn"),()=>Cycle(list,-1));
    Btn(">",U("Reactions/Btn__2"),()=>Cycle(list,1));
   }
  }
  void Cycle(Piece[] list,int amount){
   candidate=CardRail.Index(candidate+amount,list.Length);
   focus=list[candidate];flipped=showTerms=false;Refresh();
  }
  void AttackPrompt(Piece source,int offset=0){
   var d=duel;
   void Commit(Piece target,bool skip){
    if(page!="Battle"||d!=duel||!d.AwaitingPlayer||d.PendingChoice||!d.CanAttack(source))return;
    Close();
    ResolveInput(()=>d.Declare(source,target,skip),()=>{PaceNext(.6f);ClearPick();});
   }
   if(!d.AttackOption(source)){Commit(null,false);return;}
   Close();var p=Panel();
   TargetBanner(p,"CLUB+    /    "+source.card.title);
   MediaLabel(p,source.card.clubText??"",800,207,1150,88,White);
   if(source.card.clubSkill=="attackBoost"){
    Mini(p,source.id,800,460,220);
    ActionKey(p,"APPLY BOOST",800,688,360,()=>Commit(null,false),true);
   }else{
    var targets=d.other.field.Where(x=>d.AttackTarget(source,x)).ToArray();
    int count=Mathf.Min(5,targets.Length-offset);
    for(int i=0;i<count;i++){
     var unit=targets[offset+i];int x=800+(2*i-count+1)*137;
     Tile(p,x,454,216,313,Gold);
     Mini(p,unit.id,x,454,210,()=>Commit(unit,false));
     MediaLabel(p,"#"+(1+d.other.field.IndexOf(unit))+"   "+d.other.BP(unit)+" BP",x,644,240,44,Teal);
    }
    if(offset>0)ActionKey(p,"PREVIOUS",368,767,245,()=>AttackPrompt(source,offset-5));
    if(offset+count<targets.Length)ActionKey(p,"NEXT",1225,767,245,()=>AttackPrompt(source,offset+5));
    var origin=Mini(p,source.id,135,142,104);
    if(!origin.TryGetComponent<CanvasGroup>(out var group))group=origin.gameObject.AddComponent<CanvasGroup>();
    if(group)group.blocksRaycasts=false;
    var ray=Node(p,"Attack target",U("Battle/Node_Attack_path")).GetComponent<AttackPath>();
    if(ray){
     ray.raycastTarget=false;ray.source=new Vector2(135,142);ray.hue=Gold;
     StartCoroutine(TrackTarget(ray,p));
    }
   }
   ActionKey(p,"SKIP",800,767,282,()=>Commit(null,true));
  }
  void ConfirmPass(bool flash,bool alternatives,System.Action commit){
   if(!alternatives||smoke||Get("confirmFlash",1)!=1){commit();return;}
   var panel=Panel();
   modalShade.color=new Color(.01f,.025f,.045f,.58f);
   Glass(panel,800,450,560,218);
   Tile(panel,800,342,558,2,Gold);
   Label(panel,flash?"PASS FLASH?":"END ATTACK STEP?",800,385,520,48,White,28,true);
   Label(panel,flash?"You still have a playable response.":"You still have a Spirit that can attack.",800,433,520,38,Teal,19);
   // Standard modal Back handles Esc and right-click without invoking the command.
   KeyButton(panel,"NO",677,506,208,52,()=>{if(panel&&panel==modal)Close();},true);
   KeyButton(panel,"YES",923,506,208,52,()=>{
    if(!panel||panel!=modal)return;
    Close();commit();
   });
  }
  void CommandButton(string text,UiPart slot,System.Action action,bool primary=false){
   var control=Btn(text,slot,action,primary);
   var metal=RequiredPart<MetalButton>(control);
   bool pass=text=="TAKE HIT"||text=="PASS FLASH";
   metal.trim=pass?new Color(.44f,.92f,.89f):new Color(.42f,.58f,.72f);
   metal.caption.fontStyle=FontStyle.Bold;
   metal.caption.resizeTextMaxSize=primary||pass?19:17;
   if(primary||pass){
    int w=Mathf.RoundToInt(slot.Width),h=Mathf.RoundToInt(slot.Height);
    var stripe=Tile(control,w/2,h/2,w-20,h-8,primary?new Color(.02f,.54f,.42f,.44f):new Color(.09f,.29f,.41f,.36f),plate);
    stripe.transform.SetAsFirstSibling();
    Tile(control,9,h/2,3,h-19,primary?Gold:Teal);
   }
   metal.Mark(primary);
  }
  void CommandStatus(string text,UiPart slot){
   var label=Txt(root,text,slot,new Color(.81f,.86f,.92f));
   label.raycastTarget=false;
   label.fontStyle=FontStyle.Bold;
   var background=Tile(label.transform,Mathf.RoundToInt(slot.Width/2),Mathf.RoundToInt(slot.Height/2),
    Mathf.RoundToInt(slot.Width),Mathf.RoundToInt(slot.Height),new Color(.12f,.17f,.24f,.94f),plate);
   var index=label.transform.GetSiblingIndex();
   background.transform.SetParent(root,true);
   background.transform.SetSiblingIndex(index);
  }
  void Commands(bool control,bool blocking,Piece[] list){
   var d=duel;var u=focus;
   Box(root,U("Commands/Box"),new Color(.018f,.042f,.075f,.99f)).raycastTarget=true;
   Box(root,U("Commands/Box__2"),control?Teal:Border);
   Tile(root,800,898,1600,3,Teal);
   CommandButton("MENU",U("Commands/Btn_MENU"),Pause);
   if(u!=null){
    CommandButton("ZOOM",U("Commands/Btn_ZOOM"),()=>ReadPrint(u.id));
    CommandButton("CLOSE",U("Commands/Btn_CLOSE"),ClearPick);
   }else CommandButton("SHOW SYMBOLS",U("Commands/Btn_SHOW_SYMBOLS"),()=>{symbols=!symbols;Refresh();},symbols);
   if(list!=null){
    var board=root;
    int window=d.window;
    bool Current()=>board&&board==root&&duel==d&&!modal&&!choosing&&!d.PendingChoice&&d.AwaitingPlayer&&d.window==window;
    CommandButton(hideTray?"OPTIONS":"VIEW FIELD",U("Commands/Btn_OPTIONS"),()=>{hideTray=!hideTray;ClearPick();});
    if(list.Length>0){
     // A card inspected before priority changed may be outside this tray.
     // Keep it readable without hiding the current legal response.
     var choice=u!=null&&System.Array.IndexOf(list,u)>=0?u:list[CardRail.Index(candidate,list.Length)];
     if(!hideTray||choice==u){
      CommandButton(blocking?"CONFIRM BLOCK":"USE FLASH",U("Commands/Btn_CONFIRM_BLOCK"),()=>{
       if(!Current())return;
       if(blocking){ResolveInput(()=>d.Defend(choice),()=>{PaceNext(.42f);ClearPick();});}
       else if(d.CanNest(choice))PickOne("FLASH   /   Refresh an Armored Fish",d.NestTargets(choice),target=>{if(d.NestFlash(choice,target)){PaceNext(0);ClearPick();}});
       else AskEffect(choice,true);
      },true);
     }
     if(!hideTray)CommandButton("SWITCH",U("Commands/Btn_SWITCH"),()=>Cycle(list,1));
    }
    if(!blocking||!d.Forced)CommandButton(blocking?"TAKE HIT":"PASS FLASH",U("Commands/Btn_TAKE_HIT"),()=>{
     if(!Current())return;
     ConfirmPass(true,!blocking&&list.Length>0,()=>{
      if(!Current())return;
      if(blocking)d.Defend(null);else d.Pass();
      PaceNext(.32f);ClearPick();
     });
    });
    return;
   }
   if(control&&d.window==0&&d.active==d.me&&d.AwaitingPlayer&&!d.PendingChoice){
    if(u!=null&&Payable(u))CommandButton("PLAY   /   "+(d.me.Quote(u,false).fee+u.card.Minimum),U("Commands/Btn_PLAY"),()=>AskEffect(u,false),true);
    else if(u!=null&&d.CanAttack(u))CommandButton("ATTACK",U("Commands/Btn_ATTACK"),()=>AttackPrompt(u),true);
    else if(u!=null&&!d.attack&&d.me.field.Contains(u)){
     if(d.ConversionTargets(u).Any())CommandButton("EX SYMBOL",U("Commands/Btn_RECYCLE"),()=>PickOne("ASTER   /   Convert a purple Spirit in Trash",d.ConversionTargets(u),target=>{if(d.ConvertSymbol(u,target))ClearPick();}),true);
     else if(d.CanRecycle(u))CommandButton("RECYCLE",U("Commands/Btn_RECYCLE"),()=>PickOne("RECYCLE   /   Send to deck bottom",d.ReefTargets(),target=>{if(d.Recycle(u,target))ClearPick();}),true);
     else if(d.CanChange(u))CommandButton("F-CHANGE",U("Commands/Btn_RECYCLE"),()=>ResolveInput(()=>d.ChangeForm(u),ClearPick),true);
     if(u.cores<u.card.MaxCores&&d.me.reserve>0)CommandButton("+ CORE",U("Commands/Btn_CORE"),()=>CoreOptions(u));
     if(u.cores>0)CommandButton(u.cores==u.card.Minimum?"RECALL":"- CORE",U("Commands/Btn_RECALL"),()=>RemoveCore(u));
    }else if(u!=null&&d.me.hand.Contains(u)){
     CommandStatus(d.attack?"Main Step only":d.me.field.Count>=20&&u.card.kind!="Magic"?"Field full":"Need "+(d.me.Quote(u,false).fee+u.card.Minimum)+" cores",U("Commands/Txt_Main_Step_only"));
    }else if(u==null)Txt(root,d.attack?"Choose a ready Spirit":"Select a card or drag it to your field",U("Commands/Txt_Choose_a_ready_Spirit"));
    CommandButton(d.turn==1?"END TURN":d.attack?"END ATTACK":"END MAIN",U("Commands/Btn_END_TURN"),()=>{
     int turn=d.turn;
     bool attack=d.attack;
     ConfirmPass(false,attack&&d.me.field.Any(d.CanAttack),()=>{
      if(page!="Battle"||d!=duel||turn!=d.turn||attack!=d.attack||d.window!=0||!d.AwaitingPlayer||d.PendingChoice)return;
      ResolveInput(()=>{if(d.turn==1||d.attack)d.End();else d.attack=true;},()=>{PaceNext(.48f);ClearPick();});
     });
    },true);
   }else CommandStatus(d.AwaitingBot?"CPU PLAYING":"RESOLVING",U("Commands/Txt_RESOLVING"));
  }
  System.Collections.IEnumerator Blink(UnityEngine.UI.Text warning){
   while(warning&&warning.isActiveAndEnabled){warning.color=Color.Lerp(Red,White,.20f+.20f*Mathf.Sin(Time.unscaledTime*6));yield return null;}
  }
  void CoreWindow(RectTransform p){
   Tile(p,800,415,916,420,White);
   Tile(p,800,415,908,412,new Color(.082f,.085f,.09f,.98f));
   Tile(p,800,235,911,52,Teal);
   Label(p,"CORE MANAGEMENT",800,235,706,48,Ink,25,true);
  }
  void RemoveCore(Piece u){
   if(u.cores>1&&duel.me.soulHost==u){
    var panel=Panel();
    CoreWindow(panel);
    MediaLabel(panel,"RETURN A CORE   /   "+u.card.title,800,302,1160,70,Gold);
    ActionKey(panel,"ORDINARY CORE",800,437,456,()=>{duel.Core(u,-1,true);Close();Refresh();});
    ActionKey(panel,"SOUL CORE",800,546,456,()=>{duel.Core(u,-1);Close();Refresh();},true);return;
   }
   if(u.cores!=u.card.Minimum){duel.Core(u,-1);Refresh();return;}
   var p=Panel();CoreWindow(p);var warn=Txt(p,"LAST CORE   /   Send "+u.card.title+" to Trash?",U("RemoveCore/Txt_Deplete"),Red);
   StartCoroutine(Blink(warn));
   Btn("CONFIRM",U("RemoveCore/Btn_CONFIRM"),()=>{if(duel.Core(u,-1))PlayCue(ClubCue.Core,.42f,.8f,screenX:locations.TryGetValue(u,out var position)?position.x:800f);ClearPick();},true,p);
  }
 }
}
