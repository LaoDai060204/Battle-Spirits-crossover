using System.Collections;
using UnityEngine;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  RectTransform outgoing;
  CanvasGroup outgoingGroup,incomingGroup;
  Vector2 pageHome,departureHome;
  float pageStart,pageDuration,pageShift;
  bool transitioning;
  void RevealPage(bool returning){
   incomingGroup=EnsureUI<CanvasGroup>(root);
   pageHome=root.anchoredPosition;
   if(outgoing)departureHome=outgoing.anchoredPosition;
   pageStart=Time.unscaledTime;
   pageDuration=Get("pace",1)==2?.18f:.21f;
   pageShift=returning?-18:18;
   transitioning=true;
   BlendPage(1);
  }
  void TickPageMotion(){
   if(!transitioning)return;
   float q=1-(Time.unscaledTime-pageStart)/pageDuration;
   if(q<=0||!root||LeftPressed()){FinishPageMotion();return;}
   BlendPage(q*q*q);
  }
  void BlendPage(float remaining){
   root.anchoredPosition=pageHome+Vector2.right*(pageShift*remaining);
   incomingGroup.alpha=1-remaining;
   if(!outgoing)return;
   outgoing.anchoredPosition=departureHome-Vector2.right*(pageShift*.5f*(1-remaining));
   outgoingGroup.alpha=remaining;
  }
  void FinishPageMotion(){
   if(!transitioning)return;
   transitioning=false;
   if(root&&incomingGroup){root.anchoredPosition=pageHome;incomingGroup.alpha=1;}
   if(outgoing){outgoing.gameObject.SetActive(false);Destroy(outgoing.gameObject);}
   outgoing=null;incomingGroup=outgoingGroup=null;
  }
  IEnumerator Slide(RectTransform button,float delay){
   var end=button.anchoredPosition;
   if(!button.TryGetComponent<MetalButton>(out var metal))yield break;
   float duration=Get("pace",1)==2?.16f:.18f;
   for(float p=-delay;enteringPage&&p<1&&button;p+=Time.unscaledDeltaTime/duration){
    float q=1-Mathf.Max(0,p);
    button.anchoredPosition=end+Vector2.right*(22*q*q*q);
    yield return null;
   }
   while(button&&metal&&button.gameObject.activeInHierarchy){
    // Snap the end position once to avoid fractional movement on idle frames.
    var target=end+Vector2.right*(metal.accent?6f:0);
    if(button.anchoredPosition!=target)
     button.anchoredPosition=Vector2.MoveTowards(button.anchoredPosition,target,Time.unscaledDeltaTime*142);
    yield return null;
   }
  }
  IEnumerator PreviewIn(RectTransform face){
   var end=face.anchoredPosition;
   for(float p=0;p<1&&face;p+=Time.unscaledDeltaTime*5.8f){
    float remaining=(1-p)*(1-p)*(1-p);
    face.anchoredPosition=end+Vector2.left*19*remaining;
    face.localRotation=Quaternion.Euler(0,-22*remaining,0);
    yield return null;
   }
   if(face){face.anchoredPosition=end;face.localRotation=Quaternion.identity;}
  }
  IEnumerator GrowBar(RectTransform bar,float delay){
   bar.pivot=new Vector2(0,.5f);
   bar.anchoredPosition-=Vector2.right*bar.sizeDelta.x*.5f;
   for(float p=-delay;p<1&&bar;p+=Time.unscaledDeltaTime*2.75f){
    bar.localScale=new Vector3(1-Mathf.Pow(1-Mathf.Max(0,p),3),1,1);yield return null;
   }
   if(bar)bar.localScale=Vector3.one;
  }
  IEnumerator Deal(RectTransform face,float delay){
   Vector2 end=face.anchoredPosition;
   Quaternion rot=face.localRotation;
   for(float p=-delay;p<1&&face;p+=Time.unscaledDeltaTime/.15f){
    float q=Mathf.Pow(1-Mathf.Max(0,p),3);
    face.anchoredPosition=end+new Vector2(125,-238)*q;
    face.localRotation=rot*Quaternion.Euler(0,0,-25*q);
    yield return null;
   }
   if(face){face.anchoredPosition=end;face.localRotation=rot;}
  }
 }
}
