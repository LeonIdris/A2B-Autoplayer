using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
namespace A2BAI {
public partial class Engine {
 public volatile bool pause,stop,done;
 public volatile string best="",phase="Init",error="";
 public volatile int count,matched;
 public int total,target;
 string[] X,Y,A,B,labels;
 int[] sample;
 int chapter,limit;
 bool anchor,once,ret;
 public Engine(string[] x,string[] y,int ch,int goal){
  X=x;Y=y;chapter=ch;total=x.Length;target=goal;
  limit=Math.Min(40,Math.Max(8,goal+3));
  anchor=ch>=3&&ch<=5;once=ch>=4&&ch<=5;ret=ch>=2&&ch<=5;
 }
 class R {
  public string a,b,k,t;
  public R(string a,string b="",string k="",string t=""){this.a=a;this.b=b;this.k=k;this.t=t;}
  public override string ToString(){return (k==""?"":"("+k+")")+a+"="+(t==""?"":"("+t+")")+b;}
 }
 void Check(){while(pause&&!stop)Thread.Sleep(50);if(stop)throw new OperationCanceledException();}
 string Sim(List<R> p,string s){
  ulong used=0;
  for(int n=0;n<budget&&s.Length<=255;n++){
   bool hit=false;
   for(int i=0;i<p.Count;i++){
    R r=p[i];if(i<64&&(used&(1UL<<i))!=0)continue;
    int j=r.k=="end"?s.Length-r.a.Length:r.k=="start"?0:s.IndexOf(r.a,StringComparison.Ordinal);
    if(j<0||j+r.a.Length>s.Length||String.CompareOrdinal(s,j,r.a,0,r.a.Length)!=0)continue;
    if(r.t=="return")return r.b;
    if(r.k=="once"&&i<64)used|=1UL<<i;
    string u=s.Remove(j,r.a.Length);
    s=r.t=="start"?r.b+u:r.t=="end"?u+r.b:u.Insert(j,r.b);
    hit=true;break;
   }
   if(!hit)return s;
  }
  return null;
 }
 bool Test(List<R> p){
  Check();if(p.Count==0||p.Count>limit)return false;
  count++;
  foreach(int i in sample)if(Sim(p,X[i])!=Y[i])return false;
  for(int i=0;i<total;i++){
   if((i&63)==0)Check();
   if(Sim(p,X[i])!=Y[i]){
    sample[sample.Length-1]=i;return false;
   }
  }
  return true;
 }
 int size=999;
 void Try(List<R> p,bool prune=true){
  if(p.Count>=size||!Test(p))return;
  p=new List<R>(p);
  for(int i=p.Count-1;i>=0 && prune && p.Count<32 && budget<=500;i--){
   R r=p[i];p.RemoveAt(i);if(!Test(p))p.Insert(i,r);
  }
  size=p.Count;best=String.Join("\n",p.Select(r=>r.ToString()).ToArray());matched=total;
  if(size<=Math.Max(1,target))throw new OperationCanceledException();
 }
 void Classify(List<R> prefix,bool filter=false){
  if(!ret||(!filter&&labels.Length>8))return;
  Check();count++;
  var data=new Dictionary<string,string>();
  for(int i=0;i<total;i++){
   if((i&127)==0)Check();
   string s=Sim(prefix,X[i]),y;
   if(s==null||s.Length>24||data.TryGetValue(s,out y)&&y!=Y[i])return;
   if(filter&&s==Y[i]&&s.Distinct().Count()==1)continue;
   data[s]=Y[i];
  }
  var p=new List<R>(prefix);
  if(filter){
   for(int j=0;j<A.Length;j++){
    string h=free[2*j],t=free[2*j+1];
    foreach(string a in A)p.Add(new R(a+h,h+a));
    p.Add(new R(h,t));
    foreach(string a in A)p.Add(new R(t+a,(a==A[j]?a:"")+t));
    p.Add(new R(t));
   }
  }
  while(data.Count>0&&p.Count<Math.Min(size-1,limit)){
   var h=new Dictionary<string,string>();var freq=new Dictionary<string,int>();
   foreach(var e in data){
    var keys=new HashSet<string>();keys.Add("");
    for(int i=0;i<e.Key.Length;i++)for(int n=1;n<=(limit>40?7:5)&&n+i<=e.Key.Length;n++)keys.Add(e.Key.Substring(i,n));
    foreach(string a in keys){
     if(filter&&a.Distinct().Count()<2)continue;
     if(!h.ContainsKey(a)){h[a]=e.Value;freq[a]=0;}
     if(h[a]!=null&&(filter?h[a][0]!=e.Value[0]:h[a]!=e.Value))h[a]=null;
     freq[a]++;
    }
   }
   string key=h.Keys.Where(k=>h[k]!=null).OrderByDescending(k=>freq[k]/(1.0+k.Length*.1)).FirstOrDefault();
   if(key==null)return;
   if(filter)p.Add(new R(key,free[2*Array.IndexOf(A,h[key][0].ToString())]+key));
   else p.Add(new R(key,h[key],"","return"));
   foreach(string s in data.Keys.Where(s=>s.Contains(key)).ToArray())data.Remove(s);
  }
  if(data.Count==0)Try(p);
 }
 IEnumerable<string[]> Orders(string[] a){
  if(a.Length==0){yield return a;yield break;}
  foreach(var x in a)foreach(var z in Orders(a.Where(y=>y!=x).ToArray()))yield return new[]{x}.Concat(z).ToArray();
 }
 void Patterns(){
  phase="Patterns";
  var map=new List<R>();
  foreach(string a in A){int i=Array.IndexOf(X,a);if(i>=0&&Y[i]!=a)map.Add(new R(a,Y[i]));}
  Try(map);
  if(once)foreach(int i in sample.Take(6)){
   if(Y[i].EndsWith(X[i],StringComparison.Ordinal))Try(new List<R>{new R("",Y[i].Substring(0,Y[i].Length-X[i].Length),"once")});
  }
  Classify(new List<R>());
  foreach(string a in A){
   var p=A.Where(b=>b!=a).Select(b=>new R(b,a)).ToList();
   if(labels.Length==1)Try(p.Concat(new[]{new R(a+a,a),new R(a,labels[0])}).ToList());
   Classify(p);Classify(A.Where(b=>b!=a).Select(b=>new R(b)).ToList());
   if(ret&&labels.Length<=8)for(int n=2;n<=5;n++)Classify(p.Concat(new[]{new R(new String(a[0],n))}).ToList());
   if(once)for(int n=1;n<=6;n++)Try(Enumerable.Repeat(new R(a,"","once"),n).ToList());
  }
  if(A.Length>4)return;
  string[] marks="XYZUVW".Select(c=>c.ToString()).Except(A).Except(B).ToArray();
  // Project maximal runs onto two classes, then learn tests on their counts.
  if(ret&&labels.Length<=6&&marks.Length>=2&&A.Length*3+2<=limit){
   for(int k=2;k<=3;k++){
    var runs=A.Select(a=>new R(new String(a[0],k+1),new String(a[0],k))).ToList();
    runs.AddRange(A.Select(a=>new R(new String(a[0],k),marks[0])));
    runs.AddRange(A.Select(a=>new R(a,marks[1])));
    foreach(var marker in marks.Take(2))Classify(runs.Concat(new[]{new R(marker)}).ToList());
   }
  }
  foreach(var order in Orders(A)){
   var sort=new List<R>();var cancel=new List<R>();
   for(int i=0;i<A.Length;i++)for(int j=i+1;j<A.Length;j++){
    string a=order[i],b=order[j];sort.Add(new R(b+a,a+b));cancel.Add(new R(a+b));cancel.Add(new R(b+a));
   }
   Try(sort);Try(cancel.Concat(A.Select(a=>new R(a+a,a))).ToList());
   if(ret&&labels.Length<=8){
    Classify(sort);
    foreach(int n in new[]{2,3})Classify(sort.Concat(A.Select(a=>new R(new String(a[0],n+1),a))).ToList());
   }
   if(anchor&&marks.Length>=A.Length){
    foreach(string k in new[]{"start","end"}){
     string t=k=="start"?"end":"start";
     for(int n=1;n<=A.Length;n++){
      Try(order.Take(n).Select(a=>new R(a,a,k,t)).ToList());
      var move=order.Take(n).Select((a,i)=>new R(a,marks[i],k,t)).ToList();
      Try(move.Concat(order.Take(n).Select((a,i)=>new R(marks[i],a))).ToList());
     }
    }
   }
  }
 }
 class Node{public List<R> p;public int score;public string key;}
 void Search(int width){
  phase="Search";
  var rules=new List<R>();
  foreach(string a in A){
   foreach(string b in A.Concat(B).Concat(new[]{""}).Distinct())if(a!=b){
    rules.Add(new R(a,b));
    if(anchor)foreach(string k in new[]{"start","end"})rules.Add(new R(a,b,k));
    if(once)rules.Add(new R(a,b,"once"));
   }
   foreach(string b in A){
    rules.Add(new R(a+b));rules.Add(new R(a+b,a));
    if(a!=b)rules.Add(new R(a+b,b+a));
   }
   rules.Add(new R(a+a+a,a+a));rules.Add(new R(a+a+a));
  }
  foreach(var r in rules)Try(new List<R>{r});
  if(rules.Count<120)foreach(var r in rules)foreach(var t in rules)Try(new List<R>{r,t});
  var beam=new List<Node>{new Node{p=new List<R>()}};
  for(int d=1;d<=Math.Min(9,Math.Min(limit,size-1));d++){
   phase="Beam "+d;var next=new Dictionary<string,Node>();
   foreach(var z in beam)foreach(var r in rules){
    Check();var p=new List<R>(z.p);p.Add(r);count++;
    var v=new string[sample.Length];int score=0,ok=0;
    for(int j=0;j<sample.Length;j++){
     int i=sample[j];string s=Sim(p,X[i]);if(s==null){score=-1;break;}
     v[j]=s;if(s==Y[i]){ok++;continue;}
     score+=3+Math.Abs(s.Length-Y[i].Length);
     for(int u=0;u<Math.Min(s.Length,Y[i].Length);u++)if(s[u]!=Y[i][u])score++;
    }
    if(score<0)continue;
    if(score==0){Try(p);continue;}
    string key=String.Join("\t",v);
    if(!next.ContainsKey(key))next[key]=new Node{p=p,score=score,key=key};
   }
   beam=next.Values.OrderBy(z=>z.score).Take(width).ToList();
   if(labels.Length<=6&&ret)foreach(var z in beam.Take(3))Classify(z.p);
  }
 }
 public void Work(int width){
  try{
   if(total==0||total>30000||Y.Length!=total||X.Concat(Y).Any(s=>s==null||s.Length>128||s.Any(c=>c<'!'||c>'~'||"=()#".Contains(c))))throw new Exception("Unsupported samples");
   A=X.SelectMany(s=>s).Distinct().Select(c=>c.ToString()).ToArray();
   B=Y.SelectMany(s=>s).Distinct().Select(c=>c.ToString()).ToArray();
   if(A.Length>10||B.Length>20)throw new Exception("Alphabet too large");
   labels=Y.Distinct().ToArray();
   sample=Enumerable.Range(0,total).OrderBy(i=>X[i].Length).Take(14).Concat(Enumerable.Range(0,34).Select(i=>i*total/34)).Distinct().ToArray();
   Patterns();Synthesize();Optimize();if(best=="")Search(width);
  }catch(OperationCanceledException){}catch(Exception e){error=e.Message;}finally{done=true;}
 }
}
}







