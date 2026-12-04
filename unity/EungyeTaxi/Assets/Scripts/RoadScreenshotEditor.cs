using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using Object=UnityEngine.Object;

// Shared screenshot report editor (developer road overview and in-game F2 report).
// The copied image is exactly the canvas: picture + marks + problem memo + location strip.
// 2026-12-04: memo strip, box/number tools and PNG save, following the subway project's F2 editor.
public sealed class RoadScreenshotEditor {
 public const int Pen=0,Arrow=1,Text=2,Box=3,Number=4;
 public sealed class Annotation {public int tool;public Color color;public string text="";public int number;public readonly List<Vector2> points=new List<Vector2>();}
 public readonly List<Annotation> Items=new List<Annotation>();
 public Texture2D Snapshot {get;private set;}
 public bool IsOpen {get{return Snapshot;}}
 public string Description {get;private set;}
 public string Memo {get;private set;}="";
 public string Status {get;private set;}="";
 public int CopyCount {get;private set;}
 public int SaveCount {get;private set;}
 public string LastSavedPath {get;private set;}="";
 public bool Copying {get{return copying;}}
 public Rect Canvas {get;private set;}
 public Rect Picture {get;private set;}
 public float UiScale {get;private set;}=1;
 public string Title="도로 캡처 · 수정 내용 표시",BackLabel="도로 보기로 · Esc",FilePrefix="eungye-road",SaveFolder;
 public Action Closed;
 public const int MemoLimit=800;
 const string MemoControl="ShotMemo",TextControl="RoadAnnotationText";
 static readonly Color StripColor=new Color(.08f,.09f,.11f),InfoColor=new Color(.78f,.82f,.86f);
 static readonly Color[] Inks={Color.red,new Color(0,.5f,1),Color.yellow,Color.white};
 static Texture2D disc;
 readonly Stack<List<Annotation>> history=new Stack<List<Annotation>>();
 readonly MonoBehaviour owner;int tool,selected=-1;Color ink=Color.red;Annotation drawing;string note="수정할 내용을 입력하세요";Vector2 pin;bool copying,focusText,focusMemo,memoToEnd,memoFocused;
 public RoadScreenshotEditor(MonoBehaviour owner){this.owner=owner;}
 public int Tool {get{return tool;}set{tool=Mathf.Clamp(value,Pen,Number);drawing=null;selected=-1;}}
 public void Open(Texture2D image,string description,Vector2 marker){Reset();Snapshot=image;Description=description??"";pin=marker;Memo="";Status="펜·네모·화살표·번호로 표시하고, 아래 칸에 문제점을 적은 뒤 이미지 복사를 누르세요.";}
 public void Close(){bool was=IsOpen;Reset();if(was&&Closed!=null)Closed();}
 void Reset(){if(Snapshot)Object.Destroy(Snapshot);Snapshot=null;Items.Clear();history.Clear();drawing=null;selected=-1;copying=false;focusText=false;focusMemo=false;memoToEnd=false;}
 void Remember(){var copy=new List<Annotation>();foreach(var a in Items){var b=new Annotation{tool=a.tool,color=a.color,text=a.text,number=a.number};b.points.AddRange(a.points);copy.Add(b);}history.Push(copy);}
 public void AddAnnotation(Annotation item){Remember();Items.Add(item);}
 public void SetSelectedText(string value){note=value;if(selected<0||selected>=Items.Count||Items[selected].text==value)return;Remember();Items[selected].text=value;}
 public void SetMemo(string value){value=(value??"").Replace("\r","");Memo=value.Length>MemoLimit?value.Substring(0,MemoLimit):value;}
 public int NextNumber {get{int n=0;foreach(var a in Items)if(a.tool==Number)n=Mathf.Max(n,a.number);return n+1;}}
 // A number mark adds an empty "n. " memo line; undo removes that line only while it is still empty (subway rule).
 public Annotation AddNumber(Vector2 unit,Color color){var a=new Annotation{tool=Number,color=color,number=NextNumber};a.points.Add(unit);AddAnnotation(a);SetMemo(AddNumberLine(Memo,a.number));focusMemo=true;return a;}
 public static string AddNumberLine(string memo,int n){memo=memo??"";if(Regex.IsMatch(memo,"(^|\n)"+n+"\\."))return memo;var trimmed=memo.TrimEnd();return trimmed+(trimmed.Length>0?"\n":"")+n+". ";}
 public static string RemoveEmptyNumberLine(string memo,int n){return Regex.Replace(memo??"","(^|\n)"+n+"\\.[ \t]*$","");}
 public void Clear(){if(Items.Count==0)return;Remember();Items.Clear();selected=-1;drawing=null;}
 public void Undo(){if(history.Count==0)return;var before=new List<int>();foreach(var a in Items)if(a.tool==Number)before.Add(a.number);Items.Clear();Items.AddRange(history.Pop());drawing=null;
  foreach(var n in before)if(!Items.Exists(a=>a.tool==Number&&a.number==n))SetMemo(RemoveEmptyNumberLine(Memo,n));
  if(selected>=0&&selected<Items.Count&&Items[selected].tool==Text)note=Items[selected].text;else selected=-1;}
 public bool HandleShortcut(Event ev){if(copying||ev.type!=EventType.KeyDown||!ev.control||ev.shift||ev.keyCode!=KeyCode.Z)return false;
  // Ctrl+Z inside the memo stays the text box's own edit; elsewhere it undoes marks.
  if(memoFocused&&GUIUtility.keyboardControl!=0)return false;Undo();ev.Use();return true;}
 public bool TextFocused {get{return IsOpen&&GUIUtility.keyboardControl!=0;}}
 public void ReleaseFocus(){GUIUtility.keyboardControl=0;memoFocused=false;}
 public static Rect TextBounds(Annotation a,Rect picture,GUIStyle style){var content=new GUIContent(string.IsNullOrEmpty(a.text)?" ":a.text);float w=Mathf.Clamp(style.CalcSize(content).x,12,picture.width),h=Mathf.Clamp(style.CalcHeight(content,w),style.lineHeight+4,picture.height);var start=Pixel(a.points[0],picture);return new Rect(Mathf.Clamp(start.x,picture.x,picture.xMax-w),Mathf.Clamp(start.y,picture.y,picture.yMax-h),w,h);}
 public bool EditTextAt(Vector2 point,Rect picture,GUIStyle style){int hit=Items.FindLastIndex(a=>a.tool==Text&&TextBounds(a,picture,style).Contains(point));if(hit<0)return false;selected=hit;tool=Text;drawing=null;note=Items[hit].text;focusText=true;return true;}
 static Vector2 Unit(Vector2 p,Rect r){return new Vector2(Mathf.Clamp01((p.x-r.x)/r.width),Mathf.Clamp01((p.y-r.y)/r.height));}
 static Vector2 Pixel(Vector2 p,Rect r){return new Vector2(r.x+p.x*r.width,r.y+p.y*r.height);}
 static Texture2D Disc {get{if(disc)return disc;const int size=64;disc=new Texture2D(size,size,TextureFormat.RGBA32,false){name="Screenshot number disc",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
  for(int y=0;y<size;y++)for(int x=0;x<size;x++){float d=Vector2.Distance(new Vector2(x+.5f,y+.5f),new Vector2(size/2f,size/2f));disc.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(size/2f-d)));}disc.Apply();return disc;}}
 public string ReportText {get{var b=new StringBuilder();var memo=Memo.Trim();b.AppendLine(memo.Length>0?"문제점:\n"+memo:"문제점: (메모 없음)");b.AppendLine();b.Append(Description);return b.ToString();}}
 public string DefaultFolder {get{if(!string.IsNullOrEmpty(SaveFolder))return SaveFolder;var pictures=Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);return Path.Combine(string.IsNullOrEmpty(pictures)?Application.persistentDataPath:pictures,"EungyeTaxi");}}
 public void RequestCopy(){Request(false);}
 public void RequestSave(){Request(true);}
 void Request(bool save){if(IsOpen&&!copying&&owner){copying=true;GUIUtility.keyboardControl=0;owner.StartCoroutine(CaptureAfterFrame(save));}}
 IEnumerator CaptureAfterFrame(bool save){yield return new WaitForEndOfFrame();if(!IsOpen){copying=false;yield break;}
  int x=Mathf.RoundToInt(Canvas.x*UiScale),y=Mathf.RoundToInt(Screen.height-Canvas.yMax*UiScale),w=Mathf.RoundToInt(Canvas.width*UiScale),h=Mathf.RoundToInt(Canvas.height*UiScale);
  x=Mathf.Clamp(x,0,Screen.width-1);y=Mathf.Clamp(y,0,Screen.height-1);w=Mathf.Clamp(w,1,Screen.width-x);h=Mathf.Clamp(h,1,Screen.height-y);
  var image=new Texture2D(w,h,TextureFormat.RGB24,false);var prior=RenderTexture.active;
  try{RenderTexture.active=null;image.ReadPixels(new Rect(x,y,w,h),0,0);image.Apply();
   if(save){var folder=DefaultFolder;Directory.CreateDirectory(folder);var path=Path.Combine(folder,FilePrefix+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".png");File.WriteAllBytes(path,image.EncodeToPNG());File.WriteAllText(Path.ChangeExtension(path,".txt"),ReportText,new UTF8Encoding(true));LastSavedPath=path;SaveCount++;Status="저장했어요: "+path+" (같은 이름 .txt에 문제점·위치 글자)";}
   else{string error;if(RoadImageClipboard.Copy(image,Description,out error)){CopyCount++;Status="이미지 복사 완료 · 채팅에 Ctrl+V로 붙여넣으세요. (문제점과 위치가 사진 아래에 함께 들어갑니다)";}else Status=error;}}
  catch(Exception e){Debug.LogWarning(e);Status=save?"PNG 저장에 실패했어요. 다시 시도해 주세요.":"이미지 복사에 실패했어요. 다시 시도해 주세요.";}
  finally{RenderTexture.active=prior;Object.Destroy(image);copying=false;}
 }
 GUIStyle MemoStyle(){var s=new GUIStyle(GUI.skin.textArea){font=KoreanText.BoldFont,fontSize=19,wordWrap=true,padding=new RectOffset(8,8,5,5),margin=new RectOffset(0,0,0,0)};
  foreach(var state in new[]{s.normal,s.hover,s.focused,s.active,s.onNormal,s.onHover,s.onFocused,s.onActive}){state.background=null;state.textColor=Color.white;}return s;}
 public void Draw(float width,float height,float scale){
  if(!IsOpen)return;UiScale=scale;HandleShortcut(Event.current);var button=KoreanText.Button(16);var label=new GUIStyle(GUI.skin.label){font=KoreanText.Font,fontSize=16,wordWrap=true};label.normal.textColor=CasualUI.Ink;var textStyle=new GUIStyle(label){fontSize=20,fontStyle=FontStyle.Bold,padding=new RectOffset(4,4,2,2)};
  GUI.color=CasualUI.Canvas;GUI.DrawTexture(new Rect(0,0,width,height),Texture2D.whiteTexture);GUI.color=Color.white;
  GUI.Label(new Rect(18,12,Mathf.Max(160,width-540),36),Title,KoreanText.Button(20));
  bool enabled=GUI.enabled;GUI.enabled=enabled&&!copying;
  if(GUI.Button(new Rect(width-498,12,160,38),"이미지 복사",CasualUI.Action(17)))RequestCopy();
  if(GUI.Button(new Rect(width-330,12,124,38),"PNG 저장",button))RequestSave();
  if(GUI.Button(new Rect(width-198,12,180,38),BackLabel,button)){Close();GUI.enabled=enabled;return;}
  string[] names={"펜","네모","화살표","번호","텍스트"};int[] tools={Pen,Box,Arrow,Number,Text};
  for(int i=0;i<tools.Length;i++)if(GUI.Button(new Rect(18+i*74,58,70,34),names[i],tool==tools[i]?CasualUI.Action(16):button)){tool=tools[i];drawing=null;selected=-1;GUIUtility.keyboardControl=0;}
  if(GUI.Button(new Rect(396,58,140,34),"되돌리기 Ctrl+Z",button))Undo();
  if(GUI.Button(new Rect(544,58,96,34),"모두 지우기",button))Clear();
  for(int i=0;i<Inks.Length;i++){GUI.backgroundColor=Inks[i];if(GUI.Button(new Rect(652+i*40,58,34,34),ink==Inks[i]?"●":"",button))ink=Inks[i];}GUI.backgroundColor=Color.white;
  if(tool==Text){GUI.SetNextControlName(TextControl);var edited=GUI.TextField(new Rect(822,58,Mathf.Max(120,width-840),34),note,160,new GUIStyle(GUI.skin.textField){font=KoreanText.Font,fontSize=17});if(edited!=note)SetSelectedText(edited);if(focusText){GUI.FocusControl(TextControl);focusText=false;}}
  else GUI.Label(new Rect(822,58,Mathf.Max(120,width-840),34),tool==Number?"이미지를 누르면 번호가 찍히고 아래 메모에 그 번호 줄이 생겨요.":"",label);
  // Freeze controls while copying, but keep image labels at their normal colors.
  GUI.enabled=enabled;
  // Layout: the strip under the picture holds the memo (edited in place) and the location/situation lines.
  var memoStyle=MemoStyle();var info=new GUIStyle(label){fontSize=15,padding=new RectOffset(10,10,0,0)};info.normal.textColor=InfoColor;
  float top=106,availableW=width-24,availableH=height-top-48;
  float pictureW=Mathf.Min(availableW,availableH*Snapshot.width/Mathf.Max(1f,Snapshot.height)),memoH=0,infoH=0,stripH=0,ratio=1;
  for(int pass=0;pass<2;pass++){
   // Same height while editing and copying, so the copied image matches the screen.
   memoH=Mathf.Min(memoStyle.CalcHeight(new GUIContent(Memo.Length>0?Memo:" "),pictureW),availableH*.42f);
   infoH=string.IsNullOrEmpty(Description)?0:info.CalcHeight(new GUIContent(Description),pictureW);stripH=8+memoH+(memoH>0?4:0)+infoH+8;
   ratio=Mathf.Max(.05f,Mathf.Min(availableW/Snapshot.width,(availableH-stripH)/Snapshot.height));pictureW=Snapshot.width*ratio;
  }
  var picture=new Rect((width-Snapshot.width*ratio)/2,top,Snapshot.width*ratio,Snapshot.height*ratio);Picture=picture;Canvas=new Rect(picture.x,picture.y,picture.width,picture.height+stripH);
  GUI.DrawTexture(picture,Snapshot,ScaleMode.StretchToFill,false);
  var ev=Event.current;if(!copying&&ev.type==EventType.MouseDown&&ev.button==0&&picture.Contains(ev.mousePosition)){
   var p=Unit(ev.mousePosition,picture);GUIUtility.keyboardControl=0;if(EditTextAt(ev.mousePosition,picture,textStyle)){}
   else if(tool==Text){var a=new Annotation{tool=Text,color=ink,text=note};a.points.Add(p);AddAnnotation(a);selected=Items.Count-1;focusText=true;}
   else if(tool==Number){AddNumber(p,ink);selected=-1;}
   else{drawing=new Annotation{tool=tool,color=ink};drawing.points.Add(p);drawing.points.Add(p);AddAnnotation(drawing);selected=-1;}ev.Use();
  }
  if(!copying&&ev.type==EventType.MouseDrag&&drawing!=null){var p=Unit(ev.mousePosition,picture);if(drawing.tool==Pen)drawing.points.Add(p);else drawing.points[1]=p;ev.Use();}
  if(ev.rawType==EventType.MouseUp&&drawing!=null){var a=drawing;drawing=null;
   // A click without a drag leaves no dot, box or arrow (and no undo step).
   if(Vector2.Distance(Pixel(a.points[0],picture),Pixel(a.points[a.points.Count-1],picture))<4&&(a.tool!=Pen||a.points.Count<=2)){Items.Remove(a);if(history.Count>0)history.Pop();}}
  foreach(var a in Items){var start=Pixel(a.points[0],picture);
   if(a.tool==Text){textStyle.normal.textColor=a.color;var r=TextBounds(a,picture,textStyle);GUI.color=new Color(0,0,0,.78f);GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;GUI.Label(r,a.text,textStyle);}
   else if(a.tool==Number){var r=new Rect(start.x-19,start.y-19,38,38);GUI.color=a.color==Color.white?CasualUI.Ink:Color.white;GUI.DrawTexture(r,Disc);GUI.color=a.color;GUI.DrawTexture(new Rect(r.x+3,r.y+3,32,32),Disc);GUI.color=Color.white;
    var n=new GUIStyle(textStyle){alignment=TextAnchor.MiddleCenter,padding=new RectOffset(0,0,0,0),fontSize=20};n.normal.textColor=a.color==Color.yellow||a.color==Color.white?CasualUI.Ink:Color.white;GUI.Label(r,a.number.ToString(),n);}
   else if(a.tool==Box&&a.points.Count>1){var end=Pixel(a.points[1],picture);var c1=new Vector2(start.x,end.y);var c2=new Vector2(end.x,start.y);HudGlyph.MapLine(start,c1,a.color,4,picture);HudGlyph.MapLine(c1,end,a.color,4,picture);HudGlyph.MapLine(end,c2,a.color,4,picture);HudGlyph.MapLine(c2,start,a.color,4,picture);}
   else{for(int i=1;i<a.points.Count;i++)HudGlyph.MapLine(Pixel(a.points[i-1],picture),Pixel(a.points[i],picture),a.color,4,picture);if(a.tool==Arrow&&a.points.Count>1){var end=Pixel(a.points[1],picture);var d=(end-start).normalized;var side=new Vector2(-d.y,d.x);HudGlyph.MapLine(end,end-d*20+side*10,a.color,4,picture);HudGlyph.MapLine(end,end-d*20-side*10,a.color,4,picture);}}
  }
  if(pin.x>=0&&pin.x<=1&&pin.y>=0&&pin.y<=1){var p=Pixel(pin,picture);HudGlyph.MapLine(p-Vector2.right*11,p+Vector2.right*11,Color.red,3,picture);HudGlyph.MapLine(p-Vector2.up*11,p+Vector2.up*11,Color.red,3,picture);}
  var strip=new Rect(Canvas.x,picture.yMax,Canvas.width,stripH);GUI.color=StripColor;GUI.DrawTexture(strip,Texture2D.whiteTexture);GUI.color=Color.white;
  if(memoH>0){var memoRect=new Rect(strip.x,strip.y+8,strip.width,memoH);
   if(!copying){GUI.color=new Color(1,1,1,.07f);GUI.DrawTexture(memoRect,Texture2D.whiteTexture);GUI.color=Color.white;}
   if(Memo.Length==0){var hint=new GUIStyle(memoStyle){font=KoreanText.Font};hint.normal.textColor=new Color(1,1,1,copying?.3f:.42f);GUI.Label(memoRect,copying?"(문제점 메모 없음)":"여기에 문제점을 적어 주세요 · Enter 줄바꿈 · 사진 아래에 함께 찍힙니다",hint);}
   GUI.SetNextControlName(MemoControl);var edited=GUI.TextArea(memoRect,Memo,MemoLimit,memoStyle);if(!copying&&edited!=Memo)SetMemo(edited);
   if(focusMemo&&!copying){GUI.FocusControl(MemoControl);focusMemo=false;memoToEnd=true;}
   else if(memoToEnd&&GUI.GetNameOfFocusedControl()==MemoControl){var editor=(TextEditor)GUIUtility.GetStateObject(typeof(TextEditor),GUIUtility.keyboardControl);editor.text=Memo;editor.MoveTextEnd();memoToEnd=false;}
   memoFocused=GUIUtility.keyboardControl!=0&&GUI.GetNameOfFocusedControl()==MemoControl;}
  if(infoH>0)GUI.Label(new Rect(strip.x,strip.yMax-8-infoH,strip.width,infoH),Description,info);
  GUI.enabled=enabled;GUI.Label(new Rect(18,height-42,width-36,38),Status,label);
 }
}
