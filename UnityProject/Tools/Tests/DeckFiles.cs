using System;
using System.IO;
using System.Linq;
using BattleSpiritsCrossover;
public static class DeckFiles {
 public static void Verify(Catalog db,string project){
  for(int i=0;i<4;i++){
   foreach(string dir in new[]{"Deck/Starter","Data/Windbot/Decks"}){
    string path=Path.Combine(project,dir,DeckFile.Names[i]+".bscdeck");
    var raw=File.ReadAllText(path);
    var deck=DeckFile.Decode(db,raw);
    if(!db.Legal(deck)||!deck.SequenceEqual(DeckFile.Decode(db,DeckFile.Encode(db,deck))))throw new Exception(path);
    if(DeckFile.Decode(db,raw+"\nUNKNOWN")!=null||DeckFile.Decode(db,"#main\n"+db.cards[0].code)!=null)
     throw new Exception("Invalid deck accepted");
   }
  }
  Console.WriteLine("8 decks: validation, round trip, invalid input OK");
 }
}
