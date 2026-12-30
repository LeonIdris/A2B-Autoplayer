using System;
using System.Linq;
using System.Collections.Generic;
using A2BAI;
public class Variants {
 static int failed;
 static string Bits(int n){return Convert.ToString(n,2);}
 static void Test(string name,IEnumerable<string> xs,Func<string,string> function,int grammar){
  string[] x=xs.ToArray(), y=x.Select(function).ToArray();
  Engine e=new Engine(x,y,grammar,10);e.Work(10);
  int count=e.Validate(x,y);
  if(count!=x.Length)failed++;
  Console.WriteLine("{0} {1} {2}/{3}",name,count==x.Length?"PASS":"FAIL",count,x.Length);
 }
 static IEnumerable<string> Words(string alphabet,int n){
  if(n==0){yield return "";yield break;}
  foreach(var s in Words(alphabet,n-1))foreach(char c in alphabet)yield return s+c;
 }
 static void Numeric(string sign,Func<int,int,string> op){
  var input=from a in Enumerable.Range(2,19) from b in Enumerable.Range(1,a-1) select Bits(a)+sign+Bits(b);
  Test("operator "+sign,input,s=>{var t=s.Split(sign[0]);return op(Convert.ToInt32(t[0],2),Convert.ToInt32(t[1],2));},5);
 }
 public static int Main(){
  Numeric("*",(a,b)=>Bits(a+b));
  Numeric("/",(a,b)=>Bits(a-b));
  Numeric("+",(a,b)=>Bits(a*b));
  Numeric("-",(a,b)=>Bits(a/b)+":"+Bits(a%b));
  Test("offset",Enumerable.Range(1,80).Select(Bits),s=>Bits(Convert.ToInt32(s,2)+3),4);
  var words=Enumerable.Range(2,5).SelectMany(i=>Words("pqrs",i)).ToArray();
  Test("index selection",words,s=>""+s.Last()+s[0]+s.Last()+s[1],4);
  Test("periodic output",words,s=>String.Concat(s.Where((c,i)=>i%3!=1)),4);
  Test("renamed relation",words,s=>s.SequenceEqual(s.Reverse())?"YES":"NO",3);
  Test("edge rewrite",words,s=>new String('Z',s.Length-s.TrimStart('q').Length)+s.TrimStart('q').TrimEnd('s')+new String('W',s.Length-s.TrimEnd('s').Length),3);
  var pairs=Enumerable.Range(2,8).SelectMany(i=>Words("rs",i)).ToArray();
  Test("binary reflection without keywords",pairs,s=>s.SequenceEqual(s.Reverse())?"Y":"N",6);
  Test("fourth position removed",pairs.Where(s=>s.Length>=4),s=>s.Remove(3,1),4);
  Test("conditional change",pairs,s=>s.Replace("r",s.Contains("s")?"K":"M"),4);
  Test("affine repetition",pairs.Where(s=>s.Length<6),s=>String.Concat(s.Select((c,j)=>new String(c,2+2*j))),4);
  var triples=Enumerable.Range(1,7).SelectMany(i=>Words("wxy",i)).ToArray();
  Test("permuted count relation",triples,s=>s.Count(c=>c=='x')<s.Count(c=>c=='w')&&s.Count(c=>c=='w')<s.Count(c=>c=='y')?"P":"N",2);
  Test("unbalanced binary counts",pairs.Where(s=>s.Count(c=>c=='s')*2!=s.Length),s=>new String(s.GroupBy(c=>c).OrderByDescending(g=>g.Count()).First().Key,Math.Max(s.Count(c=>c=='s'),s.Count(c=>c=='r'))),3);
  return failed;
 }
}

