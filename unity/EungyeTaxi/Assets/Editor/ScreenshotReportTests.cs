using System;
using UnityEngine;

// Model checks for the F2 screenshot report (2026-12-04): memo number lines, undo, limits and wiring.
public static class ScreenshotReportTests {
 static int checks;
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);checks++;}
 public static void Run(){
  checks=0;
  Check(RoadScreenshotEditor.AddNumberLine("",1)=="1. ","first number line");
  Check(RoadScreenshotEditor.AddNumberLine("문제 설명",2)=="문제 설명\n2. ","number line after memo");
  Check(RoadScreenshotEditor.AddNumberLine("1. 차선\n",1)=="1. 차선\n","existing number line is not duplicated");
  Check(RoadScreenshotEditor.RemoveEmptyNumberLine("1. 차선\n2. ",2)=="1. 차선","empty number line removed");
  Check(RoadScreenshotEditor.RemoveEmptyNumberLine("1. 차선\n2. 신호",2)=="1. 차선\n2. 신호","written number line kept");
  Check(RoadScreenshotEditor.RemoveEmptyNumberLine("12. ",1)=="12. ","other numbers untouched");
  var editor=new RoadScreenshotEditor(null);
  var first=editor.AddNumber(new Vector2(.5f,.5f),Color.red);
  Check(first.number==1&&editor.Memo=="1. "&&editor.NextNumber==2,"number mark adds a memo line");
  editor.SetMemo("1. 정지선 앞 차선 끊김");var second=editor.AddNumber(new Vector2(.6f,.5f),Color.red);
  Check(second.number==2&&editor.Memo=="1. 정지선 앞 차선 끊김\n2. ","second number line follows the memo");
  editor.Undo();Check(editor.Items.Count==1&&editor.Memo=="1. 정지선 앞 차선 끊김","undo removes the empty number line");
  editor.Undo();Check(editor.Items.Count==0&&editor.Memo=="1. 정지선 앞 차선 끊김","undo keeps a written memo line");
  editor.SetMemo(new string('가',RoadScreenshotEditor.MemoLimit+20)+"\r");Check(editor.Memo.Length==RoadScreenshotEditor.MemoLimit,"memo length limit");
  editor.SetMemo("");Check(editor.ReportText.StartsWith("문제점: (메모 없음)"),"saved text marks a missing memo");
  Check(RoadScreenshotEditor.Pen==0&&RoadScreenshotEditor.Arrow==1&&RoadScreenshotEditor.Text==2,"existing tool ids unchanged");
  var report=typeof(GameScreenshotReport);
  Check(report.GetMethod("Describe")!=null&&report.GetMethod("Capture")!=null&&report.GetProperty("CanCapture")!=null,"report capture and location api");
  Check(typeof(DriveSession).GetProperty("ReportOpen")!=null,"driving input gate");
  var go=new GameObject("screenshot help check");
  try{var hud=go.AddComponent<DriveHUD>();Check(hud.DrivingHelpText.Contains("F2 스샷"),"help lists F2");}
  finally{UnityEngine.Object.DestroyImmediate(go);}
  Debug.Log("SCREENSHOT_REPORT_MODEL_OK checks="+checks);
 }
 public static void Build(){Run();RoadAnnotationEditTests.Run();DevRoadReportTests.Run();DevRoadOverviewTests.Run();MenuConditionFollowupTests.Run();PrototypeBuild.BuildHybrid();}
}
