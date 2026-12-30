using System;
using System.Linq;
using System.Collections.Generic;
namespace A2BAI {
public partial class Engine {
 // Expand small families of instructions over the inferred alphabet.
 // Every instantiation goes through the same test and pruning pipeline.
 static string Rep(string x,int n){return new String(x[0],n);}
 void Optimize(){
  if(size<=target||A.Length>5)return;
  phase="Compress";int saved=limit;limit=120;
  if(anchor){
   foreach(string a in A)foreach(string b in A){
    string x=free[0],y=free[1];
    foreach(string d in B.Concat(new[]{""})){
     Try(new List<R>{new R(a,x,"start","end"),new R(x,d,"","start"),new R(b,y,"end","start"),new R(y,d,"","end")});
    }
    foreach(string h in new[]{"start","end"}){
     string t=h=="end"?"start":"end";
     var move=new R(a,x,h,t);
     var swap=new R(h=="start"?b+x:x+b,h=="start"?x+b:b+x);
     Try(new List<R>{move,swap,new R(b,b,t,h),new R(x,a)});
    }
   }
  }
  if(once)foreach(string a in A)foreach(string direction in new[]{"start","end"}){
   bool rev=direction=="end";string x=free[0];
   for(int n=1;n<=Math.Min(8,X.Max(s=>s.Length));n++){
    var p=new List<R>{new R("",Rep(x,n),"once",direction)};
    foreach(var b in A)p.Add(new R(rev?b+x:x+b,b==a?"":rev?x+b:b+x));
    p.Add(new R(x));Try(p);
   }
  }
  if(labels.Length==2)Relation();
  Advanced();limit=saved;
 }
 void Relation(){
  string x=free[0];
  foreach(string yes in labels){
   string no=labels.First(v=>v!=yes);
   foreach(bool recur in new[]{false,true}){
    if(!sample.All(i=>X[i].Length>0&&(Y[i]==yes)==(recur?X[i].SequenceEqual(X[i].Reverse()):X[i][0]==X[i].Last())))continue;
    if(anchor){
     // Compare the boundary against a message sent to the opposite end.
     foreach(string side in new[]{"start","end"}){
      var p=new List<R>();
      if(recur)p.Add(new R(x+x,no,"","return"));
      for(int i=0;i<A.Length;i++){
       string message=x+free[i+1]+x;
       p.Add(new R(side=="start"?A[i]+message:message+A[i],recur?"":yes,"",recur?"":"return"));
      }
      if(!recur)p.Add(new R(x,no,"","return"));
      for(int i=0;i<A.Length;i++)p.Add(new R(A[i],x+free[i+1]+x,side,side=="start"?"end":"start"));
      if(recur)p.Add(new R("",yes,"","return"));
      Try(p);
     }
    }
   }
  }
 }
 void OptimizePlan(Dictionary<int,List<int>> plan){
  if(!once||A.Length>5)return;
  string x=free[0],y=free[1],z=free[2];int max=plan.Keys.Max();
  // Compile repeated edge operations as counted command stacks.
  foreach(bool rev in new[]{false,true}){
   string edge=rev?"end":"start",opposite=rev?"start":"end";
   for(int n=1;n<=max;n++){
    foreach(bool keep in new[]{true,false}){
     var p=new List<R>{new R("",Rep(x,n),"once",edge)};
     foreach(var a in A)p.Add(new R(rev?a+x:x+a,keep?a:"","",keep?edge:""));
     p.Add(new R(x));Try(p);
    }
    // Allow two different commands to share an end-of-input cleanup.
    for(int k=0;k<=1;k++){
     var p=new List<R>{new R("",Rep(x,k+1),"once",edge)};
     for(int state=2;state>=1;state--)foreach(var a in A){
      string flag=Rep(x,state),next=Rep(x,3-state),outp=state==1?a:"";
      p.Add(new R(rev?a+flag:flag+a,rev?next+outp:outp+next));
     }
     p.Add(new R(x));Try(p);
    }
   }
   // Exchange endpoints by transporting a boundary delimiter with data.
   var swap=new List<R>{new R("",x,"once",edge)};
   foreach(string a in A)swap.Add(new R(rev?a+x:x+a,rev?a+x:x+a,edge,opposite));
   foreach(string a in A)swap.Add(new R(rev?x+a:a+x,a,"",edge));
   swap.Reverse();Try(swap);
  }
  // Copy a stream into a second segment. Counter resets are one-shot
  // transitions. The alternative uses a sentinel to delimit a full pass.
  for(int n=0;n<=max;n++){
   var p=new List<R>{new R("",x,"once")};
   if(n==0)p.Add(new R("",z,"once","end"));
   for(int i=0;i<A.Length;i++){
    string a=A[i],m=free[i+3];
    p.Add(new R(x+a,a+(n==0?x:y)+m));
    p.Add(new R(m,a,"","end"));
   }
   for(int i=1;i<n;i++)p.Add(new R(y,x,"once"));
   p.Add(new R(n==0?x+z:y));Try(p);
  }
  MorePlans(plan);
 }

 void Advanced(){
  if(X.Select((s,i)=>s.Length==Y[i].Length).All(v=>v))LocalMaps();
  if(anchor)Transport();
  Other();
 }
 void LocalMaps(){
  // Learn context-dependent substitutions. Expand a transparent path
  // only as far as observed. Nearest-neighbour propagation is cheaper
  // than a complete scan on alphabets with few neutral symbols.
  foreach(string trigger in A)foreach(string src in A.Where(a=>a!=trigger)){
   var mapping=new Dictionary<bool,string>();bool ok=true;
   for(int i=0;i<total&&ok;i++){
    bool hit=X[i].Contains(trigger);
    for(int j=0;j<X[i].Length;j++){
     string val=Y[i][j].ToString();
     if(X[i][j]!=src[0]){if(val[0]!=X[i][j])ok=false;continue;}
     if(mapping.ContainsKey(hit)&&mapping[hit]!=val)ok=false;
     mapping[hit]=val;
    }
   }
   if(!ok||mapping.Count!=2)continue;
   if(once){
    var p=new List<R>{new R(trigger,trigger+free[0],"once"),new R(free[0],free[1],"","start")};
    foreach(string a in A)p.Add(new R(free[1]+a,(a==src?mapping[true]:a)+free[1]));
    p.Add(new R(free[1]));p.Add(new R(src,mapping[false]));Try(p);
   }
   var rules=new List<R>();
   // Complete both orientations even when a longest witness was held out.
   int maxGap=X.Max(s=>s.Length)-2;
   var neutral=A.Except(new[]{trigger,src}).ToArray();
   var gaps=X.SelectMany(s=>s.Split(trigger[0],src[0])).Distinct();
   if(neutral.Length==1&&maxGap>=0)gaps=Enumerable.Range(0,maxGap+1).Select(n=>Rep(neutral[0],n));
   foreach(var gap in gaps.OrderBy(s=>s.Length)){
    if(gap.Length+2>X.Max(s=>s.Length))continue;
    foreach(bool right in new[]{true,false}){
     string l=right?trigger+gap:"",r=right?"":gap+trigger;
     rules.Add(new R(l+src+r,l+mapping[true]+r));
    }
   }
   rules.Add(new R(src,mapping[false]));Try(rules,false);
  }
 }

 void Transport(){
  // Encode one run as a movable separator. Sweep adjacent blocks
  // through it, then decode them in either order.
  foreach(string a in A)foreach(string b in A.Where(t=>t!=a)){
   string x=free[0],y=free[1];
   foreach(bool reverse in new[]{true,false})foreach(bool flip in new[]{true,false}){
    string left=reverse?"end":"start",right=reverse?"start":"end";
    var p=new List<R>{new R(a,x,left,right),new R(reverse?x+b:b+x,reverse?y+x:x+y),new R(x,a),new R(y,b,"",left)};
    if(flip)p.Reverse(2,2);
    Try(p);
   }
  }
 }


 void Other(){
  if(!ret&&labels.Length==2)BinaryAlphabet();
  Histograms();
 }
 // Use a prefix-free palindromic code to reduce the transition alphabet.
 // Reflection commutes with this encoding. Test both output polarities.
 void BinaryAlphabet(){
  if(A.Length>4||X.Any(s=>s.Length<2))return;
  foreach(var yes in labels){
   if(!sample.All(i=>(Y[i]==yes)==X[i].SequenceEqual(X[i].Reverse())))continue;
   foreach(var first in A){
    string second=free[0],q=free[1],f=free[2];var sigma=new[]{first,second};
    var p=new List<R>();int k=1;
    foreach(string a in A.Where(a=>a!=first)){
     string code=k==A.Length-1?Rep(second,2*k-1):Rep(second,k)+first+Rep(second,k);
     p.Add(new R(a,code));k++;
    }
    foreach(string a in sigma)p.Add(new R(a+q,q+a));
    foreach(string a in sigma)p.Add(new R(a+f,f));
    p.Add(new R(f,labels.First(t=>t!=yes)));
    for(int i=0;i<sigma.Length;i++){
     string tag=free[i+3];
     p.Add(new R(q+sigma[i],tag));
     foreach(string a in sigma)p.Add(new R(tag+a,a+tag));
     foreach(string a in sigma)p.Add(new R(a+tag,a==sigma[i]?q:f));
     p.Add(new R(tag,yes));
    }
    p.Add(new R(q,yes));
    // Choose safe short entry patterns. Output words must be normal forms.
    // A safe singleton also covers every pair containing that symbol.
    var safe=sigma.Where(a=>labels.All(word=>!word.Contains(a))).ToList();
    foreach(string a in safe)p.Add(new R(a,q+a));
    foreach(string a in sigma.Except(safe))foreach(string b in sigma.Except(safe))p.Add(new R(a+b,q+a+b));
    int saved=budget;budget=1800;Try(p);budget=saved;
   }
  }
 }


 void MorePlans(Dictionary<int,List<int>> plan){
  int max=plan.Keys.Max();string x=free[0],y=free[1];
  // Unary countdown: processing a full block of markers replaces it
  // by one marker. Thus a power encodes the number of positions to skip.
  for(int radix=2;radix<=3;radix++)for(int n=1;n<=Math.Min(max,64);n*=radix){
   foreach(bool rev in new[]{true,false}){
    var p=new List<R>{new R("",Rep(x,n),"once",rev?"end":"start")};
    foreach(string a in A)p.Add(rev?new R(a+Rep(x,radix),x+a):new R(Rep(x,radix)+a,a+x));
    foreach(string a in A)p.Add(new R(rev?a+x:x+a));
    Try(p);
   }
  }
  // Alternate a read at a tape boundary with a read at a separator.
  foreach(string sep in A.Except(B)){
   if(!X.All(s=>s.Count(c=>c==sep[0])==1))continue;
   foreach(bool rev in new[]{true,false}){
    string from=rev?"end":"start",to=rev?"start":"end";
    var p=new List<R>{new R("",x,"once",from),new R(rev?sep+x:x+sep)};
    foreach(string a in A.Except(new[]{sep}))p.Add(new R(rev?a+x:x+a,a,"",to));
    p.Add(new R(y,x,"",from));
    for(int i=0;i<A.Length;i++)if(A[i]!=sep)p.Add(new R(free[2+i],rev?y+A[i]:A[i]+y,"",to));
    for(int i=0;i<A.Length;i++)if(A[i]!=sep)p.Add(new R(rev?A[i]+sep:sep+A[i],rev?free[2+i]+sep:sep+free[2+i]));
    Try(p);
   }
  }
  ExtraWalks(plan);
 }

 void ExtraWalks(Dictionary<int,List<int>> plan){
  string x=free[0],y=free[1];
  // Repeatedly peel opposite endpoints, caching the last letter in
  // a unary message. Decode only if the other side is empty.
  foreach(bool rev in new[]{true,false}){
   var p=new List<R>();
   string from=rev?"end":"start",to=rev?"start":"end";
   for(int i=A.Length-1;i>=0;i--){
    string t=Rep(y,i+1);
    p.Add(new R(rev?t+x:x+t,A[i],from,"return"));
   }
   foreach(string a in A)p.Add(new R(rev?x+a:a+x));
   p.Add(new R(y));
   for(int i=0;i<A.Length;i++){
    string t=Rep(y,i+1);
    p.Add(new R(A[i],rev?t+x:x+t,from,to));
   }
   Try(p);
  }
  Counter(plan);
 }



 void Counter(Dictionary<int,List<int>> plan){
  int max=plan.Keys.Max();
  // Fit affine multiplicities. A second marker protects copies while
  // remaining counter units slide through the output.
  string x=free[0],y=free[1];
  foreach(bool rev in new[]{false,true}){
   Func<string,string> flip=v=>rev?new String(v.Reverse().ToArray()):v;
   for(int slope=1;slope<=3;slope++)for(int initial=1;initial<=3;initial++){
    if(!plan.All(kv=>kv.Value.SequenceEqual(Enumerable.Range(0,kv.Key).SelectMany(i=>Enumerable.Repeat(i,initial+slope*(rev?kv.Key-1-i:i))))))continue;
    var p=new List<R>{new R("",Rep(x,2*initial-1),"once",rev?"end":"start")};
    foreach(string a in A)p.Add(new R(flip(x+x+a),flip(a+y+a+x+x)));
    foreach(string a in A)p.Add(new R(flip(x+y+a),flip(y+a+x)));
    foreach(string a in A)p.Add(new R(flip(x+a),flip(a+Rep(x,1+2*slope))));
    p.Add(new R(x));p.Add(new R(y));Try(p);
   }
   // Infer one contiguous gap in each projection and encode its offset
   // by a radix counter. The shortest length can double as the base token.
   var offsets=new Dictionary<int,int>();
   foreach(var kv in plan){
    var src=Enumerable.Range(0,kv.Key).ToList();
    int idx=src.FirstOrDefault(i=>!kv.Value.Contains(i));
    if(kv.Key<1||!src.Where(i=>i!=idx).SequenceEqual(kv.Value))break;
    offsets[kv.Key]=rev?kv.Key-idx-1:idx;
   }
   if(offsets.Count!=plan.Count)continue;
   string q=free[2],tick=free[3],from=rev?"end":"start";
   int min=offsets.Keys.Min();
   for(int radix=2;radix<=4;radix++){
    if(offsets.Values.Max()>7||Math.Pow(radix,offsets.Values.Max())*(min+1)+max>250)continue;
    string token=y+Rep(x,min);
    var p=new List<R>{new R("",q,"once",from),new R(tick,x,"",from)};
    foreach(string a in A)p.Add(new R(flip(q+a),flip(a+q+tick)));
    p.Add(new R(q,y,"",from));
    foreach(int n in offsets.Keys.OrderByDescending(i=>i)){
     string code=String.Concat(Enumerable.Repeat(token,(int)Math.Pow(radix,offsets[n])));
     if(code!=y+Rep(x,n))p.Add(new R(flip(y+Rep(x,n)),flip(code)));
    }
    foreach(string a in A)p.Add(new R(flip(String.Concat(Enumerable.Repeat(token,radix))+a),flip(a+token)));
    foreach(string a in A)p.Add(new R(flip(token+a)));
    Try(p);
   }
  }
 }

 // Search commutative representations only if permutations have
 // consistent targets. Work on the quotient, then test the original rows.
 class Row{public string label;public int x,y;}
 void Histograms(){
  if(!ret||A.Length<2||A.Length>4)return;
  var h=new Dictionary<string,string>();
  for(int i=0;i<total;i++){
   string t=new String(X[i].OrderBy(c=>c).ToArray()),v;
   if(h.TryGetValue(t,out v)&&v!=Y[i])return;h[t]=Y[i];
  }
  if(h.Count>450)return;
  phase="Counts";
  if(anchor&&Y.All(s=>s.Length>0&&s.All(c=>c==s[0])&&A.Contains(s.Substring(0,1))))Balance();
  if(labels.Length==2)Thresholds(h);
 }
 // Compile cancellation machines. Each round removes one member of
 // each live class and stores one credit. A partial group may cross
 // more elements of its own class before merging with a new class.
 void Balance(){
  string token=free[0];
  foreach(var alphabet in Orders(A)){
   var sort=new List<R>();var pairs=new List<R>();
   for(int j=1;j<alphabet.Length;j++)for(int i=0;i<j;i++){
    sort.Add(new R(alphabet[j]+alphabet[i],alphabet[i]+alphabet[j]));
    pairs.Add(new R(alphabet[i]+alphabet[j],token,"","end"));
   }
   foreach(bool reverse in new[]{false,true}){
    string edge=reverse?"start":"end";
    Func<string,string> mirror=s=>reverse?new String(s.Reverse().ToArray()):s;
    for(int carry=0;carry<=alphabet.Length-2;carry++){
     var p=new List<R>(sort);
     for(int j=1;j<=carry;j++){
      string a=alphabet[j];
      p.Add(new R(token+a,a+token));
     }
     for(int j=carry+1;j<alphabet.Length;j++)p.Add(new R(token+alphabet[j],token,"","end"));
     foreach(var r in pairs)p.Add(new R(r.a,token,"",r.a[0]==alphabet[0][0]&&r.a[1]==alphabet[1][0]&&carry>0?"":"end"));
     foreach(string a in alphabet)p.Add(new R(a+token,a+a));
     Try(p.Select(r=>new R(mirror(r.a),mirror(r.b),"",r.t==""?"":edge)).ToList());
    }
   }
  }
 }
 // Points are sorted by descending first coordinate. A substring
 // u^i v^j is a rectangle test X>=i and Y>=j in this representation.
 // Enumerate maximal pure rectangles and recurse on uncovered points.
 bool Cover(List<Row> data,string u,string v,int depth,List<R> p){
  if(depth<=0)return false;
  if(data.All(r=>r.label==data[0].label)){
   p.Add(new R("",data[0].label,"","return"));return true;
  }
  if(depth==1)return false;
  foreach(string label in labels){
   int boundary=-1;bool newPoint=false;
   for(int i=0;i<data.Count;){
    int j=i;
    while(j<data.Count&&data[j].x==data[i].x){
     if(data[j].label!=label)boundary=Math.Max(boundary,data[j].y);
     j++;
    }
    for(int k=i;k<j;k++)if(data[k].y>boundary)newPoint=true;
    int a=data[i].x,b=boundary+1;
    if(newPoint){
     bool maximal=j==data.Count;
     if(!maximal){
      int k=j;
      while(k<data.Count&&data[k].x==data[j].x){
       if(data[k].label!=label&&data[k].y>=b)maximal=true;
       k++;
      }
     }
     if(maximal){
      var rest=data.Where(r=>r.x<a||r.y<b).ToList();
      if(rest.Count<data.Count){
       p.Add(new R(Rep(u,a)+Rep(v,b),label,"","return"));
       if(Cover(rest,u,v,depth-1,p))return true;
       p.RemoveAt(p.Count-1);
      }
      newPoint=false;
     }
    }
    i=j;
   }
  }
  return false;
 }
 void Thresholds(Dictionary<string,string> h){
  int longest=X.Max(t=>t.Length);
  if(longest==0||longest>14||A.Length>3)return;
  foreach(var order in Orders(A)){
   string u=order[0],v=order[1];
   int end=A.Length==2?0:Math.Min(24,2*longest+1);
   for(int weight=0;weight<=end;weight++){
    Check();count++;
    var rows=new List<Row>();var projected=new Dictionary<int,string>();
    foreach(var kv in h){
     int a=kv.Key.Count(c=>c==u[0]),b=kv.Key.Count(c=>c==v[0]);
     int x=a+weight*(kv.Key.Length-a-b),key=x*256+b;
     if(projected.ContainsKey(key)&&projected[key]!=kv.Value)break;
     projected[key]=kv.Value;
     rows.Add(new Row{x=x,y=b,label=kv.Value});
    }
    if(rows.Count!=h.Count)continue;
    var p=new List<R>();
    if(A.Length==3)p.Add(new R(order[2],Rep(u,weight)));
    p.Add(new R(v+u,u+v));
    var points=rows.OrderByDescending(r=>r.x).ToList();
    int bound=Math.Min(7,Math.Min(size-1,Math.Max(target,4))-p.Count);
    if(Cover(points,u,v,bound,p))Try(p);
   }
  }
 }
}
}



