using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace BattleSpiritsCrossover {
 public sealed class ContentFiles {
  readonly string root;
  readonly Dictionary<string,string> options=new Dictionary<string,string>();
  public string PathOf(string relative)=>Path.Combine(root,relative);
  public bool Enabled(string key)=>!options.TryGetValue(key,out var value)||value!="0";
  [Serializable] public class PrintList {public Print[] cards;}
  [Serializable] public class Print {public string code,art;}
  [Serializable] public class Roster {public Actor[] actors;}
  [Serializable] public class Actor {public string id,name; public int deck=-1;}
  readonly Dictionary<string,string> art=new Dictionary<string,string>();
  public string Alternate(string code)=>art.TryGetValue(code,out var id)?id:null;
  public void ApplyRoster(string[] ids,string[] names,int[] decks){
   foreach(string file in new[]{"DuelLinks_NPC_NAME","DuelLinks_Profile"}){
    var rows=Json<Roster>("Data/"+file+".json")?.actors;
    if(rows==null)continue;
    foreach(var row in rows){
     if(row==null)continue;
     int i=Array.IndexOf(ids,row.id);
     if(i<0)continue;
     if(file=="DuelLinks_Profile"){
      // JsonUtility supplies zero for missing integers. Store slots as 1..4.
      if(row.deck>=1&&row.deck<=DeckFile.Names.Length)decks[i]=row.deck-1;
     }else if(!string.IsNullOrWhiteSpace(row.name)&&row.name.Length<=20&&row.name.IndexOfAny(new[]{'<','>','\r','\n'})<0)
      names[i]=row.name.Trim();
    }
   }
  }
  public ContentFiles(){
   root=Path.GetDirectoryName(Application.dataPath);
   var prints=Json<PrintList>("Data/cards_Alt.json")?.cards;
   if(prints!=null)foreach(var p in prints)
    if(p!=null&&!string.IsNullOrEmpty(p.code)&&p.art!=null&&p.art!=p.code&&
       System.Text.RegularExpressions.Regex.IsMatch(p.art,@"\A[A-Za-z0-9_-]{1,80}\z"))art[p.code]=p.art;
   var conf=Read("Data/config.conf");
   if(conf==null)return;
   foreach(string row in conf.Split('\n')){
    int n=row.IndexOf('=');
    if(n>0)options[row.Substring(0,n).Trim()]=row.Substring(n+1).Trim();
   }
  }
  public string Read(string relative){
   try{
    var f=PathOf(relative);
    if(File.Exists(f)&&new FileInfo(f).Length<=1048576)return File.ReadAllText(f);
   }catch(Exception e){Debug.LogWarning(relative+" / "+e.Message);}
   return null;
  }
  public T Json<T>(string path) where T:class {
   var raw=Read(path);
   if(raw==null)return null;
   try{return JsonUtility.FromJson<T>(raw);}
   catch(ArgumentException e){Debug.LogWarning(path+" / "+e.Message);return null;}
  }
  public bool Write(string relative,string data){
   string path=PathOf(relative),temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
   try{
    Directory.CreateDirectory(Path.GetDirectoryName(path));
    File.WriteAllText(temp,data);
    if(File.Exists(path))File.Replace(temp,path,null);
    else File.Move(temp,path);
    return true;
   }catch(Exception e){Debug.LogWarning(relative+" / "+e.Message);return false;}
   finally{try{if(File.Exists(temp))File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}}
  }
  public int[] Deck(Catalog db,int slot,string folder){
   string path=folder+"/"+DeckFile.Names[slot]+".bscdeck";
   var text=Read(path);
   if(text==null)return null;
   var result=DeckFile.Decode(db,text);
   if(result==null)Debug.LogWarning("Ignoring invalid deck "+path);
   return result;
  }
  [Serializable] public class Language {public Line[] cards;}
  [Serializable] public class Line {public string code,effect,clubText;}
  public void ApplyLanguage(Catalog db){
   if(!options.TryGetValue("locale",out string lang)||!System.Text.RegularExpressions.Regex.IsMatch(lang,"^[a-zA-Z0-9_-]+$"))return;
   var lines=Json<Language>("Data/locales/"+lang+"/cards.json");
   if(lines?.cards==null)return;
   foreach(var row in lines.cards){
    if(row==null)continue;
    var card=Array.Find(db.cards,c=>c.code==row.code);
    if(card==null)continue;
    if(!string.IsNullOrWhiteSpace(row.effect))card.effect=row.effect;
    if(!string.IsNullOrWhiteSpace(row.clubText))card.clubText=row.clubText;
   }
  }
 }
}
