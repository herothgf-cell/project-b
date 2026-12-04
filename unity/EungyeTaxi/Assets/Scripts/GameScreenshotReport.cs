using System;
using System.Collections;
using System.Globalization;
using System.Text;
using UnityEngine;

// F2 in-game screenshot report (user request 2026-12-04, modelled on the subway project's F2).
// Freezes the current frame (3D + HUD), pauses play, and opens the shared annotation editor with
// the taxi's location (region, x/z, heading, road/lane, nearest junction) and situation attached.
// The copied image carries the picture, marks, problem memo and these location lines together.
public sealed class GameScreenshotReport : MonoBehaviour {
 public DriveSession session;
 public RoadScreenshotEditor Editor {get;private set;}
 public bool IsOpen {get{return Editor!=null&&Editor.IsOpen;}}
 public bool ClosedThisFrame {get{return Time.frameCount==closedFrame;}}
 public bool Busy {get;private set;}
 public bool PausedGame {get;private set;}
 public int CaptureCount {get;private set;}
 int closedFrame=-1;bool previousPause;float previousScale=1;
 static readonly CultureInfo Invariant=CultureInfo.InvariantCulture;
 void Awake(){Editor=new RoadScreenshotEditor(this){Title="스크린샷 · 문제점 표시 (F2)",BackLabel="게임으로 · Esc",FilePrefix="eungye-shot"};Editor.Closed=OnEditorClosed;}
 public bool CanCapture {get{
  if(!session||session.IsSimulationBot||!session.StartupReady||Busy||IsOpen||session.EditorOpen)return false;
  if(session.business&&session.business.IntroInputBlocked)return false;
  if(session.simulationMatch&&session.simulationMatch.Finished)return false;
  var settings=session.GetComponent<DrivingSettingsPanel>();if(settings&&settings.RoadOverview&&settings.RoadOverview.IsOpen)return false;  // it has its own capture
  return true;}}
 void Update(){
  if(!session||session.IsSimulationBot)return;
  if(IsOpen){
   // Esc first leaves a text box (keeps the memo), a second Esc returns to the game.
   if(Input.GetKeyDown(KeyCode.Escape)&&!Editor.Copying){if(Editor.TextFocused)Editor.ReleaseFocus();else Close();}
   return;
  }
  if(Input.GetKeyDown(KeyCode.F2))Capture();
 }
 public bool Capture(){if(!CanCapture)return false;StartCoroutine(CaptureFrame());return true;}
 IEnumerator CaptureFrame(){
  Busy=true;yield return new WaitForEndOfFrame();
  Texture2D shot=null;try{shot=ScreenCapture.CaptureScreenshotAsTexture();}catch(Exception e){Debug.LogWarning("Screenshot report capture: "+e.Message);}
  Busy=false;if(!shot){Debug.LogWarning("Screenshot report capture returned no image");yield break;}
  string info;try{info=Describe();}catch(Exception e){Debug.LogWarning("Screenshot report location: "+e);info="위치 정보를 읽지 못했어요";}
  previousPause=session.paused;previousScale=Time.timeScale;
  // Online LAN keeps running for the other players; single play and the local bot match freeze.
  PausedGame=!PvpNativeLan.RunningOnline;if(PausedGame){session.paused=true;Time.timeScale=0;}
  Editor.Open(shot,info,new Vector2(-1,-1));CaptureCount++;
  Debug.Log("SCREENSHOT_REPORT_OPEN "+shot.width+"x"+shot.height+" "+info.Replace("\n"," | "));
 }
 public void Close(){if(IsOpen)Editor.Close();}
 void OnEditorClosed(){
  closedFrame=Time.frameCount;if(!PausedGame)return;PausedGame=false;
  if(!session)return;
  if(session.simulationMatch&&session.simulationMatch.Finished){session.paused=true;Time.timeScale=0;}
  else{session.paused=previousPause;Time.timeScale=previousPause?0:previousScale>0?previousScale:1;}
 }
 void OnDisable(){Close();}
 static string Compass(float heading){string[] names={"북","북동","동","남동","남","남서","서","북서"};return names[Mathf.RoundToInt(Mathf.Repeat(heading,360)/45f)%8];}
 static string F(float value,string format){return value.ToString(format,Invariant);}
 // Two lines: where the taxi is, then what the game was doing. Kept short enough to read in a chat image.
 public string Describe(){
  var map=session.world.map;var taxi=session.taxi.transform;var p=taxi.position;float heading=Mathf.Repeat(taxi.eulerAngles.y,360);
  string id=string.IsNullOrEmpty(map.mapId)?(HdRouteTrial.Enabled?"route42":"unknown"):map.mapId;
  var where=new StringBuilder("위치 · ");where.Append(id=="unknown"?"지역 미지정":MapCatalog.Name(id)).Append(" (").Append(id).Append(")");
  where.Append(" · x ").Append(F(p.x,"0.00")).Append(", z ").Append(F(p.z,"0.00")).Append(" · 방향 ").Append(F(heading,"0")).Append("° ").Append(Compass(heading));
  var graph=session.traffic?session.traffic.RoadGraph:null;
  if(graph!=null){float at;int edge=graph.Nearest(p,taxi.forward,out at);if(edge>=0){var e=graph.edges[edge];if(!string.IsNullOrEmpty(e.roadName))where.Append(" · 도로 ").Append(e.roadName);if(!string.IsNullOrEmpty(e.id))where.Append(" · 차로 ").Append(e.id);}}
  TrafficJunction nearest=null;float distance=float.MaxValue;
  if(session.traffic)foreach(var j in session.traffic.junctions){var d=j.center-p;d.y=0;if(d.magnitude<distance){distance=d.magnitude;nearest=j;}}
  where.Append(" · 가까운 교차로 ").Append(nearest==null?"없음":nearest.name+" ("+F(distance,"0.0")+"m)");
  var state=new StringBuilder("상황 · ");
  state.Append(session.simulationMatch?(PvpNativeLan.RunningOnline?"PvP LAN":"PvP 연습 경기"):"은계 영업");
  var business=session.business;
  if(business&&business.ledger!=null&&!session.simulationMatch)state.Append(" · ").Append(business.ledger.Day).Append("일차");
  if(session.dayLight){double hour=Math.Max(0,session.dayLight.ClockHour);int minutes=(int)Math.Round(hour*60)%(24*60);state.Append(" ").Append((minutes/60).ToString("00",Invariant)).Append(":").Append((minutes%60).ToString("00",Invariant));}
  if(business&&business.preparing)state.Append(" · 영업 준비");
  else if(session.jobs)state.Append(session.jobs.trip.State==TripState.OnTrip?" · 승객 탑승":session.jobs.trip.State==TripState.ToPickup?" · 손님 태우러 가는 중":" · 빈차");
  state.Append(" · ").Append(F(Mathf.Abs(session.taxi.Speed)*3.6f,"0")).Append("km/h");
  if(session.paused)state.Append(" · 일시정지 중");
  if(!string.IsNullOrEmpty(map.editorRevision))state.Append(" · ").Append(map.editorRevision);
  state.Append(" · ").Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss",Invariant));
  return where+"\n"+state;
 }
 void OnGUI(){
  if(!IsOpen)return;
  float scale=Mathf.Min(1,Mathf.Min(Screen.width/1000f,Screen.height/600f)),width=Screen.width/scale,height=Screen.height/scale;
  var old=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
  // A modal window keeps clicks and keys away from the game HUD underneath while editing.
  try{GUI.depth=-900;GUI.ModalWindow(94017,new Rect(0,0,width,height),id=>Editor.Draw(width,height,scale),GUIContent.none,GUIStyle.none);}
  finally{GUI.matrix=old;}
 }
}
