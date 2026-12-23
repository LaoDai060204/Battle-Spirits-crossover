using System;
using System.Linq;
using System.Collections.Generic;

namespace BattleSpiritsCrossover {
 public partial class Duel {
  // Also supports self-play. Interactive human decisions always take precedence.
  internal bool simulatingBot;
  bool Cpu(Player p)=>!Manual(p)&&(p==bot||simulatingBot);
  // Milliseconds before the next decision, independent of frame rate.
  internal int ResponseBeat(){
   if(flash){
    foreach(var x in bot.field)if(CanNest(x))return 405;
    return 205;
   }
   if(window==2)return bot.life==1?465:310;
   if(turn>1){
    int needed=me.life;
    foreach(var x in me.field)if(Ready(x))needed++;
    foreach(var x in bot.field)
     if(Ready(x)&&(x.skill!="raraia"||bot.soulHost==x)&&--needed==0)return 510;
   }
   return attack?275:235;
  }
  int Threat(Player p,Piece v){
   int score=p.BP(v)/100+v.card.cost*4+(Ready(v)?36:0)+(v.high?15:0);
   if(v==pending||v==blocker)score+=130;
   if(v.skill=="phoenix"||v.skill=="sea"||v.skill=="snipe")score+=28;
   if(!v.used&&Ready(v)&&(v.skill=="sea"||v.skill=="phoenix"&&p.CanAwaken(v)))score+=85;
   if(v.skill=="nest"&&v.high&&!v.used&&p.field.Any(x=>x.tired&&Fish(x)))score+=40;
   if(p.soulHost==v)score+=10;
   return score;
  }
  int DrainValue(Player p,Piece v,int n){
   if(v.cores<=n)return 500+Threat(p,v);
   if(v.Level==3&&v.cores-n<v.card.lv3Cores)return 230+Threat(p,v)/2;
   bool drops=v.high&&v.cores-n<v.card.level&&!(v.holdsSoul&&v.card.releaseLv2);
   return (drops?180:0)+Threat(p,v)/2;
  }
  int DestroyValue(Player p,Piece v){
   int value=Threat(p,v);
   if(v.skill=="legacy"||v.high&&(v.skill=="death"||v.skill=="void"))value-=38;
   return Math.Max(1,value);
  }
  // Called again after every trigger. Do not inspect the opponent's hand or either deck.
  int Urgency(Player owner,Piece source){
   bool own=owner==active;
   var enemy=own?other:active;
   int score=Threat(owner,source);
   switch(source.skill){
    case "death":
     if(enemy.field.Any(x=>destroying.Contains(x)&&x.cores==1&&Ordinary(enemy,x)>0))score+=1800;
     else score+=500;
     break;
    case "legacy":if(destroying.Contains(source))score+=700;break;
    case "snipe":
     int count=0;
     foreach(var target in enemy.field){
      if(!Fighter(target)||target.card.cost>4)continue;
      count++;
      // The active blocker or attacker may disappear before another trigger.
      if(target==pending||target==blocker)score+=400;
     }
     score+=count>=2?1000:count==1?600:-500;
     break;
    case "muteki":
     // Leave the shooter ready until its attack resolves.
     if(owner.field.Any(x=>x.skill=="snipe"&&Ready(x)))score-=300;
     break;
    case "max":case "para":
     if(enemy.field.Any(x=>Fighter(x)&&x.card.cost<=(source.skill=="para"?5:3)))score+=1200;
     break;
    case "despair":score+=1000;break;
    case "ritenia":score+=source.cores==source.card.level?80:0;break;
   }
   return own?score+3000:-score;
  }
  internal Piece BestTarget(Piece u,bool quick,List<Piece> legal=null){
   var p=quick?priority:active;var q=p==me?bot:me;
   var choices=legal??Choices(u,quick);
   if(u.skill=="shark"||u.skill=="storm")return null;
   int Score(Piece v){
    if(!q.field.Contains(v))return Threat(p,v);
    switch(u.skill){
     case "bite":return DrainValue(q,v,2);
     case "nurse":case "strip":return v.cores==1?0:DrainValue(q,v,v.cores-1)+v.cores*10;
     case "daisy":case "heavy":return v.exhaustion==2?0:Threat(q,v)+(Ready(v)?80:0);
     case "strike":return DestroyValue(q,v)+(p.hurt&&v.card.cost>3?100:0);
     case "lance":return DestroyValue(q,v)-(v.card.cost>4?50:0);
     default:return DestroyValue(q,v);
    }
   }
   Piece best=null;
   int bestScore=int.MinValue;
   foreach(var target in choices){
    int value=Score(target);
    if(value>bestScore){bestScore=value;best=target;}
   }
   return best;
  }
  internal Piece[] BestGroup(Piece u){
   var pool=GroupPool(u);
   if(pool==null)return null;
   switch(u.skill){
    case "drain3":case "despair":
     return pool.OrderByDescending(x=>other.field.Contains(x)?DrainValue(other,x,1):-DrainValue(active,x,1)).Take(3).ToArray();
    case "nest":return pool.OrderByDescending(x=>Threat(active,x)).Take(2).ToArray();
    default:return pool.Where(x=>x.card.cost>active.reserve-active.Fee(u)||active.hand.Count(y=>y.id==x.id)>1)
     .OrderByDescending(x=>x.card.cost).Take(2).ToArray();
   }
  }
  // Field limit is 20. At most 1350 non-empty subsets of size up to three.
  Piece[] StormTargets(Player q,int cap){
   var pool=q.field.Where(x=>Fighter(x)&&!Protected(q,x)&&q.BP(x)<=cap).ToArray();
   var scores=pool.Select(x=>DestroyValue(q,x)).ToArray();
   int best=0;var chosen=new Piece[3];Piece[] result=Array.Empty<Piece>();
   void Search(int start,int left,int depth,int total){
    if(total>best){
     best=total;
     if(result.Length!=depth)result=new Piece[depth];
     Array.Copy(chosen,result,depth);
    }
    if(depth==3)return;
    for(int i=start;i<pool.Length;i++){
     int bp=q.BP(pool[i]);if(bp>left)continue;
     chosen[depth]=pool[i];Search(i+1,left-bp,depth+1,total+scores[i]);
    }
   }
   Search(0,cap,0,0);return result;
  }
 }
}
