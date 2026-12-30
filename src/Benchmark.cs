using System;using System.IO;using System.Linq;using System.Web.Script.Serialization;using A2BAI;
class T{public class Task{public string[] input,output; public int chapter,min_lines;}
static void Main(string[] args){foreach(var f in Directory.GetFiles(args[0],"c*.a2b").OrderBy(s=>s)){var t=new JavaScriptSerializer().Deserialize<Task>(File.ReadAllText(f));var e=new Engine(t.input,t.output,t.chapter,t.min_lines);e.Work(10);Console.WriteLine(Path.GetFileName(f)+" "+e.total+" "+e.count+" "+(e.best==""||e.best.Split('\n').Length>t.min_lines?"MISS "+e.error:"PASS "+e.best.Replace("\n"," ")));}}}

