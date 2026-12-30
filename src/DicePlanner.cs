using System;
using System.Collections.Generic;
using System.Linq;
namespace A2BAI {
// Each decision consumes only the visible dice, public costs, turn and cards.
// The game owns all resources, rolls, purchases and scoring.
class DicePlanner {
 class Move {
  public Card card;
  public List<Dice> dice=new List<Dice>();
  public List<int> faces=new List<int>();
  public int cost;
  public int loss;
  public void Add(Dice d,int face){
   dice.Add(d);faces.Add(face);
   cost+=Wild(d)?0:Math.Abs(face-d.val);
   loss=cost*20+dice.Sum(x=>(x.isPreserved?4:0)+(Wild(x)?5:0)+1);
  }
 }
 static bool Wild(Dice d){return d.diceType==DiceType.Wild;}
 MiniGameManager g;
 List<Dice> pool;
 HashSet<Card> blocked=new HashSet<Card>();int lastRound=-1;
 public string last="";
 public DicePlanner(MiniGameManager m){g=m;}
 static int Value(Card c){
  if(c is OmniMachine)return 115;
  if(c is Dome||c is Prospector||c is Replicant)return 105;
  if(c is Drone||c is Settlement||c is UnstablePrototype||c is SelfRepair)return 90;
  if(c is CloneMachine||c is BackupPlan||c is Tourist||c is Reactor20||c is Reactor25)return 84;
  if(c is Observatory||c is Transporter||c is Printer||c is Mad||c is TemporarySettlement)return 76;
  if(c is NanoBot||c is Bionic||c is Recycling||c is Dormant||c is Shuttle)return 55;
  return 10;
 }
 // Expand runs, straights, and independent groups into face multisets.
 IEnumerable<int[]> Shapes(string cost){
  if(String.IsNullOrEmpty(cost))yield break;
  int aa=cost.Any(c=>c>='a'&&c<='f')?6:1;
  for(int a=1;a<=aa;a++)for(int x=1;x<=(cost.Contains("x")?6:1);x++)for(int y=1;y<=(cost.Contains("y")?6:1);y++){
   int[] faces=cost.Select(c=>c>='1'&&c<='6'?c-'0':c=='x'?x:c=='y'?y:a+c-'a').ToArray();
   if(faces.All(f=>f>=1&&f<=6))yield return faces;
  }
 }
 Move Fit(Card card,int[] faces){
  if(faces.Length>pool.Count)return null;
  var m=new Move{card=card};var spare=new List<Dice>(pool);
  var need=new List<int>();
  foreach(int face in faces){
   Dice d=spare.FirstOrDefault(o=>o.val==face&&!Wild(o));
   if(!d)need.Add(face);else{m.Add(d,face);spare.Remove(d);}
  }
  foreach(int face in need.OrderByDescending(f=>spare.Min(o=>Math.Abs(o.val-f)) ).ToArray()){
   Dice d=spare.OrderBy(o=>Wild(o)?0:Math.Abs(o.val-face)).First();
   m.Add(d,face);spare.Remove(d);
  }
  return m;
 }
 // Dynamic programming on total pips or preserved-die parity weight.
 Move Total(Card card,int target,int parity=-1){
  Move[] dp=new Move[target+1];dp[0]=new Move{card=card};
  foreach(Dice d in pool){
   for(int i=target-1;i>=0;i--)if(dp[i]!=null){
    for(int f=1;f<=6;f++){
     if(parity>=0&&f%2!=parity)continue;
     int j=i+(parity<0?f:d.isPreserved?2:1);
     if(j>target)continue;
     var old=dp[i];var v=new Move{card=card,dice=new List<Dice>(old.dice),faces=new List<int>(old.faces),cost=old.cost};
     v.Add(d,f);if(dp[j]==null||v.loss<dp[j].loss)dp[j]=v;
    }
   }
  }
  return dp[target];
 }
 Move Plan(Card c,string pattern=null){
  if(c==null||blocked.Contains(c))return null;
  if(c is Vesta&&g.cardPurchase_cnt==0)return null;
  if(c is Herus&&g.played_card.OfType<AICenter>().Any(o=>o.energy<2))return null;
  if(c is MonoPole||c is MonoPole2)return null;
  if(c is Athena||c is University||c is Replicant){
   int n=c is Athena?4:2;
   var v=new Move{card=c};foreach(Dice d in pool.Where(Wild).Take(n))v.Add(d,d.val);
   return v.dice.Count==n?v:null;
  }
  if(c is Quetzalcoatl)return new[]{Total(c,10,0),Total(c,10,1)}.Where(v=>v!=null).OrderBy(v=>v.loss).FirstOrDefault();
  if(c.sumCost>0)return Total(c,c.sumCost);
  if(c is Herus)pattern="abcdef";
  if(c is TeKore)pattern="xxxxyyyy";
  string cost=pattern??c.cost;
  if(String.IsNullOrEmpty(cost)||cost.Length>pool.Count)return null;
  return Shapes(cost).Select(f=>Fit(c,f)).Where(v=>v!=null).OrderBy(v=>v.loss).FirstOrDefault();
 }
 bool Pay(Move m){
  if(m==null)return false;
  Card c=m.card;
  while(m.cost>g.mod){
   var discard=g.blueprint.Where(o=>o!=c&&o.gm).OrderBy(Value).FirstOrDefault();
   if(!discard)return false;
   int old=g.mod;discard.RClick();if(g.mod<=old)return false;
  }
  g.UnselectAllDice();
  for(int i=0;i<m.dice.Count;i++){
   var d=m.dice[i];int f=m.faces[i];
   for(int k=0;k<6&&d.val!=f;k++){
    int old=d.val;if(old<f)d.Plus();else d.Minus();
    if(d.val==old){blocked.Add(c);return false;}
   }
   d.Select(true);
  }
  bool active=c.inPlay;int before=c.energy;
  c.Click();
  last=c.GetType().Name+" "+String.Join("",m.faces.Select(x=>x.ToString()).ToArray());
  if(active?c.energy==before:!c.inPlay){blocked.Add(c);last+=" rejected "+g.message;}
  g.UnselectAllDice();return true;
 }
 bool Use(Card c,params Dice[] ds){
  if(!c||c.energy<=0||ds.Length==0||ds.Any(o=>!o)||blocked.Contains(c))return false;
  var m=new Move{card=c};foreach(var d in ds)m.Add(d,d.val);return Pay(m);
 }
 T Tool<T>() where T:Card{return g.played_card.OfType<T>().FirstOrDefault(c=>c.energy>0&&!blocked.Contains(c));}
 public void Decide(){
  if(g.state!=MiniGameState.Action||g.testMode)return;
  if(g.round!=lastRound){blocked.Clear();lastRound=g.round;}
  if(g.project.Count==0){End();return;}
  pool=g.dice.Concat(g.preserved_dice).Where(d=>d).OrderBy(d=>d.isPreserved).ThenBy(Wild).ToList();
  if(pool.Any(d=>!d.gm)||g.project.Concat(g.blueprint).Concat(g.played_card).Any(c=>!c.gm))return;
  var plans=g.project.Select(o=>Plan(o)).Where(m=>m!=null).OrderBy(m=>m.loss).ToArray();
  var goal=plans.FirstOrDefault();
  int budget=g.mod+g.blueprint.Count*(g.ability.Contains("Observatory")?2:1);
  if(goal!=null&&goal.cost<=budget&&Pay(goal))return;
  if(pool.Count==0){End();return;}
  if(Use(Tool<CloneMachine>(),pool.OrderByDescending(o=>o.val).First()))return;
  var spare=g.dice.Where(d=>!Wild(d)).ToArray();
  if(Use(Tool<Printer>(),spare.FirstOrDefault(d=>d.val==1)))return;
  if(Use(Tool<Reactor20>(),spare.FirstOrDefault(d=>d.val>1)))return;
  if(Use(Tool<Reactor25>(),spare.FirstOrDefault(d=>d.val>1&&d.val<6)))return;
  var buys=g.blueprint.Where(c=>Value(c)>10||g.project.Any(z=>z is Vesta)).Select(c=>Plan(c)).Where(m=>m!=null)
   .OrderByDescending(m=>Value(m.card)-m.loss/2).ToList();
  var buy=buys.FirstOrDefault(m=>m.cost<budget&&m.cost<=2);
  var reroll=Tool<AICenter>();
  if(goal!=null&&reroll&&!(goal.card is Herus)){
   var bad=goal.dice.Where((d,i)=>d.val!=goal.faces[i]&&d.diceType==DiceType.Basic).ToArray();
   if(Use(reroll,bad))return;
  }
  if(buy!=null&&Value(buy.card)>=72&&Pay(buy))return;
  var forge=Plan(Tool<Forge>(),"abc");
  if(forge!=null&&forge.cost==0&&forge.dice.All(d=>!d.isPreserved&&!Wild(d))&&Pay(forge))return;
  if(reroll&&spare.Length>0){
   var want=buys.FirstOrDefault();var basics=spare.Where(d=>d.diceType==DiceType.Basic).ToArray();
   if(want!=null&&want.cost>0)basics=basics.Where(d=>!want.dice.Contains(d)||want.faces[want.dice.IndexOf(d)]!=d.val).ToArray();
   if(Use(reroll,basics))return;
  }
  if(buy!=null&&Pay(buy))return;
  if(forge!=null&&forge.cost<=1&&forge.cost<=budget&&forge.dice.All(d=>!d.isPreserved&&!Wild(d))&&Pay(forge))return;
  var lab=Plan(Tool<Laboratory>(),"aa");
  if(g.blueprint_deck.Count>0&&lab!=null&&lab.cost==0&&lab.dice.All(d=>!d.isPreserved&&!Wild(d))&&Pay(lab))return;
  End();
 }
 void End(){last="End "+g.round;g.UnselectAllDice();g.RoundEnd();}
}
}
