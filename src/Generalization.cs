using System;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.Text.RegularExpressions;
namespace A2BAI {
public partial class Engine {
 // Reparse the emitted text. Do not train on the validation rows.
 public int Validate(string[] x,string[] y){
  if(best=="")return 0;
  var rules=new List<R>();
  var rx=new Regex(@"^(?:\((start|end|once)\))?([^=()]*?)=(?:\((start|end|return)\))?([^=()]*)$");
  foreach(string l in best.Split('\n')){
   var g=rx.Match(l);
   if(!g.Success)throw new Exception(l);
   rules.Add(new R(g.Groups[2].Value,g.Groups[4].Value,g.Groups[1].Value,g.Groups[3].Value));
  }
  budget=100000;
  int correct=0;
  for(int i=0;i<x.Length;i++)if(Sim(rules,x[i])==y[i])correct++;
  return correct;
 }
}
public class Generalization {
 public class Data{public string[] input,output;public int chapter,min_lines;}
 static void Main(string[] args){
  int held=args.Length>1?int.Parse(args[1]):0;
  var rand=new Random(87351);
  string from="abc01+-*/,",to="mnpUV!$~:;";
  Func<string,string> rename=s=>new String(s.Select(c=>from.Contains(c)?to[from.IndexOf(c)]:c).ToArray());
  foreach(string f in Directory.GetFiles(args[0],"c*.a2b").OrderBy(s=>s)){
   var task=new JavaScriptSerializer().Deserialize<Data>(File.ReadAllText(f));
   int[] shuffled=Enumerable.Range(0,task.input.Length).OrderBy(i=>rand.Next()).ToArray();
   int n=held*shuffled.Length/100;
   string[] x=shuffled.Select(i=>rename(task.input[i])).ToArray(),y=shuffled.Select(i=>rename(task.output[i])).ToArray();
   var engine=new Engine(x.Skip(n).ToArray(),y.Skip(n).ToArray(),task.chapter,task.min_lines);
   engine.Work(10);
   int k=n==0?x.Length:n;
   int score=engine.Validate(x.Take(k).ToArray(),y.Take(k).ToArray());
   int lines=engine.best.Split('\n').Length;
   Console.WriteLine("{0} {1} {2}/{3} lines={4}/{5} {6}",Path.GetFileName(f),score==k&&lines<=task.min_lines?"PASS":"FAIL",score,k,lines,task.min_lines,engine.error);
  }
 }
}
}

