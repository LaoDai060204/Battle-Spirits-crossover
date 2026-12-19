using System;
using System.IO;
using System.Text;
namespace BattleSpiritsCrossover {
 public static class DeckFile {
  public static readonly string[] Names={"CrimsonWings","DarkPurple","GreenAbyss","ExAid"};
  public static string Encode(Catalog db,int[] deck){
   if(!db.Legal(deck))throw new InvalidDataException("Illegal deck");
   var result=new StringBuilder("#BSC 1\n#main\n");
   for(int i=0;i<deck.Length;i++)
    for(int j=0;j<deck[i];j++)result.Append(db.cards[i].code).Append('\n');
   return result.ToString();
  }
  public static int[] Decode(Catalog db,string text){
   int[] deck=new int[db.cards.Length];
   bool main=false;
   using(var reader=new StringReader(text)){
    string line;
    while((line=reader.ReadLine())!=null){
     line=line.Trim();
     if(line==""||line.StartsWith("//")||line=="#BSC 1")continue;
     if(!main&&line=="#main"){main=true;continue;}
     int i=Array.FindIndex(db.cards,x=>x.code==line);
     if(!main||i<0||++deck[i]>3)return null;
    }
   }
   return db.Legal(deck)?deck:null;
  }
 }
}
