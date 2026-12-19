using UnityEngine;
using UnityEditor;
using System;
using System.Collections.Generic;
namespace BattleSpiritsCrossover.EditorTools {
 public static class EffectValidation {
  [MenuItem("Crossover/Effects/Check profiles")]
  public static void Validate(){
   var library=Resources.Load<DuelEffectLibrary>("BSC/DuelEffects");
   if(!library||library.profiles==null)throw new InvalidOperationException("Missing BSC/DuelEffects library");
   var seen=new HashSet<DuelCue>();
   foreach(var profile in library.profiles){
    if(!profile)throw new InvalidOperationException("Missing duel effect reference");
    if(!seen.Add(profile.cue))throw new InvalidOperationException("Duplicate effect "+profile.cue);
    if(profile.duration<=0||profile.radius<=0||profile.count<3)
     throw new InvalidOperationException("Invalid profile "+profile.name);
   }
   foreach(DuelCue cue in Enum.GetValues(typeof(DuelCue)))
    if(!seen.Contains(cue))throw new InvalidOperationException("Missing effect "+cue);
   var cards=JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>("BSC/Catalog").text);
   var book=JsonUtility.FromJson<SignatureBook>(Resources.Load<TextAsset>("BSC/CardSignatures").text);
   var codes=new HashSet<string>();
   foreach(var item in book.entries)
    if(!item.Parse()||!codes.Add(item.code))throw new InvalidOperationException("Invalid signature "+item.code);
   foreach(var card in cards.cards)
    if(!codes.Remove(card.code))throw new InvalidOperationException("Missing signature "+card.code);
   if(codes.Count!=0)throw new InvalidOperationException("Unknown card in signature list");
   Debug.Log("Validated "+seen.Count+" global effects and "+book.entries.Length+" card signatures.");
  }
 }
}
