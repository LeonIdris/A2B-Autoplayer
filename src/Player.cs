using System;
using System.IO;
using System.Linq;
using System.Threading;
using BepInEx;
using UnityEngine;
namespace A2BAI {
[BepInPlugin("local.a2b.autoplayer","A=B Autoplayer","0.6.1")]
public partial class Player:BaseUnityPlugin {
 Engine e;
 Manager m;
 GlobalManager g;
 bool written,active,paused,submitted,menu,custom,hidden;
 string status="Open a puzzle / 打开关卡",id="",original="",next="";
 float wait;
 int panel;
 BepInEx.Configuration.ConfigEntry<bool> deep;
 int width{get{return deep.Value?48:10;}}
 string mode="待机",location="—";
 bool finished;
 string[] files;
 void Locate(string key){
  if(files==null)files=Directory.GetFiles(Path.Combine(Application.dataPath,"task"),"c*.a2b").Select(x=>Path.GetFileNameWithoutExtension(x)).Where(x=>System.Text.RegularExpressions.Regex.IsMatch(x,@"^c\d+_\d+_")).OrderBy(x=>int.Parse(x.Split('_')[0].Substring(1))).ThenBy(x=>int.Parse(x.Split('_')[1])).ToArray();
  int i=Array.IndexOf(files,key);
  if(i<0){location="自定义关卡";return;}
  var parts=key.Split('_');
  location="关卡 "+parts[0].Substring(1)+"-"+parts[1]+"     主线位置 "+(i+1)+" / "+files.Length;
 }
 void Dashboard(){
  bool busy=active||campaign;
  bool dice=campaign&&(stage>=2||miniOnly);
  string state=!busy?(finished?"已完成":mode=="待机"?"就绪":"已停止"):paused?"已暂停":dice?(stage==3?"结算中":"盘古对局"):!active||menu||!m?"切换中":submitted?"游戏判题":written?"准备提交":"求解中";
  var old=GUI.contentColor;
  GUI.contentColor=!busy?(finished?new Color(.4f,1f,.65f):mode=="待机"?Color.white:new Color(1f,.6f,.55f)):paused?new Color(1f,.8f,.3f):new Color(.45f,.88f,1f);
  GUILayout.Label("模式  "+mode+"       状态  "+state);
  GUI.contentColor=old;
  GUILayout.Label(dice?(mini?"第 "+attempts+" 局     回合 "+mini.round+" / "+mini.max_round+"     得分 "+mini.vp:"准备盘古计划"):location);
  SearchSwitch(busy,dice);
 }
 GUIStyle switchTitle,switchNote;
 void SearchSwitch(bool busy,bool dice){
  if(switchTitle==null){
   switchTitle=new GUIStyle(GUI.skin.label){fontSize=17,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleLeft};
   switchNote=new GUIStyle(GUI.skin.label){fontSize=12,alignment=TextAnchor.MiddleLeft};
   switchTitle.normal.textColor=Color.white;
   switchNote.normal.textColor=new Color(.88f,.94f,1f);
   switchTitle.hover.textColor=Color.white;switchNote.hover.textColor=Color.white;
  }
  GUILayout.Space(4);
  Rect r=GUILayoutUtility.GetRect(1,56,GUILayout.ExpandWidth(true));
  bool on=deep.Value;
  if(!busy&&GUI.Button(r,GUIContent.none,GUIStyle.none)){deep.Value=!on;on=deep.Value;}
  if(Event.current.type!=EventType.Repaint)return;
  Color old=GUI.color;
  bool hover=!busy&&r.Contains(Event.current.mousePosition);
  GUI.color=on?new Color(.02f,.39f,.29f):new Color(.19f,.25f,.35f);
  if(hover)GUI.color=Color.Lerp(GUI.color,Color.white,.09f);
  GUI.DrawTexture(r,Texture2D.whiteTexture);
  Rect track=new Rect(r.xMax-83,r.y+13,68,30);
  GUI.color=on?new Color(.19f,.96f,.64f):new Color(.60f,.66f,.75f);
  GUI.DrawTexture(track,Texture2D.whiteTexture);
  GUI.color=Color.white;
  GUI.DrawTexture(new Rect(track.x+(on?41:3),track.y+3,24,24),Texture2D.whiteTexture);
  GUI.Label(new Rect(r.x+12,r.y+3,r.width-100,27),on?"深搜  ON  /  已开启":"深搜  OFF  /  已关闭",switchTitle);
  GUI.Label(new Rect(r.x+12,r.y+28,r.width-100,23),dice?"盘古计划不使用搜索开关":(on?"深度搜索  ×48":"标准搜索  ×10")+(busy?"    运行中锁定":"    点击整行切换"),switchNote);
  GUI.color=old;
 }
 Rect rect=new Rect(12,12,394,446);
 void Log(string s){status=s;Logger.LogInfo(s);}
 void Awake(){deep=Config.Bind("Search","Deep",false,"Use a wider beam for puzzle search.");Log("Ready / 就绪  F8");}
 void OnDestroy(){if(e!=null)e.stop=true;}
 void Halt(string reason){
  finished=reason.StartsWith("Done /")||reason.StartsWith("WIN /")||reason.StartsWith("Steam 18/18");
  if(e!=null)e.stop=true;
  active=false;paused=false;menu=false;campaign=false;Log(reason);
 }
 void MainRun(bool first){
  if(active||campaign)return;
  mode="主线通关";finished=false;location="—";
  var cur=FindObjectOfType<Manager>();
  if(!first&&cur){Begin(cur);return;}
  if(!g||(!cur&&!FindObjectOfType<NewMenuManager>())){Log("请先返回主菜单");return;}
  if(cur&&(cur.gameState==GameState.Run||cur.gameState==GameState.Pause)){Log("请先重置");return;}
  next=g.levels.Select(x=>x.id).FirstOrDefault(x=>x!=null&&x.StartsWith("c1_1_"));
  if(next==null){Log("Missing first level");return;}
  Locate(next);e=null;submitted=false;active=menu=true;paused=false;m=null;
  if(cur)cur.ReturnToMenu();
  wait=Time.realtimeSinceStartup+.5f;Log("主线 / 从头开始");
 }
 void Begin(Manager a){
  if(!a||!g||g.level.id=="editor"||g.level.id=="sandbox"||g.level.input==null||g.level.output==null){Halt("Open a puzzle / 请进入关卡");return;}
  if(a.gameState==GameState.Run||a.gameState==GameState.Pause){Halt("Reset first / 请先重置");return;}
  m=a;id=g.level.id;panel=m.currentPanel;
  custom=g.level.workshop_id!=0||!g.levels.Any(x=>x.id==id)||g.custom_levels_workshop.Any(x=>x.id==g.level.id)||g.custom_levels.Any(x=>x.id==g.level.id);
  Locate(id);if(custom)mode="自定义";
  if(!custom){
   if(panel!=3)m.ChangePanel(3);
   panel=m.currentPanel;
   if(panel!=3){Halt("无法选择 AI 方案");return;}
   Logger.LogInfo("AI slot "+panel+" layout "+m.panel_btn_layout.transform.childCount);
  }
  original=m.program.inputField.text;
  active=true;written=false;paused=false;submitted=false;menu=false;
  e=new Engine(g.level.input.ToArray(),g.level.output.ToArray(),g.level.chapter,g.level.min_lines);
  var job=e;int w=width;
  var thread=new Thread(()=>job.Work(w));thread.IsBackground=true;thread.Priority=System.Threading.ThreadPriority.BelowNormal;thread.Start();
  Log("Searching / 搜索 "+id+" x"+w);
 }
 void Toggle(){
  paused=!paused;if(e!=null)e.pause=paused;
  if(submitted&&m){if(paused&&m.gameState==GameState.Run)m.PauseRun();else if(!paused&&m.gameState==GameState.Pause)m.Run(-1f);}
 }
 void Update(){
  try{Tick();}catch(Exception ex){Halt("Stopped / "+ex.Message);Logger.LogError(ex);}
 }
 void Tick(){
  if(Input.GetKeyDown(KeyCode.F8))hidden=!hidden;
  if(Time.realtimeSinceStartup<wait)return;
  if(!g)g=FindObjectOfType<GlobalManager>();
  if(CampaignTick())return;
  if(!active||paused)return;
  if(menu){
   if(!g||!FindObjectOfType<NewMenuManager>())return;
   var item=g.levels.FirstOrDefault(x=>x.id==next);
   if(item.id==null){Halt("Missing level "+next);return;}
   menu=false;submitted=false;m=null;g.ChooseLevel(item);wait=Time.realtimeSinceStartup+.55f;return;
  }
  if(!m){
   Manager a=FindObjectOfType<Manager>();
   if(a&&g&&g.level.id==next&&!submitted){Begin(a);return;}
   Halt("Scene changed / 场景变化");return;
  }
  if(!g||g.level.id!=id||m.currentPanel!=panel){Halt("Puzzle changed / 关卡已变");return;}
  if(!submitted){
   if(!e.done)return;
   if(campaign&&g.sv.data.Any(v=>v.id==id&&v.challenge&&v.challenge_line<=e.best.Split('\n').Length)){AfterPuzzle();return;}
   if(e.best==""){Halt(e.error==""?"No solution / 未找到，可重试":e.error);return;}
   if(!written){if(m.program.inputField.text!=original||m.gameState==GameState.Run||m.gameState==GameState.Pause){Halt("Editor changed / 编辑器已变");return;}
   if(!String.IsNullOrWhiteSpace(original)&&original.Trim()!=e.best.Trim()){
    if(custom){Halt("自定义关卡请切换空白方案");return;}
    m.ChangePanel(2);panel=m.currentPanel;original=m.program.inputField.text;
    if(panel!=2||(!String.IsNullOrWhiteSpace(original)&&original.Trim()!=e.best.Trim())){Halt("方案 2、3 均有不同代码，已保护");return;}
   }
   if(String.IsNullOrWhiteSpace(original)){m.program.inputField.text=e.best;m.OnEditProg();}
   if(m.program.inputField.text.Replace("\r","").Trim()!=e.best.Trim()){Halt("Editor rejected / 写入失败");return;}
   written=true;wait=Time.realtimeSinceStartup+.4f;return;}
   if(m.program.inputField.text.Trim()!=e.best.Trim()){Halt("Editor changed");return;}
   if(m.program.linenum.text.Split('\n').Count(s=>s.Trim()!="")<e.best.Split('\n').Length)m.program.linenum.text=String.Join("\n",Enumerable.Range(1,e.best.Split('\n').Length).Select(i=>i.ToString()).ToArray());
   submitted=true;Log("Testing / 游戏判题 "+id+" "+e.best.Replace("\n"," | "));m.Run(-1f);wait=Time.realtimeSinceStartup+.3f;return;
  }
  if(m.gameState==GameState.Run||m.gameState==GameState.Pause)return;
  if(m.gameState!=GameState.Win){Halt("Rejected / 游戏未通过 "+m.gameState);return;}
  Log("WIN "+id);
  if(campaign){AfterPuzzle();return;}
  if(custom){Halt("WIN / 自定义关卡完成");return;}

  int index=Array.IndexOf(files,id);
  if(index<0||index+1>=files.Length){Halt("Done / 已到末关");return;}
  next=files[index+1];Locate(next);menu=true;m.ReturnToMenu();m=null;wait=Time.realtimeSinceStartup+.45f;
 }
#if SMOKE
 bool closing;

#endif
 void OnGUI(){
  if(hidden)return;
  rect=GUILayout.Window(936621,rect,Draw,"A=B   /   AUTOPLAYER      F8");
 }
 void Draw(int n){
  Dashboard();
  GUILayout.Label(status);
  if(e!=null){
   GUILayout.Label(e.phase+"    "+e.count+" candidates    "+e.total+" tests");
   GUILayout.Label("Best / Target   "+(e.best==""?"–":e.best.Split('\n').Length.ToString())+" / "+e.target+"     "+(submitted&&m?m.running_test.ToString():""));
   GUILayout.Label(e.best==""?"":String.Join("\n",e.best.Split('\n').Take(5).ToArray()),GUILayout.Height(85));
  }
  GUILayout.FlexibleSpace();
  if(campaign)CampaignPanel();
  else if(!active){
   GUILayout.BeginHorizontal();
   if(GUILayout.Button("1-1 / 主线 · 从头开始",GUILayout.Height(34)))MainRun(true);
   if(GUILayout.Button("Start / 主线 · 从当前关",GUILayout.Height(34)))MainRun(false);
   GUILayout.EndHorizontal();
   CampaignPanel();
  }else{
   GUILayout.BeginHorizontal();
   if(GUILayout.Button(paused?"Resume / 继续":"Pause / 暂停",GUILayout.Height(32)))Toggle();
   if(GUILayout.Button("Stop / 停止",GUILayout.Height(32))){if(submitted&&m&&m.gameState==GameState.Run)m.PauseRun();Halt("Stopped / 已停止");}
   GUILayout.EndHorizontal();
  }
  GUI.DragWindow(new Rect(0,0,340,22));
 }
}
}

