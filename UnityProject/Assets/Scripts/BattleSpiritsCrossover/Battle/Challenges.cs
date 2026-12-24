using System;
using System.Linq;

namespace BattleSpiritsCrossover {
 [Serializable] public sealed class Challenges {
  public Challenge[] challenges,lessons;
 }
 [Serializable] public sealed class Challenge {
  public string key,goal,step;
  public string[] allies,guards,hand;
  public int life=1,reserve=1;
  public bool Valid(Catalog db){
   return allies!=null&&guards!=null&&hand!=null&&!string.IsNullOrWhiteSpace(key)&&!string.IsNullOrWhiteSpace(goal)
    &&life>=1&&life<=5&&reserve>=1&&reserve<=10&&allies.Length>=1&&allies.Length<=4&&guards.Length<=4&&hand.Length<=5
    &&(step=="main"||step=="attack"||step=="flash")
    &&allies.Concat(guards).All(id=>db.cards.Any(c=>c.code==id&&c.bp>0))
    &&hand.All(id=>db.cards.Any(c=>c.code==id));
  }
  public Duel Create(Catalog db){
   if(!Valid(db))throw new ArgumentException("Invalid challenge "+key);
   var duel=new Duel(db,db.Recipe(0),db.Recipe(1),937);
   duel.turn=3;duel.bot.life=life;duel.me.hand.Clear();duel.bot.hand.Clear();
   Piece Make(string code,int cores){
    int id=Array.FindIndex(db.cards,c=>c.code==code);
    return new Piece{id=id,card=db.cards[id],cores=cores};
   }
   foreach(string id in allies)duel.me.field.Add(Make(id,1));
   foreach(string id in guards)duel.bot.field.Add(Make(id,1));
   foreach(string id in hand)duel.me.hand.Add(Make(id,0));
   duel.me.reserve=reserve;duel.me.stock=reserve+allies.Length;
   duel.bot.reserve=1;duel.bot.stock=1+guards.Length;
   duel.attack=step!="main";
   if(step=="flash"){duel.Declare(duel.me.field[0]);duel.Pass();}
   return duel;
  }
  // Suggest a reserve-only payment without sacrificing the Spirit needed to win.
  // The payment panel still lets the player change this before confirming.
  public SoulUse Suggest(Player owner,Piece card){
   int placement=card.card.Minimum;
   if(!owner.soul||owner.Price(card,SoulUse.Keep)+placement<owner.reserve)return SoulUse.Keep;
   return owner.Price(card,SoulUse.Pay)>0?SoulUse.Pay:SoulUse.Place;
  }
  public bool Solved(Duel duel)=>duel.turn==3&&duel.bot.life<=0
   &&(key!="level"||duel.me.field.Any(x=>x.high));
 }
}
