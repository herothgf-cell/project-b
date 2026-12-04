using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

// F2 screenshot report acceptance (-screenshotReportCheck). Runs in a disposable player folder.
// Clipboard checks need a normal user desktop window (start it from Explorer, not a service shell).
public sealed class ScreenshotReportProbe : MonoBehaviour {
 int checks;string folder;
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Install(){if(Array.IndexOf(Environment.GetCommandLineArgs(),"-screenshotReportCheck")>=0)new GameObject("Screenshot report acceptance").AddComponent<ScreenshotReportProbe>();}
 void Check(bool condition,string message){if(!condition)throw new Exception(message);checks++;Debug.Log("SCREENSHOT_REPORT PASS "+message);}
 IEnumerator Start(){folder=Path.Combine(Directory.GetCurrentDirectory(),"artifacts/screenshot-report");Directory.CreateDirectory(folder);Application.runInBackground=true;var run=Run();
  while(true){object next;try{if(!run.MoveNext())break;next=run.Current;}catch(Exception e){Debug.LogException(e);File.WriteAllText(Path.Combine(folder,"result.txt"),"FAIL "+e);Application.Quit(1);yield break;}yield return next;}
  File.WriteAllText(Path.Combine(folder,"result.txt"),"PASS checks="+checks);Debug.Log("SCREENSHOT_REPORT_PLAYER_OK checks="+checks);Application.Quit(0);}
 IEnumerator WaitOpen(GameScreenshotReport report){float until=Time.realtimeSinceStartup+5;while(!report.IsOpen&&Time.realtimeSinceStartup<until)yield return null;}
 IEnumerator WaitIdle(RoadScreenshotEditor editor){float until=Time.realtimeSinceStartup+5;while(editor.Copying&&Time.realtimeSinceStartup<until)yield return null;yield return null;}
 IEnumerator Run(){
  DriveSession session=null;float until=Time.realtimeSinceStartup+180;
  while(!(session=FindObjectsOfType<DriveSession>().FirstOrDefault(s=>!s.IsSimulationBot))||!session.StartupReady){if(!session){var mode=FindObjectOfType<UnifiedModeBootstrap>();if(mode)mode.StartSingle();}if(Time.realtimeSinceStartup>until)throw new TimeoutException("Startup");yield return null;}
  session.business.preparing=false;session.paused=false;Time.timeScale=1;
  yield return new WaitForSecondsRealtime(1.5f);
  var report=session.GetComponent<GameScreenshotReport>();
  Check(report&&report.CanCapture,"F2 report available while driving");
  yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(folder,"before-f2.png"));yield return new WaitForSecondsRealtime(.4f);
  Check(report.Capture(),"capture starts");yield return WaitOpen(report);
  var editor=report.Editor;
  Check(report.IsOpen&&editor.Snapshot&&editor.Snapshot.width==Screen.width&&editor.Snapshot.height==Screen.height,"whole game frame captured");
  Check(session.paused&&Time.timeScale==0&&report.PausedGame,"single play pauses while editing");
  Check(session.ReportOpen&&session.FullMapOpen,"driving input gated while editing");
  var info=editor.Description;var p=session.taxi.transform.position;Debug.Log("SCREENSHOT_REPORT_DESCRIPTION "+info.Replace("\n"," | "));
  Check(info.Contains("위치 · ")&&info.Contains("x "+p.x.ToString("0.00",CultureInfo.InvariantCulture)+", z "+p.z.ToString("0.00",CultureInfo.InvariantCulture))&&info.Contains("가까운 교차로 J"),"current location attached");
  Check(info.Contains("\n상황 · 은계 영업")&&info.Contains("km/h"),"situation attached");
  var clock=session.business.ledger.Elapsed;yield return new WaitForSecondsRealtime(.5f);
  Check(session.business.ledger.Elapsed==clock,"operating clock frozen while editing");
  var box=new RoadScreenshotEditor.Annotation{tool=RoadScreenshotEditor.Box,color=Color.yellow};box.points.Add(new Vector2(.40f,.45f));box.points.Add(new Vector2(.62f,.72f));editor.AddAnnotation(box);
  var arrow=new RoadScreenshotEditor.Annotation{tool=RoadScreenshotEditor.Arrow,color=Color.red};arrow.points.Add(new Vector2(.22f,.25f));arrow.points.Add(new Vector2(.39f,.46f));editor.AddAnnotation(arrow);
  editor.AddNumber(new Vector2(.63f,.43f),Color.red);Check(editor.Memo=="1. ","number mark starts memo line 1");
  editor.SetMemo("1. 정지선 앞 차선이 끊겨 보여요\n버스 정류장 쪽 연석이 차로 안으로 들어와 있어요");
  editor.AddNumber(new Vector2(.30f,.62f),new Color(0,.5f,1));Check(editor.Memo.EndsWith("\n2. "),"second number adds line 2");
  editor.Undo();Check(!editor.Memo.Contains("2. ")&&editor.Items.Count==3,"undo removes the empty line 2");
  yield return new WaitForSecondsRealtime(.3f);yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(folder,"report-editor.png"));yield return new WaitForSecondsRealtime(.4f);
  editor.RequestCopy();yield return WaitIdle(editor);
  Debug.Log("SCREENSHOT_REPORT_STATUS "+editor.Status);
  Check(editor.CopyCount==1&&RoadImageClipboard.HasImage&&RoadImageClipboard.ReadText()=="","image-only clipboard copy");
  var png=RoadImageClipboard.ReadPng();var decoded=new Texture2D(2,2);
  Check(png!=null&&decoded.LoadImage(png)&&decoded.width==Mathf.RoundToInt(editor.Canvas.width*editor.UiScale)&&decoded.height==Mathf.RoundToInt(editor.Canvas.height*editor.UiScale),"clipboard PNG is the whole report canvas");
  Check(decoded.height>=Mathf.RoundToInt(editor.Picture.height*editor.UiScale)+60,"memo and location strip sit under the picture");
  File.WriteAllBytes(Path.Combine(folder,"clipboard-report.png"),png);Destroy(decoded);
  editor.SaveFolder=folder;editor.RequestSave();yield return WaitIdle(editor);
  var saved=editor.LastSavedPath;var text=File.Exists(Path.ChangeExtension(saved,".txt"))?File.ReadAllText(Path.ChangeExtension(saved,".txt")):"";
  Check(editor.SaveCount==1&&File.Exists(saved)&&text.Contains("정지선 앞 차선")&&text.Contains("위치 · ")&&text.Contains("상황 · "),"PNG with memo/location text saved");
  report.Close();Check(!report.IsOpen&&session.ReportOpen,"Esc frame still blocks other Esc handlers");yield return null;
  Check(!session.ReportOpen&&!session.paused&&Time.timeScale==1,"closing returns to driving");
  session.paused=true;Time.timeScale=0;yield return null;
  Check(report.Capture(),"capture from the pause menu");yield return WaitOpen(report);Check(report.IsOpen,"report opens from pause");
  report.Close();yield return null;Check(session.paused&&Time.timeScale==0,"pause state restored after closing");
  // On a real road the location line also names the road and lane (the start bay is indoors and has none).
  var graph=session.traffic.RoadGraph;int pick=-1;
  if(graph!=null)for(int i=0;i<graph.edges.Length;i++){var e=graph.edges[i];if(!e.TraversalDisabled&&e.change==0&&e.turn==0&&!string.IsNullOrEmpty(e.roadName)&&e.points!=null&&e.points.Length>=2){pick=i;break;}}
  Check(pick>=0,"named lane exists in the road graph");
  var lane=graph.edges[pick];int mid=lane.points.Length/2;var from=lane.points[mid-1].V();var to=lane.points[mid].V();var along=to-from;along.y=0;
  session.taxi.transform.SetPositionAndRotation((from+to)*.5f+Vector3.up*.3f,Quaternion.LookRotation(along.sqrMagnitude>.0001f?along.normalized:Vector3.forward));
  var onRoad=report.Describe();Debug.Log("SCREENSHOT_REPORT_ON_ROAD lane="+lane.id+" road="+lane.roadName+" :: "+onRoad.Replace("\n"," | "));
  Check(onRoad.Contains(" · 도로 ")&&onRoad.Contains(" · 차로 ")&&onRoad.Contains("가까운 교차로 J"),"road and lane named on a road");
  Check(session.GetComponent<DriveHUD>().DrivingHelpText.Contains("F2 스샷"),"help lists F2");
 }
}
