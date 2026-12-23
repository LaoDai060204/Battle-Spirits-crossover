using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
namespace BattleSpiritsCrossover {
 [Serializable] public class ReplaySide {
  public int life,stock,reserve,count,host;
  public bool soul;
  public string[] hand,field,trash,deck,removed;
  public int[] converted;
  public int[] stats;
  public static ReplaySide Capture(Player p){
   string[] Codes(List<Piece> list){
    if(list.Count==0)return Array.Empty<string>();
    var codes=new string[list.Count];
    for(int i=0;i<codes.Length;i++)codes[i]=list[i].card.code;
    return codes;
   }
   // Save trash indices in zone order, even for identical prints.
   var converted=Array.Empty<int>();
   if(p.converted.Count!=0){
    int count=0;
    foreach(var card in p.trash)if(p.converted.Contains(card))count++;
    if(count>0){
     converted=new int[count];
     for(int i=p.trash.Count-1;i>=0;i--)if(p.converted.Contains(p.trash[i]))converted[--count]=i;
    }
   }
   var values=p.field.Count==0?Array.Empty<int>():new int[p.field.Count*3];
   for(int i=0;i<p.field.Count;i++){
    var unit=p.field[i];
    values[3*i]=unit.cores;values[3*i+1]=unit.boost;values[3*i+2]=unit.exhaustion;
   }
   return new ReplaySide{life=p.life,stock=p.stock,reserve=p.reserve,count=p.count,soul=p.soul,
    host=p.field.IndexOf(p.soulHost),hand=Codes(p.hand),field=Codes(p.field),deck=Codes(p.deck),trash=Codes(p.trash),removed=Codes(p.removed),converted=converted,
    stats=values};
  }
  public Player Restore(Catalog db){
   if(field==null||hand==null||deck==null||trash==null||stats==null||reserve<0||stock<0||
     life>60||life< -60||field.Length>20||hand.Length+deck.Length+field.Length+trash.Length+(removed?.Length??0)>60||
     stats.Length!=field.Length*3||host< -1||host>=field.Length)throw new InvalidDataException("Invalid board");
   List<Piece> Decode(string[] list)=>list.Select(code=>{
    int id=Array.FindIndex(db.cards,c=>c.code==code);
    if(id<0)throw new InvalidDataException("Unknown card "+code);
    return new Piece{card=db.cards[id],id=id};
   }).ToList();
   var p=new Player{life=life,stock=stock,reserve=reserve,count=count,soul=soul,
    hand=Decode(hand),field=Decode(field),deck=Decode(deck),trash=Decode(trash),removed=Decode(removed??Array.Empty<string>())};
   foreach(int i in converted??Array.Empty<int>()){
    if(i<0||i>=p.trash.Count||!p.converted.Add(p.trash[i]))throw new InvalidDataException("Invalid EX");
   }
   if(host>=0)p.soulHost=p.field[host];
   for(int i=0;i<field.Length;i++){
    var u=p.field[i];u.cores=stats[3*i];u.boost=stats[3*i+1];u.exhaustion=stats[3*i+2];
   }
   return p;
  }
 }
 [Serializable] public class ReplayFrame {
  public ReplaySide mine,rival;
  public int turn,window,attacker,guard,passes;
  public bool myTurn,myPriority,attack,firstAttack,firstBlock,clubPlus,deckOut;
  public string message;
 }
 public partial class Duel {
  private Duel(){}
  // A Flash can destroy a combatant before the resolve window closes.
  // Nonnegative indices address the field, -1 means none, -2 onwards address trash.
  static int Slot(Player p,Piece u){
   if(u==null)return -1;
   int index=p.field.IndexOf(u);
   return index>=0?index:-2-p.trash.IndexOf(u);
  }
  static Piece Locate(Player p,int index){
   if(index>=p.field.Count||index< -1-p.trash.Count)throw new InvalidDataException("Invalid combat slot");
   return index>=0?p.field[index]:index==-1?null:p.trash[-2-index];
  }
  public ReplayFrame Snapshot()=>new ReplayFrame{mine=ReplaySide.Capture(me),rival=ReplaySide.Capture(bot),
   turn=turn,window=window,passes=passes,myTurn=active==me,myPriority=priority==me,attack=attack,clubPlus=clubPlus,
   attacker=Slot(active,pending),guard=Slot(other,blocker),message=log,
   firstAttack=firstAttack,firstBlock=firstBlock,deckOut=deckOut};
  // A presentation snapshot is never resumed as a playable duel.
  public static Duel View(Catalog catalog,ReplayFrame f){
   if(f?.mine==null||f.rival==null||f.window<0||f.window>4)throw new InvalidDataException("Invalid replay frame");
   var d=new Duel{me=f.mine.Restore(catalog),bot=f.rival.Restore(catalog),turn=f.turn,window=f.window,passes=f.passes,
    firstAttack=f.firstAttack,firstBlock=f.firstBlock,attack=f.attack,log=f.message,clubPlus=f.clubPlus,deckOut=f.deckOut};
   d.active=f.myTurn?d.me:d.bot;d.other=f.myTurn?d.bot:d.me;d.priority=f.myPriority?d.me:d.bot;
   d.pending=Locate(d.active,f.attacker);
   d.blocker=Locate(d.other,f.guard);
   return d;
  }
 }
}
