using System;
using System.Linq;
using System.Collections.Generic;
namespace A2BAI {
public partial class Engine {
 int budget=300;
 string[] free;
 void Synthesize(){
  free="ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789!%&?@~^_".Select(c=>c.ToString()).Except(A).Except(B).ToArray();
  int old=limit;
  limit=120;
  if(ret&&A.Length<=3)foreach(var order in Orders(A)){
   var sort=new List<R>();
   for(int i=0;i<A.Length;i++)for(int j=i+1;j<A.Length;j++)sort.Add(new R(order[j]+order[i],order[i]+order[j]));
   if(labels.Length<=3)Classify(sort);
   if(Y.All(y=>y.Length>0&&y.Distinct().Count()==1&&A.Contains(y[0].ToString())))Classify(sort,true);
  }
  if(A.Length<=5){
   phase="Boundaries";Edges();CompareEnds();Conditional();
   if(once){phase="Projection";Project();}
  }
  if(once){phase="Arithmetic";Arithmetic();}
  limit=old;
 }
 void Edges(){
  if(!anchor)return;
  foreach(string l in A)foreach(string r in A)Try(new List<R>{new R(l,"","start"),new R(r,"","end")});
  if(once)foreach(string drop in A)for(int n=1;n<=5;n++){
   var p=new List<R>{new R("",free[0],"once","end")};
   for(int j=0;j<n;j++){
    foreach(string a in A)p.Add(new R(a+free[j],a==drop?free[j+1]:free[j]+a));
    p.Add(new R(free[j]));
   }
   p.Add(new R(free[n]));Try(p);
  }
  foreach(string a in A)foreach(string b in A)if(a!=b){
   string x=free[0],y=free[1];
   Try(new List<R>{new R(a,x,"start"),new R(b,y,"end"),new R(x+a,x+x),new R(b+y,y+y),new R(x,free[2],"","end"),new R(y,free[3],"","start"),new R(free[2],a),new R(free[3],b)});
  }
  foreach(var l in A)foreach(var r in A)foreach(var u in B.Concat(new[]{""}))foreach(var v in B.Concat(new[]{""})){
   if(!sample.All(i=>new String(u.Length==0?' ':u[0],u.Length*(X[i].Length-X[i].TrimStart(l[0]).Length))+X[i].TrimStart(l[0]).TrimEnd(r[0])+new String(v.Length==0?' ':v[0],v.Length*(X[i].TrimStart(l[0]).Length-X[i].TrimStart(l[0]).TrimEnd(r[0]).Length))==Y[i]))continue;
   string h=free[0],t=free[1];
   Try(new List<R>{new R(l,h,"start"),new R(r,t,"end"),new R(h+l,h+h),new R(r+t,t+t),new R(h,u),new R(t,v)});
  }
 }
 // Compare ends by carrying one symbol through the string. A successful
 // comparison may terminate or recur on the remaining interval.
 void CompareEnds(){
  if(labels.Length!=2||A.Length>4)return;
  foreach(string yes in labels)foreach(bool recur in new[]{false,true}){
   string no=labels.First(s=>s!=yes);
   if(!sample.All(i=>X[i].Length>0&&(Y[i]==yes)==(recur?X[i].SequenceEqual(X[i].Reverse()):X[i][0]==X[i].Last())))continue;
   string q=free[0],fail=free[1],ok=free[2];
   var p=new List<R>();
   if(!ret)foreach(string a in A){p.Add(new R(a+fail,fail));p.Add(new R(a+ok,ok));}
   foreach(string a in A)p.Add(new R(a+q,q+a));
   for(int i=0;i<A.Length;i++){
    string m=free[i+3];
    p.Add(new R(q+A[i],m));
    foreach(string a in A)p.Add(new R(m+a,a+m));
    foreach(string a in A)p.Add(new R(a+m,a==A[i]?(recur?q:ok):fail));
    p.Add(new R(m,ok));
   }
   p.Add(new R(q,ok));p.Add(new R(ok,yes,"",ret?"return":""));p.Add(new R(fail,no,"",ret?"return":""));
   if(anchor)p.Add(new R("",q,"start"));
   else foreach(string a in A)foreach(string b in A)p.Add(new R(a+b,q+a+b));
   Try(p);
  }
 }
 // Learn per-symbol maps conditioned on the presence of a pivot.
 void Conditional(){
  if(!sample.All(i=>X[i].Length==Y[i].Length))return;
  foreach(var pivot in A){
   var maps=new[]{new Dictionary<string,string>(),new Dictionary<string,string>()};
   bool good=true;
   for(int i=0;i<total&&good;i++){
    if(X[i].Length!=Y[i].Length){good=false;break;}
    var map=maps[X[i].Contains(pivot)?1:0];
    for(int j=0;j<X[i].Length;j++){
     string a=X[i][j].ToString(),b=Y[i][j].ToString();
     if(map.ContainsKey(a)&&map[a]!=b){good=false;break;}map[a]=b;
    }
   }
   if(!good)continue;
   if(once){
    var p=new List<R>();string q=free[0];
    p.Add(new R("",q,"once"));
    foreach(var kv in maps[1])p.Add(new R(q+kv.Key,kv.Value+q));
    p.Add(new R(q));Try(p);
   }
   string m=free[1],n=free[2];var bdy=new List<R>();
   foreach(var a in A)bdy.Add(new R(a+m,m+a));
   bdy.Add(new R(m,n));
   foreach(var kv in maps[1])bdy.Add(new R(n+kv.Key,kv.Value+n));
   bdy.Add(new R(n));
   foreach(var a in A)if(!B.Contains(a))bdy.Add(new R(a,m+a));
   foreach(var kv in maps[0])if(kv.Key!=kv.Value)bdy.Add(new R(kv.Key,kv.Value));
   Try(bdy);
   // Move a presence signal left before rewriting; use separate output
   // tokens so the trigger can never reactivate during the forward pass.
   if(A.Any(a=>!maps[1].ContainsKey(a)))continue;
   foreach(var src in A.Where(a=>!B.Contains(a))){
    var p=new List<R>();string h=free[0],q=free[1],z=free[2];
    foreach(var a in A)p.Add(new R(a+h,h+a));
    p.Add(new R(h,q));
    foreach(var a in A)p.Add(new R(q+a,a+(a==pivot?free[4]:q)));
    foreach(var a in A)p.Add(new R(free[4]+a,a+free[4]));
    p.Add(new R(free[4],z));
    foreach(var a in A)p.Add(new R(a+z,z+maps[1][a]));
    p.Add(new R(z));p.Add(new R(q,free[3]));
    foreach(var kv in maps[0])p.Add(new R(kv.Key+free[3],free[3]+kv.Value));
    p.Add(new R(free[3]));
    p.Add(new R(src,h+src));Try(p);
   }
  }
 }
 // For each length infer a sequence of source positions. The compiler
 // counts input, then executes a queue of indexed reads on the original.
 void Project(){
  int max=X.Max(s=>s.Length);
  if(3*max+3+2*A.Length>free.Length||max>12||max==0||B.Except(A).Any())return;
  var plan=new Dictionary<int,List<int>>();
  foreach(var group in Enumerable.Range(0,total).GroupBy(i=>X[i].Length)){
   int n=group.Key,k=Y[group.First()].Length;
   if(group.Any(i=>Y[i].Length!=k))return;
   var list=new List<int>();
   for(int j=0;j<k;j++){
    int col=Enumerable.Range(0,n).Where(t=>group.All(i=>X[i][t]==Y[i][j])).DefaultIfEmpty(-1).First();
    if(col<0)return;list.Add(col);
   }
   plan[n]=list;
  }
  OptimizePlan(plan);
  // A monotone walk can be compiled to a small periodic transducer.
  // Search for the shortest prefix and cycle of output multiplicities.
  foreach(bool backwards in new[]{false,true}){
   var longest=plan[max];int[] weights=Enumerable.Range(0,max).Select(i=>longest.Count(k=>k==i)).ToArray();
   if(!plan.All(kv=>{
    var ids=Enumerable.Range(0,kv.Key).SelectMany(i=>Enumerable.Repeat(i,weights[i]));
    return kv.Value.SequenceEqual(backwards?ids.Reverse():ids);
   }))continue;
   for(int states=1;states<=max;states++)for(int loop=0;loop<states;loop++){
    int period=states-loop;
    if(Enumerable.Range(states,max-states).Any(i=>weights[i]!=weights[loop+(i-loop)%period]))continue;
    var walk=new List<R>{new R("",free[0],"once")};
    for(int j=0;j<states;j++){
     string next=free[j==states-1?loop:j+1];
     for(int a=0;a<A.Length;a++){
      string copies=new String((backwards?free[states+a]:A[a])[0],weights[j]);
      walk.Add(new R(free[j]+A[a],copies+next));
     }
    }
    for(int j=0;j<states;j++)walk.Add(new R(free[j]));
    if(backwards)for(int a=0;a<A.Length;a++)walk.Insert(1,new R(free[states+a],A[a],"","start"));
    Try(walk);
    if(size<=walk.Count)break;
   }
  }
  // Split off an unchanged prefix stream and search for an additional
  // ordered subsequence to append. Uppercase tokens protect emitted data.
  if(plan.All(kv=>kv.Value.Take(kv.Key).SequenceEqual(Enumerable.Range(0,kv.Key)))){
   int[] tail=Enumerable.Range(0,max).Select(i=>plan[max].Skip(max).Count(k=>k==i)).ToArray();
   if(plan.All(kv=>kv.Value.Skip(kv.Key).SequenceEqual(Enumerable.Range(0,kv.Key).SelectMany(i=>Enumerable.Repeat(i,tail[i]))))){
    for(int n=1;n<=max;n++)for(int l=0;l<n;l++){
     if(Enumerable.Range(n,max-n).Any(i=>tail[i]!=tail[l+(i-l)%(n-l)]))continue;
     var w=new List<R>{new R("",free[0],"once")};
     for(int a=0;a<A.Length;a++)w.Add(new R(free[n+a],free[n+A.Length+a],"","end"));
     for(int j=0;j<n;j++){
      for(int a=0;a<A.Length;a++)w.Add(new R(free[j]+A[a],A[a]+free[j==n-1?l:j+1]+new String(free[n+a][0],tail[j])));
      w.Add(new R(free[j]));
     }
     for(int a=0;a<A.Length;a++)w.Add(new R(free[n+A.Length+a],A[a]));
     Try(w);if(size<=w.Count)break;
    }
   }
  }
  // Compile an arbitrary position sequence into circular reads. Each
  // rotate consumes a command. Emitted letters go before the cleanup
  // marker, so they cannot be read as part of the input.
  string scan=free[0],tick=free[1],unit=free[2],rotate=free[3],emit=free[4],clean=free[5];
  var p=new List<R>{new R("",scan,"once"),new R(tick,unit,"","end")};
  foreach(string a in A)p.Add(new R(scan+a,a+scan+tick));
  string macro=free[6+A.Length];
  int block=Math.Max(2,(int)Math.Ceiling(Math.Sqrt(max)));
  string expansion=new String(rotate[0],block);
  p.Add(new R(macro,expansion));
  foreach(var kv in plan.OrderByDescending(x=>x.Key)){
   string commands=clean;int pos=0;
   foreach(int col in kv.Value.AsEnumerable().Reverse()){
    commands=commands.Insert(1,emit+new String(rotate[0],(col-pos+kv.Key)%kv.Key));pos=col;
   }
   p.Add(new R(scan+new String(unit[0],kv.Key),commands.Replace(expansion,macro),"","start"));
  }
  for(int j=0;j<A.Length;j++){
   string a=A[j],tag=free[6+j];
   p.Add(new R(rotate+a,a,"","end"));p.Add(new R(emit+a,tag+a));p.Add(new R(tag,a,"","start"));
  }
  foreach(string a in A)p.Add(new R(clean+a,clean));
  p.Add(new R(clean));Try(p);
 }
 // Enumerate numeric interpretations independently of the spelling of
 // operators. Infer operand boundaries, radix alphabet and output format.
 enum Op { Identity,Add,Subtract,Multiply,Divide,Modulo,DivMod }
 static int Number(string s,string zero,string one){
  if(s.Length<1||s.Length>14)return -1;
  int v=0;
  foreach(char x in s){
   if(x!=zero[0]&&x!=one[0])return -1;
   v=v*2+(x==one[0]?1:0);
  }
  return v;
 }
 static string Digits(int n,string zero,string one){
  if(n<0)return null;
  string r="";do{r=((n&1)==0?zero:one)+r;n>>=1;}while(n>0);return r;
 }
 void Arithmetic(){
  if(A.Length<2||A.Length>3)return;
  foreach(var zero in A)foreach(var one in A.Where(a=>a!=zero)){
   string sep=A.FirstOrDefault(a=>a!=zero&&a!=one);
   var outSep=B.Except(new[]{zero,one}).ToArray();
   if(outSep.Length>1)continue;
   var args=new List<int[]>();bool good=true;
   for(int i=0;i<total;i++){
    var fields=sep==null?new[]{X[i]}:X[i].Split(sep[0]);
    var ns=fields.Select(s=>Number(s,zero,one)).ToArray();
    if(ns.Length!=A.Length-1||ns.Any(n=>n<0)){good=false;break;}
    args.Add(ns);
   }
   if(!good)continue;
   string join=outSep.FirstOrDefault();
   foreach(Op op in Enum.GetValues(typeof(Op))){
    if(op==Op.DivMod&&join==null)continue;
    foreach(int constant in sep==null?new[]{0,1,2,3}:new[]{0}){
     count++;Check();bool match=true;
     for(int i=0;i<total;i++){
      int x=args[i][0],y=sep==null?constant:args[i][1];
      if(y==0&&(op==Op.Divide||op==Op.Modulo||op==Op.DivMod)){match=false;break;}
      int v=op==Op.Identity?x:op==Op.Add?x+y:op==Op.Subtract?x-y:op==Op.Multiply?x*y:op==Op.Modulo?x%y:x/y;
      if(v<0||v>65535){match=false;break;}
      string expected=B.Length==1?(v<=128?new String(B[0][0],v):null):Digits(v,zero,one);
      if(op==Op.DivMod)expected+=join+Digits(x%y,zero,one);
      if(expected!=Y[i]){match=false;break;}
     }
     if(!match)continue;
     budget=100000;
     try{CompileNumber(zero,one,sep,op,constant,join);}finally{budget=300;}
     if(best!="")return;
    }
   }
  }
 }
 // Compile registers as runs of fresh symbols. Doubling and carry
 // operations have higher priority than the next input transition.
 void Decode(List<R> p,string state,string digit,string shift,string zero,string one){
  p.Add(new R(digit+shift,shift+digit+digit));p.Add(new R(shift));
  p.Add(new R(state+zero,shift+state));p.Add(new R(state+one,shift+digit+state));
 }
 void Carry(List<R> p,string low,string high,string c){
  p.Add(new R(high+c,c+low));p.Add(new R(low+c,high));p.Add(new R(c,high));
 }
 void CompileNumber(string zero,string one,string sep,Op op,int constant,string join){
  var p=new List<R>();
  string s=free[0],t=free[1],u=free[2],v=free[3],w=free[4],mid=free[5],
    scan=free[6],guard=free[7],q=free[8],lo=free[9],hi=free[10],c=free[11],outbox=free[12];
  if(op==Op.Identity&&sep==null&&B.Length==1){
   var unary=new List<R>{new R("",s,"once")};Decode(unary,s,B[0],t,zero,one);unary.Add(new R(s));Try(unary);
  }
  if(sep!=null&&(op==Op.Add||op==Op.Subtract)&&B.Length==2){
   // Stream the second operand into a signed increment at the boundary.
   var inc=new List<R>();Decode(inc,sep,u,t,zero,one);inc.Add(new R(sep));
   foreach(int sign in new[]{1,-1}){
    var reduced=new List<R>(inc);
    string propagate=sign>0?one:zero,finish=sign>0?zero:one;
    reduced.Add(new R(propagate+u,u+finish));reduced.Add(new R(finish+u,propagate));
    reduced.Add(sign>0?new R(u,one):new R(zero,"","start"));Try(reduced);
   }
  }
  if(sep==null&&op==Op.Add&&B.Length==2){
   // Complete each carry before another increment.
   Carry(p,zero,one,c);
   for(int i=0;i<constant;i++)p.Add(new R("",c,"once","end"));
   Try(p);return;
  }
  p.Add(new R("",s,"once"));
  Decode(p,s,u,free[13],zero,one);
  if(sep!=null){
   p.Add(new R(s+sep,mid+t));Decode(p,t,v,free[14],zero,one);p.Add(new R(t));
  }else p.Add(new R(s,mid+new String(v[0],constant)));
  if(B.Length!=1)Carry(p,lo,hi,c);
  string result=u;
  if(op==Op.Subtract)p.Add(new R(u+mid+v,mid));
  if(op==Op.Add)p.Add(new R(mid+v,u+mid));
  if(op==Op.Multiply){
   // Repeated traversal of the second register. Consume each product
   // unit immediately, keeping the working string small.
   p.Add(new R(outbox,c,"","end"));
   p.Add(new R(scan+v,v+scan+outbox));
   p.Add(new R(scan));p.Add(new R(u+mid,mid+scan));
   result=null;
  }
  if(op==Op.Divide||op==Op.Modulo||op==Op.DivMod){
   // Pair units, restore the divisor on success, undo the incomplete
   // subtraction on failure. q and u then hold quotient and remainder.
   string end=free[15];
   p.Add(new R(w+v,v+w));p.Add(new R(u+mid+v,mid+w));
   p.Add(new R(mid+v,end));p.Add(new R(end+v,end));p.Add(new R(end+w,u+end));
   p.Add(new R(mid+w,guard+scan+w));p.Add(new R(scan+w,v+scan));
   p.Add(new R(scan,q,"","end"));p.Add(new R(guard,mid));
   p.Add(new R(end+q,q+end));
   if(op==Op.Modulo)p.Add(new R(q));
   else p.Add(new R(q,c,"","end"));
   if(op==Op.DivMod){
    p.Add(new R(end,join,"","end"));
    p.Add(new R(join,zero+join,"start"));
   }else p.Add(new R(end));
   if(op==Op.Divide){p.Add(new R(u));result=null;}
  }
  p.Add(new R(mid));p.Add(new R(v));
  if(result!=null)p.Add(B.Length==1?new R(result,B[0]):new R(result,c,"","end"));
  if(op==Op.DivMod)p.Add(new R(join,join+zero,"end"));
  if(B.Length!=1){p.Add(new R(lo,zero));p.Add(new R(hi,one));}
  Try(p);
 }
}
}




