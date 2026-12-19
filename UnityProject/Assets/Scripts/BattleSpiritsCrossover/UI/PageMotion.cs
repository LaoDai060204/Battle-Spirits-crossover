using System.Collections;
using UnityEngine;
namespace BattleSpiritsCrossover {
 public sealed partial class Arena {
  StageLines curtain;
  Coroutine reveal;
  bool transitioning;
  void RevealPage(){
   if(!curtain||smoke)return;
   if(reveal!=null)StopCoroutine(reveal);
   reveal=StartCoroutine(Uncover());
  }
  IEnumerator Uncover(){
   transitioning=true;
   curtain.transform.SetAsLastSibling();
   curtain.gameObject.SetActive(true);
   float duration=Get("pace",1)==2?.17f:.34f;
   for(float p=0;p<1;p+=Time.unscaledDeltaTime/duration){
    curtain.progress=1-Mathf.Pow(1-p,2.2f);
    curtain.SetVerticesDirty();
    yield return null;
   }
   curtain.gameObject.SetActive(false);transitioning=false;reveal=null;
  }
  IEnumerator PreviewIn(RectTransform face){
   var end=face.anchoredPosition;
   for(float p=0;p<1&&face;p+=Time.unscaledDeltaTime*5.8f){
    float remaining=(1-p)*(1-p);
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
