using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  [System.Serializable] sealed class DeckExchange {
   public int version=0;
   public string key="";
   public string[] cards=System.Array.Empty<string>();
  }
  string EncodeExchange(){
   int[] deck=decks[side];
   return JsonUtility.ToJson(new DeckExchange{version=1,key=db.cards[Key()].code,
    cards=Enumerable.Range(0,deck.Length).SelectMany(i=>Enumerable.Repeat(db.cards[i].code,deck[i])).ToArray()});
  }
  string DecodeExchange(string text,out int[] deck,out int key){
   deck=new int[db.cards.Length];key=-1;
   if(string.IsNullOrWhiteSpace(text)||text.Length>8192)return "Clipboard empty or longer than 8192 characters";
   text=text.Trim();
   if(text.All(c=>c>='0'&&c<='3')){
    if(text.Length!=deck.Length&&text.Length!=61)return "Wrong legacy code length";
    for(int i=0;i<text.Length;i++)deck[i]=text[i]-'0';
   }else{
    // Keep truncated, embedded-NUL and deeply nested payloads out of the native reader.
    if(text[0]!='{'||text[text.Length-1]!='}'||text.IndexOf('\0')>=0)return "Malformed deck JSON";
    int depth=0;bool quoted=false;
    for(int i=0;i<text.Length;i++){
     char ch=text[i];
     if(quoted&&ch=='\\'){i++;continue;}
     if(ch=='"')quoted=!quoted;
     if(quoted)continue;
     if(ch=='{'||ch=='[')depth++;
     if(ch=='}'||ch==']')depth--;
     if(depth>2||depth<0||(depth==0&&i!=text.Length-1))return "Malformed deck JSON";
    }
    if(quoted||depth!=0)return "Malformed deck JSON";
    DeckExchange data;
    try{data=JsonUtility.FromJson<DeckExchange>(text);}
    catch(System.Exception){return "Malformed deck JSON";}
    if(data==null||data.version!=1||data.cards==null)return "Expected version 1 and a cards array";
    if(data.cards.Length<40||data.cards.Length>60)return "Use 40 to 60 cards";
    foreach(var code in data.cards){
     int id=System.Array.FindIndex(db.cards,c=>c.code==code);
     if(id<0)return Plain(code,48)?"Unknown card "+code:"Missing or invalid card code";
     if(++deck[id]>3)return "Maximum 3 copies of "+code;
    }
    if(!string.IsNullOrEmpty(data.key)){
     key=System.Array.FindIndex(db.cards,c=>c.code==data.key);
     if(key<0||deck[key]==0)return "Key card missing from recipe";
    }
   }
   if(!db.Legal(deck))return deck.Sum()<40||deck.Sum()>60?"Use 40 to 60 cards":"Maximum 3 copies per title";
   for(int i=0;i<deck.Length;i++)if(deck[i]>Owned(i))return "Not enough copies of "+db.cards[i].code;
   return "";
  }
  void ExportRecipe(){
   if(Key()<0){RecipeError("Add cards before exporting");return;}
   try{GUIUtility.systemCopyBuffer=EncodeExchange();}
   catch(System.Exception){RecipeError("Could not copy deck JSON");return;}
   StartCoroutine(DeckNotice("JSON COPIED",null));
  }
  void ImportRecipe(){
   string text;
   try{text=GUIUtility.systemCopyBuffer;}
   catch(System.Exception){RecipeError("Could not read clipboard");return;}
   ApplyRecipe(text);
  }
  void RecipeError(string message)=>StartCoroutine(DeckNotice(message,null,true));
  bool ApplyRecipe(string text){
   string error=DecodeExchange(text,out int[] deck,out int key);
   if(error!=""){RecipeError(error);return false;}
   decks[side]=deck;BeginEdit();
   if(key>=0&&key!=draftKey){pick=draftKey=key;Refresh();}
   StartCoroutine(DeckNotice("JSON OR CODE LOADED    /    SAVE TO KEEP",null));
   return true;
  }
  void BindDeckLibrary(){
   DeckAnalysis(decks[side],Key(),528,879,993);
   KeyButton(root,"MANAGE",1343,792,361,54,ManageRecipes);
  }
  void ManageRecipes(){
   var p=Panel();
   Heading(p,"MANAGE   /   "+DeckLabel(side),800,147,830);
   Glass(p,800,448,1148,480);
   var input=Tile(p,669,290,714,52,White);
   input.raycastTarget=true;
   var name=EnsureUI<InputField>(input);
   name.targetGraphic=input;
   var value=Label(input.transform,"",357,26,680,44,Ink,22,true);
   value.raycastTarget=false;value.supportRichText=false;
   name.textComponent=value;name.characterLimit=24;name.lineType=InputField.LineType.SingleLine;
   name.text=DeckLabel(side);
   var message=Label(p,"Clone replaces a slot only after confirmation.",800,630,1040,46,Teal,19,true);
   KeyButton(p,"RENAME",1160,290,219,52,()=>{
    string title=name.text.Trim();
    if(!Plain(title,24)){message.text="Use 1 to 24 plain characters.";return;}
    if(!smoke){PlayerPrefs.SetString("club1.alias."+side,title);PlayerPrefs.Save();}
    Close();Refresh();StartCoroutine(DeckNotice("RENAMED",null));
   });
   Label(p,"CLONE TO",800,364,840,40,Teal,18,true);
   for(int i=0,n=0;i<decks.Length;i++){
    if(i==side)continue;
    int slot=i;
    KeyButton(p,DeckLabel(i),471+329*n++,427,310,57,()=>ConfirmRecipe(slot,false));
   }
   KeyButton(p,"COPY JSON",471,536,310,50,()=>{if(!p||modal!=p)return;Close();ExportRecipe();});
   KeyButton(p,"IMPORT",800,536,310,50,()=>{if(!p||modal!=p)return;Close();ImportRecipe();});
   KeyButton(p,"DELETE",1129,536,310,50,()=>ConfirmRecipe(side,true));
  }
  void ConfirmRecipe(int slot,bool reset){
   var panel=Panel();
   Heading(panel,reset?"DELETE SAVED DECK":"CLONE DECK",800,260,660);
   Label(panel,(reset?"Restore the starter recipe in ":"Replace ")+DeckLabel(slot)+
    (reset?"?":" with a copy of "+DeckLabel(side)+"?"),800,375,1250,56,White,24,true);
   Label(panel,"The current recipe will be overwritten. Collection and cosmetics are kept.",800,440,1170,46,Teal,19);
   KeyButton(panel,"CANCEL",589,574,356,57,ManageRecipes);
   KeyButton(panel,"CONFIRM",1011,574,356,57,()=>{
    if(!panel||modal!=panel)return;
    int[] recipe=reset?db.Recipe(slot):(int[])decks[side].Clone();
    if(!db.Legal(recipe)||recipe.Where((n,i)=>n>Owned(i)).Any()){
     Notice("Only legal, owned decks can replace a slot");return;
    }
    int key=reset?keys[slot]:Key();
    if(!smoke){
     if(!files.Write("Deck/"+DeckFile.Names[slot]+".bscdeck",DeckFile.Encode(db,recipe))){
      Notice("Deck folder is read-only");return;
     }
     PlayerPrefs.SetString("club1.deck"+slot,string.Concat(recipe));
     if(reset)PlayerPrefs.DeleteKey("club1.alias."+slot);
     else{
      string title=DeckLabel(side);
      PlayerPrefs.SetString("club1.alias."+slot,title.Substring(0,Mathf.Min(title.Length,19))+" COPY");
     }
     Set("key"+slot,key);
    }
    decks[slot]=recipe;side=slot;Set("side",slot);Close();Refresh();
    StartCoroutine(DeckNotice(reset?"STARTER RESTORED":"DECK CLONED",null));
   },true);
  }
  int quantityId=-1;
  bool quantityShelf;
  float nextDeckAdd;
  bool InputLocked(int delta)=>page!="Edit"||busy||modal||filterPopup||transitioning||
   (delta>0&&Time.unscaledTime<nextDeckAdd);
  string AddLimit(int[] d,int id){
   if(d.Sum()>=60)return "DECK FULL 60";
   int copies=0;
   for(int n=0;n<d.Length;n++)if(db.cards[n].title==db.cards[id].title)copies+=d[n];
   if(copies>=3)return "MAX 3";
   if(d[id]>=Owned(id))return "NOT OWNED";
   return "";
  }
  bool MayChange(int id,int delta)=>delta==-1?decks[side][id]>0:delta==1&&AddLimit(decks[side],id)=="";
  void FillOwnedDeck(){
   if(InputLocked(1))return;
   var draft=(int[])decks[side].Clone();
   int need=40-draft.Sum();
   if(need<=0)return;
   if(draft.Where((copies,id)=>copies>Owned(id)).Any()){
    StartCoroutine(DeckNotice("REMOVE UNOWNED COPIES BEFORE AUTO",null));return;
   }
   // Complete the current list in one undoable step, favoring starter cards.
   foreach(int id in Enumerable.Range(0,draft.Length)
    .OrderByDescending(i=>db.cards[i].side==side).ThenBy(i=>db.cards[i].cost)){
    while(need>0&&AddLimit(draft,id)==""){draft[id]++;need--;}
    if(need==0)break;
   }
   if(need>0||!db.Legal(draft)){StartCoroutine(DeckNotice("NOT ENOUGH ELIGIBLE CARDS",null));return;}
   Checkpoint();decks[side]=draft;nextDeckAdd=Time.unscaledTime+.18f;
   Refresh();StartCoroutine(DeckNotice("AUTO   /   40 CARDS",null));
  }
  System.Collections.IEnumerator DeckNotice(string text,RectTransform face,bool error=false){
   bool editing=error||page=="Edit";
   int width=editing?676:304;
   var notice=Tile(root,editing?1018:1344,828,width,36,Footer).rectTransform;
   notice.name="Deck notice";
   Label(notice,text,width/2,18,width-20,34,error?new Color32(255,133,120,255):Teal,16,true).supportRichText=false;
   var fade=EnsureUI<CanvasGroup>(notice);fade.blocksRaycasts=false;
   RawImage highlight=null;
   if(face)highlight=Tile(face,(int)(face.rect.width/2),(int)(face.rect.height/2),(int)face.rect.width,(int)face.rect.height,Teal);
   for(float t=0;notice&&fade&&t<1.4f;t+=Time.unscaledDeltaTime){
    fade.alpha=Mathf.Clamp01((1.4f-t)*4);
    if(highlight){
     highlight.color=new Color(Teal.r,Teal.g,Teal.b,.4f*Mathf.Clamp01(1-t*2.6f));
    }
    yield return null;
   }
   if(highlight)Destroy(highlight.gameObject);
   if(notice)Destroy(notice.gameObject);
  }
  void ChangeCopies(int id,int delta){
   if(InputLocked(delta))return;
   if(!MayChange(id,delta)){
    if(!classic)Refresh();
    StartCoroutine(DeckNotice(delta<0?"NO COPIES IN DECK":AddLimit(decks[side],id),null));
    return;
   }
   // Suppress the second click on a freshly rebuilt tile, even if the
   // collection has shifted underneath it. Reversing the edit stays instant.
   nextDeckAdd=delta>0?Time.unscaledTime+.18f:0;
   Checkpoint();pick=id;
   decks[side][id]+=delta;
   if(classic)deckPos=id;
   if(decks[side][id]==0&&!quantityShelf)quantityId=-1;
   Refresh();
   if(!classic){
    var tile=root.Find("Active Deck/Deck "+db.cards[id].code) as RectTransform;
    StartCoroutine(DeckNotice((delta>0?"+1   ":"-1   ")+db.cards[id].title,tile));
   }
  }
  RectTransform QuantityButtons(Transform parent,int id,int x,int y,bool inline=false){
   var group=(RectTransform)new GameObject("Quantity",typeof(RectTransform)).transform;
   group.SetParent(parent,false);
   // The rail uses a wider action strip. Keep the compact preview controls
   // and the +/- object names used by keyboard-free automation.
   int half=inline?86:26;
   PlaceUI(group,x,y,half*2,30);
   if(inline){
    Tile(group,half,1,half*2,2,Gold);
    Tile(group,half,-3,14,5,Gold);
   }
   void ButtonFor(int delta,int center){
    bool enabled=MayChange(id,delta);
    var button=PlaceUI(Btn(delta<0?"-":"+",U("Edit/Btn_ADD"),()=>ChangeCopies(id,delta),delta>0&&enabled,group),center,15,half-4,30);
    var caption=button.Find("Caption").GetComponent<Text>();
    caption.rectTransform.anchorMin=Vector2.zero;caption.rectTransform.anchorMax=Vector2.one;
    caption.rectTransform.offsetMin=caption.rectTransform.offsetMax=Vector2.zero;
    caption.resizeTextForBestFit=false;caption.fontSize=inline?14:24;
    if(inline)caption.text=delta<0?"- REMOVE":"+ ADD";
    caption.alignment=TextAnchor.MiddleCenter;
    button.GetComponent<Button>().interactable=enabled;
    // A secondary click here must never discard the unsaved deck via Arena.Back.
    var pulse=button.GetComponent<Pulse>();
    if(pulse)pulse.right=()=>{if(!busy&&!modal&&!transitioning)Inspect(id);};
    if(!enabled){
     var fade=EnsureUI<CanvasGroup>(button);
     fade.alpha=.36f;
     if(delta>0){
      string reason=AddLimit(decks[side],id);
      if(inline){
       caption.text=reason;caption.fontSize=11;
       fade.alpha=.84f;
      }else{
       // The narrow preview button cannot fit a whole reason. Pin it
       // immediately below both controls, just above the footer.
       Label(group,reason,half,34,70,12,White,9,true);
      }
     }
    }
   }
   ButtonFor(-1,half/2);ButtonFor(1,half+half/2);
   return group;
  }
 }
}
