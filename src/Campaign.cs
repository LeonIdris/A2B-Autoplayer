using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using BepInEx;
namespace A2BAI {
public partial class Player {
 bool campaign,miniOnly,checkedRequest,miniPlaying;
 int attempts,high,stage,actions;
 MiniGameManager mini; DicePlanner planner;
 HashSet<string> tried=new HashSet<string>();
 string request{get{return Path.Combine(Paths.ConfigPath,"Autoplayer.start-once");}}
 void StartSuite(bool justDice){
  if(active||campaign)return;
  mode=justDice?"盘古计划":"全成就";finished=false;location="—";e=null;mini=null;planner=null;
  if(!justDice){
   try{
    if(Complete())return;
    if(FindObjectOfType<MiniGameManager>()){Log("请返回主菜单再补成就");return;}
    if(Steamworks.SteamClient.IsValid){
     var locked=Steamworks.SteamUserStats.Achievements.Where(z=>!z.State).Select(z=>z.Identifier).ToArray();
     if(locked.Length>0&&locked.All(x=>x=="pangu"||x=="pangu40"))justDice=true;
    }
   }catch(Exception ex){Log("Steam / "+ex.Message);return;}
  }
  tried.Clear();campaign=true;miniOnly=justDice;paused=false;stage=0;attempts=high=0;e=null;miniPlaying=false;
  Log("Campaign start");wait=Time.realtimeSinceStartup+.35f;
 }
 void Finish(string why){campaign=false;Report();Halt(why);}
 bool Complete(){
  if(!Steamworks.SteamClient.IsValid)return false;
  var all=Steamworks.SteamUserStats.Achievements.ToArray();
  if(all.Length<18||all.Any(z=>!z.State))return false;
  Halt("Steam 18/18 · 全部成就已完成");return true;
 }
 void Report(){
  if(!Steamworks.SteamClient.IsValid)return;
  try{
   var all=Steamworks.SteamUserStats.Achievements.ToArray();
   Log("Steam "+all.Count(z=>z.State)+"/"+all.Length+"  locked: "+String.Join(" ",all.Where(z=>!z.State).Select(z=>z.Identifier).ToArray()));
  }catch(Exception ex){Logger.LogWarning(ex.Message);}
 }
 void AfterPuzzle(){active=false;stage=0;submitted=false;m.ReturnToMenu();m=null;wait=Time.realtimeSinceStartup+.7f;}
 void PlanNext(NewMenuManager home){
  var targets=g.levels.Where(l=>System.Text.RegularExpressions.Regex.IsMatch(l.id??"",@"^c\d+_\d+_")).ToArray();
  int bonus=targets.Count(l=>g.sv.data.Any(r=>r.id==l.id&&r.solved&&r.challenge_line>0&&r.challenge_line<l.line));
  var todo=targets.Where(l=>!g.sv.data.Any(r=>r.id==l.id&&r.challenge)).ToArray();
  Logger.LogInfo("Tasks "+targets.Length+" pending "+todo.Length+" bonus "+bonus);
  if(!miniOnly&&(todo.Length>0||bonus<10)){
   var chosen=todo.Length>0?todo.First():targets.Where(l=>!tried.Contains(l.id)&&l.line>1&&!g.sv.data.Any(r=>r.id==l.id&&r.challenge_line>0&&r.challenge_line<l.line)).OrderByDescending(l=>l.line).FirstOrDefault();
   if(chosen.id==null){Finish("No shorter candidate");return;}
   tried.Add(chosen.id);next=chosen.id;Locate(next);stage=1;g.ChooseLevel(chosen);wait=Time.realtimeSinceStartup+.65f;return;
  }
  if(!miniOnly){
   if(Complete())return;
   if(!Steamworks.SteamClient.IsValid||!Steamworks.SteamUserStats.Achievements.Any(z=>!z.State&&(z.Identifier=="pangu"||z.Identifier=="pangu40"))){Finish("请检查 Steam 成就状态");return;}
  }
  location="盘古计划";e=null;Report();stage=2;home.Pangu();wait=Time.realtimeSinceStartup+.6f;
 }
 bool CampaignTick(){
  float now=Time.realtimeSinceStartup;
  if(!checkedRequest&&now>3&&g){
   checkedRequest=true;
#if SMOKE
   if(Environment.GetEnvironmentVariable("A2B_TEST_MODE")=="main")MainRun(true);else StartSuite(Environment.GetEnvironmentVariable("A2B_TEST_MODE")=="dice");
#else
   if(File.Exists(request)&&File.ReadAllText(request).Trim()=="run"){
    File.Move(request,request+"."+DateTime.UtcNow.Ticks+".used");StartSuite(false);
   }
#endif
   if(campaign)return true;
  }
#if SMOKE
  if(now>300||checkedRequest&&!campaign&&!active){
   if(!closing){closing=true;Log("Smoke end");wait=now+2;return true;}Application.Quit();return true;
  }
#endif
  if(!campaign)return false;
  if(paused)return true;
  if(active)return false;
  if(stage==0){
   var home=FindObjectOfType<NewMenuManager>();
   if(home){PlanNext(home);return true;}
   var current=FindObjectOfType<Manager>();
   if(current&&current.gameState!=GameState.Run){current.ReturnToMenu();wait=now+.6f;return true;}
   if(FindObjectOfType<MiniGameManager>()){stage=2;return true;}
   Finish("Open main menu first");return true;
  }
  if(stage==1){
   Manager current=FindObjectOfType<Manager>();
   if(!current||g.level.id!=next){Finish("Scene changed");return true;}
   Begin(current);if(!active){Finish(status);return true;}
   return true;
  }
  if(stage==3){location="盘古计划 · 第 "+attempts+" 局 · "+high+" 分";Report();campaign=false;finished=true;return true;}
  if(!mini)mini=FindObjectOfType<MiniGameManager>();
  if(!mini||mini.testMode){Finish("Dice mode unavailable");return true;}
  if(mini.state==MiniGameState.EndGame&&miniPlaying){
   bool won=mini.project.Count==0;high=Math.Max(high,won?mini.vp:0);
   Log("Game "+attempts+" score "+mini.vp+" remaining "+mini.project.Count+" round "+(mini.round-1));
   miniPlaying=false;
   if(won&&mini.vp>=40){stage=3;wait=now+2;return true;}
  }
  if(mini.state==MiniGameState.BeforeGame||mini.state==MiniGameState.EndGame){
   if(attempts>=80){Finish("Retry limit");return true;}
   attempts++;actions=0;miniPlaying=true;mini.NewGame();planner=new DicePlanner(mini);wait=now+.14f;return true;
  }
  if(mini.state==MiniGameState.Action){
   if(planner==null){planner=new DicePlanner(mini);miniPlaying=true;}
   if(++actions>600){Finish("Action limit");return true;}
   if(actions==1)Logger.LogInfo("Rounds "+mini.max_round+" projects "+String.Join(" ",mini.project.Select(c=>c.GetType().Name).ToArray()));
   planner.Decide();
   status="Pangu "+attempts+"   "+mini.round+"/"+mini.max_round+"   VP "+mini.vp+"   best "+high;
#if SMOKE
   if(attempts==1||planner.last.Contains("rejected"))Logger.LogInfo(status+" "+planner.last);
   wait=now+.001f;
#else
   wait=now+.10f;
#endif
  }
  return true;
 }
 void CampaignPanel(){
  if(!campaign){
   GUILayout.BeginHorizontal();
   if(GUILayout.Button("18 / 全成就 · 补缺"))StartSuite(false);
   if(GUILayout.Button("Pangu / 盘古计划"))StartSuite(true);
   GUILayout.EndHorizontal();return;
  }
  if(stage==2&&planner!=null)GUILayout.Label(planner.last);
  GUILayout.BeginHorizontal();
  if(GUILayout.Button(paused?"Resume / 继续":"Pause / 暂停")){if(active)Toggle();else paused=!paused;}
  if(GUILayout.Button("Stop / 停止")){if(active&&submitted&&m&&m.gameState==GameState.Run)m.PauseRun();campaign=false;Halt("Stopped");}
  GUILayout.EndHorizontal();
 }
}
}
