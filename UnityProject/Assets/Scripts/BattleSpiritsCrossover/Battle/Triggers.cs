using System;
using System.Collections.Generic;
using System.Linq;

namespace BattleSpiritsCrossover {
 public partial class Duel {
  // Standard 9-4. A nested event gets its own frame on the call stack.
  // Never persist actions across a Command rollback.
  sealed class Timing {
   readonly Duel d;
   readonly string phase;
   List<(Player owner,Piece source,string name,Func<bool> valid,Action run)> entries;
   public Timing(Duel game,string eventName){d=game;phase=eventName;}
   public void Add(Player owner,Piece source,string name,Func<bool> valid,Action run){
    if(entries==null)entries=new List<(Player,Piece,string,Func<bool>,Action)>();
    entries.Add((owner,source,name,valid,run));
   }
   public void Resolve(){
    // Reuse one index buffer per timing frame. A nested Resolve owns its own
    // buffer. Re-evaluate eligibility after every effect, including declines.
    if(entries==null||entries.Count==0||d.over)return;
    var eligible=entries.Count==1?null:new int[entries.Count];
    while(entries.Count!=0&&!d.over){
     // Leave unsatisfied conditions in the frame. Another effect may enable them.
     int count=0;
     for(int i=0;i<entries.Count;i++){
      var entry=entries[i];
      if(!entry.owner.field.Contains(entry.source)||!entry.valid())continue;
      if(eligible!=null)eligible[count]=i;
      count++;
     }
     if(count==0)return;
     int index=0;
     if(count>1&&d.Manual(d.active)){
      var cards=new Piece[count];
      var labels=new string[count];
      for(int i=0;i<count;i++){
       var e=entries[eligible[i]];
       var source=e.source;
       // Repeated effects on the same card need distinct picker identities.
       cards[i]=Array.IndexOf(cards,source,0,i)<0?source:new Piece{id=source.id,card=source.card};
       labels[i]=(e.owner==d.me?"ALLY":"FOE")+" #"+(1+e.owner.field.IndexOf(source))+"   "+e.name;
      }
      index=d.command.AskIndex(new Decision{
       title=phase+"    /    Choose the next effect",trigger=true,min=1,max=1,cards=cards,labels=labels
      });
     }
     if(count>1&&d.Cpu(d.active)){
      int best=int.MinValue;
      for(int i=0;i<count;i++){
       var entry=entries[eligible[i]];
       int score=d.Urgency(entry.owner,entry.source);
       if(score>best){index=i;best=score;}
      }
     }
     int slot=eligible==null?0:eligible[index];
     var next=entries[slot];
     entries.RemoveAt(slot);
     d.Report(phase+"   "+(next.owner==d.me?"ALLY":"FOE")+" #"+(1+next.owner.field.IndexOf(next.source))+"   "+next.name+"   "+next.source.card.title);
     d.triggeredCard?.Invoke(next.owner,next.source);
     d.firedClause?.Invoke(next.owner,next.source,phase,next.name);
     d.onTrigger?.Invoke(next.source);
     next.run();
    }
   }
  }

  // Standard 10-2-2. Keep all destroyed cards and cores on the field until
  // this batch finishes. Depletion can change the waiting state meanwhile.
  readonly HashSet<Piece> destroying=new HashSet<Piece>();
  void Kill(Player p,Piece u)=>DestroyTogether((p,u));
  void DestroyAll(Player p,IEnumerable<Piece> victims)=>DestroyTogether(victims.Select(v=>(p,v)).ToArray());
  void DestroyTogether(params (Player owner,Piece unit)[] victims){
   var group=new Timing(this,"DESTRUCTION");
   var waiting=new List<(Player,Piece)>();
   try{
    foreach(var (p,u) in victims){
     if(u==null||!p.field.Contains(u)||!destroying.Add(u))continue;
     waiting.Add((p,u));
     onDestroying?.Invoke(u);
     var q=p==me?bot:me;
     Report("Destroyed   "+u.card.title);
     switch(u.skill){
      case "legacy":group.Add(p,u,"Draw",()=>true,()=>DrawCards(p,1));break;
      case "assassin":group.Add(p,u,"Destroy blocker",()=>u.high&&u==pending&&blocker!=null&&blocker.card.cost<=6&&q.field.Contains(blocker)&&!destroying.Contains(blocker),()=>Kill(q,blocker));break;
      case "death":group.Add(p,u,"Return core",()=>u.high,()=>Drain(q,Aim(p,q,"DESTRUCTION   /   Remove an ordinary core",x=>Ordinary(q,x)>0,drain:1),1,ordinaryOnly:true));break;
      case "void":group.Add(p,u,"Exhaust",()=>u.high,()=>EffectTap(p,Aim(p,q,"DESTRUCTION   /   Exhaust a Spirit",x=>!x.tired,true)));break;
      case "gorge":group.Add(p,u,"Destroy",()=>u.high,()=>Kill(q,Aim(p,q,"GORGE   /   Destroy up to 5000 BP",x=>q.BP(x)<=5000&&!destroying.Contains(x))));break;
     }
    }
    group.Resolve();
    foreach(var (p,u) in waiting)p.Leave(u);
   }finally{foreach(var pair in waiting)destroying.Remove(pair.Item2);}
  }
 }
}
