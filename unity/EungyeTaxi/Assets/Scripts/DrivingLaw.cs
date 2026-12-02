using System.Collections.Generic;
using UnityEngine;

[System.Serializable] public sealed class DrivingLawSnapshot {
 public int observationVersion;public bool entryPresent,upstreamPresent;
 public float wrongSeconds,wrongDistance,clearSeconds;public bool wrongLatched;
 public LawEntrySnapshot entry;
 public UpstreamUturnSnapshot upstreamUturn;
}
[System.Serializable] public sealed class LawEntrySnapshot {
 public bool slowPresent;public SlowRightTurnState slow;public int necessaryBefore;
 public string junction,id;public int axis,sign;public Vector3 direction;public bool edited,uturnSigned,uturnAllowed,stopped,pedestrianYield,pedestrianConflict,encroached,entered;public SignalColor left;public RoadObservation observed;
}

// Observes law incidents; wrong-way evidence also feeds the separate passenger manner ledger.
public partial class DrivingLaw : MonoBehaviour {
 public DriveSession session;
 public LawLedger ledger=new LawLedger();
 public PrototypeIds ids=new PrototypeIds(System.Guid.NewGuid().ToString("N"));
 public PrototypeSettings settings=new PrototypeSettings();
 public string tripId="";
 public bool HistoryOpen {get{return showHistory;}}
 Vector3 previous; bool initialized,showHistory; Vector2 scroll;
 readonly Dictionary<string,bool> stops=new Dictionary<string,bool>();
 float speedingSeconds,limitSampleAt,speedRepeatUntil;bool speedRecorded,limitFromTable;
 // Limit of the road under the taxi: a map-editor sign, or the Eungye road table (RoadSpeedLimits). 0 = none.
 public float CurrentLimit {get;private set;}
 public bool WrongWay {get{return wrongLatched;}}
 // A violation recorded within the last few seconds of the shift clock (accident score records excluded).
 public bool RecentViolation(float seconds){var last=ledger.LastChanged;return last!=null&&last.HasViolation&&last.family!="accident"&&last.day==Day&&last.seconds>0&&session.business.ledger.Elapsed-last.seconds<=seconds;}
 void SampleLimit(){
  if(Time.time<limitSampleAt)return;limitSampleAt=Time.time+.2f;bool table=false;
  CurrentLimit=session&&session.traffic&&session.taxi?session.traffic.RoadSpeedLimit(session.taxi.transform.position,session.taxi.transform.forward,out table):0;limitFromTable=table;
 }
 // 2026-11-24 play-test round 2: inside the tolerance there is no record, but a crash while over the limit
 // adds points on top of the accident's own penalty. Recorded once per accident.
 public bool RecordSpeedingCrash(float speed){
  float limit=CurrentLimit;int penalty=RoadSpeedLimits.CrashPenalty;if(!limitFromTable||limit<=0||penalty<=0||!session||!session.business)return false;
  var e=new LawEvent{recoveryPolicyVersion=1,id=ids.Next("speed-crash"),day=Day,family="제한속도",action="제한속도 초과 중 사고",reason="제한 "+limit+"km/h 초과 상태에서 접촉",speed=speed,seconds=(float)session.business.ledger.Elapsed,occupied=session.jobs&&session.jobs.trip.State==TripState.OnTrip};
  e.Add("speed-crash",LawVerdict.Violation,penalty);ledger.Record(e);return true;
 }
 void CheckEditorSpeed(){
  float limit=CurrentLimit,kmh=session.taxi.body.velocity.magnitude*3.6f;
  float tolerance=limitFromTable?RoadSpeedLimits.Tolerance:(float)ContentTuning.Number("law.editorSpeed.toleranceKmh",3),hold=limitFromTable?RoadSpeedLimits.Seconds:(float)ContentTuning.Number("law.editorSpeed.seconds",2);
  if(limit<=0||kmh<=limit+tolerance){speedingSeconds=0;speedRecorded=false;return;}
  speedingSeconds+=Time.fixedDeltaTime;if(speedingSeconds<hold||speedRecorded)return;speedRecorded=true;
  // Table limits: one record per repeat window, so easing off and drifting over again is not a string of penalties.
  if(limitFromTable){if(Time.time<speedRepeatUntil)return;speedRepeatUntil=Time.time+RoadSpeedLimits.RepeatSeconds;}
  int penalty=limitFromTable?RoadSpeedLimits.PenaltyFor(kmh,limit):ContentTuning.Int("law.editorSpeed.penalty",5);
  var e=new LawEvent{recoveryPolicyVersion=1,id=ids.Next(limitFromTable?"speed-limit":"editor-speed"),day=Day,family=limitFromTable?"제한속도":"사용자 제한속도",action="제한속도 초과",reason=(limitFromTable?"제한 ":"게임 설정 ")+limit+"km/h · "+tolerance+"km/h 여유 초과 "+hold+"초",speed=session.taxi.body.velocity.magnitude,seconds=(float)session.business.ledger.Elapsed};e.Add(limitFromTable?"speed-limit":"editor-speed",LawVerdict.Violation,penalty);ledger.Record(e);
  if(limitFromTable&&kmh-limit>RoadSpeedLimits.HeavyOverKmh&&RoadSpeedLimits.PassengerPenalty>0&&session.manners&&session.jobs&&session.jobs.trip.State==TripState.OnTrip)session.manners.Deduct("speeding",RoadSpeedLimits.PassengerPenalty,"과속 · 손님이 불안해해요",RoadSpeedLimits.RepeatSeconds);
 }
 class Entry {public SlowRightTurnState slow;public int necessaryBefore;public bool edited,uturnSigned,uturnAllowed;public string uturnLane;public SignalColor left;public TrafficJunction junction;public Vector3 direction;public int axis,sign;public bool stopped,pedestrianYield,pedestrianConflict,encroached,entered;public RoadObservation observed;public string id;}
 Entry entry;
 readonly UpstreamUturnObserver upstreamUturn=new UpstreamUturnObserver();
 Vector3 previousCentre,previousHeading,centreEntryHeading;
 float centreReviewUntil,centreCooldown;
 public int Day {get{return session.business.ledger.Day;}}
 public bool StopRecorded(TrafficJunction junction){return entry!=null&&entry.junction==junction&&entry.stopped||stops.ContainsKey(junction.name+":0:1");}
 float wrongSeconds,wrongDistance,clearSeconds,wrongSampleSeconds;bool wrongLatched;
 public DrivingLawSnapshot CaptureObservation(){return new DrivingLawSnapshot{observationVersion=1,entryPresent=entry!=null,upstreamPresent=upstreamUturn.Capture()!=null,wrongSeconds=wrongSeconds,wrongDistance=wrongDistance,clearSeconds=clearSeconds,wrongLatched=wrongLatched,upstreamUturn=upstreamUturn.Capture(),entry=entry==null?null:new LawEntrySnapshot{slowPresent=entry.slow!=null,slow=entry.slow==null?null:entry.slow.Copy(),necessaryBefore=entry.necessaryBefore,junction=entry.junction.name,id=entry.id,axis=entry.axis,sign=entry.sign,direction=entry.direction,edited=entry.edited,uturnSigned=entry.uturnSigned,uturnAllowed=entry.uturnAllowed,stopped=entry.stopped,pedestrianYield=entry.pedestrianYield,pedestrianConflict=entry.pedestrianConflict,encroached=entry.encroached,entered=entry.entered,left=entry.left,observed=entry.observed.Copy()}};}
 public void RestoreObservation(DrivingLawSnapshot s){ResetObservation();if(s==null)return;BusinessProgress.NormalizeLawObservation(s);wrongSeconds=Mathf.Clamp(s.wrongSeconds,0,2);wrongDistance=Mathf.Clamp(s.wrongDistance,0,100);clearSeconds=Mathf.Clamp(s.clearSeconds,0,2);wrongLatched=s.wrongLatched;var e=s.entry;if(e!=null&&session.traffic&&e.axis>=0&&e.axis<2&&e.observed!=null){var j=session.traffic.junctions.Find(x=>x.name==e.junction);if(j!=null)entry=new Entry{slow=RestoreSlowTurn(e),necessaryBefore=e.necessaryBefore,junction=j,id=e.id,axis=e.axis,sign=e.sign,direction=e.direction,edited=e.edited,uturnSigned=e.uturnSigned,uturnAllowed=e.uturnAllowed,stopped=e.stopped,pedestrianYield=e.pedestrianYield,pedestrianConflict=e.pedestrianConflict,encroached=e.encroached,entered=e.entered,left=e.left,observed=e.observed.Copy()};}upstreamUturn.Restore(s.upstreamUturn);previousCentre=session.taxi.transform.position;previousHeading=session.taxi.transform.forward;previous=previousCentre+previousHeading*2;initialized=true;}
 public void ResetObservation(){initialized=false;entry=null;upstreamUturn.Reset();stops.Clear();wrongSeconds=wrongDistance=clearSeconds=wrongSampleSeconds=0;wrongLatched=false;centreReviewUntil=centreCooldown=0;}
 void ObserveCentreLine(TaxiController taxi,float now){
  var lines=session.world?session.world.CentreLines:null;
  var position=taxi.transform.position;var heading=taxi.transform.forward;
  var movement=position-previousCentre;
  if(lines==null||!initialized||movement.sqrMagnitude>9)centreReviewUntil=0;
  else if(centreReviewUntil>0){
   if(entry!=null){centreReviewUntil=0;previousCentre=position;previousHeading=heading;return;}
   bool uturn=Vector3.Dot(centreEntryHeading,heading)<-.55f;
   if(uturn||now>=centreReviewUntil){
    centreReviewUntil=0;centreCooldown=now+3;
    if(!wrongLatched){
     var e=new LawEvent{recoveryPolicyVersion=1,id=ids.Next("centre-line"),day=Day,tripId=tripId,family="direction",
      action=uturn?"비허용 유턴":"중앙선 침범",reason="지도에 표시된 황색 실선 중앙선을 차체 중심이 통과",
      speed=taxi.body.velocity.magnitude,seconds=(float)session.business.ledger.Elapsed,occupied=session.jobs.trip.State==TripState.OnTrip};
     e.Add(uturn?"L01":"L11",LawVerdict.Violation,uturn?ContentTuning.Int("law.redStraight.penalty",settings.redStraightPenalty):ContentTuning.Int("law.centreLine.penalty",1));
     ledger.Record(e);
     if(session.manners)session.manners.Deduct(uturn?"redmovement:"+e.id:"wrong-way:"+e.id,uturn?12:10,e.action,0);
     wrongLatched=true;
    }
   }
  }else if(now>=centreCooldown&&entry==null&&Vector3.Dot(movement,heading)>0&&lines.Crossed(previousCentre,position)){
   centreEntryHeading=previousHeading;
   centreReviewUntil=now+1.5f;
  }
  previousCentre=position;previousHeading=heading;
 }
 public void ObserveWrongWay(float seconds){
  if(PvpNativeLan.IsReplica(session)||PvpNativeLan.WaitingForWorld)return;
  if(seconds<=0||seconds>.5f||!session||!session.jobs||!session.jobs.nav||!session.taxi)return;
  var graph=session.jobs.nav.hd;var taxi=session.taxi;var velocity=taxi.body.velocity;velocity.y=0;float speed=velocity.magnitude;var pos=taxi.transform.position;
  if(speed<2||Vector3.Dot(velocity.normalized,taxi.transform.forward)<=.85f){wrongSeconds=wrongDistance=clearSeconds=wrongSampleSeconds=0;return;}
  wrongSampleSeconds+=seconds;if(wrongSampleSeconds<.2f)return;seconds=wrongSampleSeconds;wrongSampleSeconds=0;
  int best=-1;float nearest=float.MaxValue,runner=float.MaxValue,at=0;Vector3 tangent=Vector3.zero;
  if(graph!=null){best=graph.NearestPair(pos,out at,out nearest,out runner);if(best>=0)tangent=graph.paths[best].Tangent(at);}
  bool road=best>=0&&nearest<=1.2f&&runner-nearest>.35f&&!graph.edges[best].id.StartsWith("join:")&&graph.edges[best].change==0&&graph.edges[best].turn==0&&at>=10&&at<=graph.paths[best].length-10;
  if(road&&session.traffic)foreach(var j in session.traffic.junctions)if(j.SameLevel(pos)&&Vector3.Distance(pos,j.center)<Mathf.Max(j.halfWidth[0],j.halfWidth[1])+12){road=false;break;}
  bool forward=speed>=2&&Vector3.Dot(velocity.normalized,taxi.transform.forward)>.85f;
  float dot=Vector3.Dot(velocity.normalized,tangent);
  if(road&&forward&&dot>.8f){clearSeconds+=seconds;if(clearSeconds>=2)wrongLatched=false;}else clearSeconds=0;
  if(centreReviewUntil>0||!road||!forward||dot>=-.8f){wrongSeconds=wrongDistance=0;return;}
  wrongSeconds+=seconds;wrongDistance+=speed*seconds;if(wrongLatched||wrongSeconds<2||wrongDistance<8)return;
  wrongLatched=true;var e=new LawEvent{recoveryPolicyVersion=1,id=ids.Next("wrong-way"),day=Day,tripId=tripId,family="direction",action="역주행",junction=graph.edges[best].id,reason="방향이 정해진 차로 안에서 반대 방향 전진 2초·8m",speed=speed,seconds=(float)session.business.ledger.Elapsed,occupied=session.jobs.trip.State==TripState.OnTrip};e.Add("L10",LawVerdict.Violation,ContentTuning.Int("law.wrongWay.penalty",10));ledger.Record(e);if(session.manners)session.manners.Deduct("wrong-way:"+e.id,10,"역주행",0);
 }
 void FixedUpdate(){
  if(PvpNativeLan.IsReplica(session)||PvpNativeLan.WaitingForWorld)return;
  SampleLimit();
  if(!session||session.paused||session.business.ShowingSummary||session.business.EveningDrive)return;
  CheckEditorSpeed();var taxi=session.taxi;ObserveCentreLine(taxi,Time.time);ObserveWrongWay(Time.fixedDeltaTime);var front=taxi.transform.position+taxi.transform.forward*2;
  if(!initialized||Vector3.Distance(previous,front)>10){previous=front;initialized=true;entry=null;upstreamUturn.Reset();stops.Clear();return;}
  var upstream=upstreamUturn.Observe(session.world&&session.world.map!=null?session.world.map.editorDocument:null,session.traffic,previous,front,taxi.transform.forward,taxi.gameObject,()=>ids.Next("event"));
  if(upstream!=null){
   centreReviewUntil=0;
   var incident=UturnEvent(upstream.id,upstream.observation,upstream.allowed);incident.junction=upstream.junction;incident.tripId=tripId;incident.occupied=session.jobs.trip.State==TripState.OnTrip;incident.assisted=session.assisted&&session.assisted.Active;incident.speed=taxi.body.velocity.magnitude;incident.seconds=(float)session.business.ledger.Elapsed;ledger.RecordIncident(incident);
   if(!upstream.allowed&&session.manners)session.manners.Deduct("redmovement"+upstream.junction,12,"유턴 조건 위반",5);
   if(upstream.yieldViolated&&session.manners)session.manners.Deduct("yield"+upstream.junction,8,"유턴 양보 위반",5);
  }
  ObserveSlowTurn();
  if(entry!=null){
   var q=front-entry.junction.center;float along=Vector3.Dot(q,entry.direction),side=Vector3.Dot(q,TrafficSystem.Right(entry.direction));
   float edge=entry.junction.CrossingNearEdge(entry.axis);
   float beyondLine=Vector3.Dot(front-session.traffic.StopPosition(entry.junction,entry.axis,entry.sign),session.traffic.StopNormal(entry.junction,entry.axis,entry.sign));
   if(!entry.encroached&&entry.observed.known&&entry.observed.forward==SignalColor.Red&&entry.left!=SignalColor.Green&&!entry.uturnAllowed&&!(entry.observed.dedicated&&entry.observed.right==SignalColor.Green)&&beyondLine>TrafficJunction.StopLineEntryTolerance&&along< -entry.junction.halfWidth[1-entry.axis]&&taxi.body.velocity.magnitude<.05f){entry.encroached=true;var line=LawEvaluator.StopLine(entry.id,Day,entry.observed);line.tripId=tripId;line.junction=entry.junction.name;line.seconds=(float)session.business.ledger.Elapsed;ledger.RecordIncident(line);}
   if(beyondLine< -3){entry=null;previous=front;return;}
   var current=session.traffic.Observe(entry.junction,entry.axis,entry.sign,entry.direction,taxi.gameObject);if(taxi.body.velocity.magnitude<.05f&&side<edge&&current.known&&current.pedestrian!=PedestrianState.None&&current.pedestrian!=PedestrianState.Unknown)entry.pedestrianYield=true;
   // Encroachment is already recorded, but permission for actual junction entry may change while waiting.
   // Once the vehicle enters the junction, later green must not erase a genuine red entry.
   if(entry.encroached&&!entry.entered){entry.observed=current.Copy();entry.left=session.traffic.LeftEntrySignal(entry.junction,entry.axis,entry.sign,entry.edited?session.traffic.EditorLaneId(taxi.transform.position,taxi.transform.forward):null);if(entry.uturnSigned){string uturnLane=entry.uturnLane??session.traffic.EditorLaneId(taxi.transform.position,taxi.transform.forward);entry.uturnAllowed=current.PedestrianClear&&session.traffic.UturnPermitted(entry.junction,entry.axis,entry.sign,uturnLane);}entry.entered=along>= -entry.junction.halfWidth[1-entry.axis];}
   var walkers=session.traffic.ambientPedestrians;
   bool ambientLaw=walkers&&session.traffic.EungyeSingle&&!entry.edited&&!entry.junction.scenarioSignal;
   if(ambientLaw&&beyondLine>TrafficJunction.StopLineEntryTolerance&&(front-previous).sqrMagnitude>.0001f)
    entry.pedestrianConflict|=walkers.LawCrossingConflict(entry.junction,previous,front);
   bool right=side>edge,left=side< -edge,through=along>entry.junction.StopDistance(entry.axis)+3;
   bool reversed=Vector3.Dot(taxi.transform.forward,entry.direction)<-.7f;bool uturn=reversed&&(left||along< -entry.junction.StopDistance(entry.axis,entry.sign)-3);bool holdLeft=entry.uturnSigned&&left&&!uturn&&side> -edge-5;
   if(right||uturn||left&&!holdLeft||through){
    LawEvent e;
    if(right){var now=session.traffic.Observe(entry.junction,entry.axis,entry.sign,entry.direction,taxi.gameObject);now.forward=entry.observed.forward;now.dedicated=entry.observed.dedicated;now.right=entry.observed.right;if(ambientLaw)now.pedestrian=entry.pedestrianConflict||walkers.LawCrossingConflict(entry.junction,front,front+taxi.transform.forward*2)?PedestrianState.Crossing:PedestrianState.None;e=LawEvaluator.RightTurn(entry.id,Day,now,entry.stopped,settings,entry.pedestrianYield||(entry.stopped&&entry.observed.pedestrian!=PedestrianState.None&&entry.observed.pedestrian!=PedestrianState.Unknown));}
    else if(uturn){e=UturnEvent(entry.id,entry.observed,entry.uturnAllowed);if(!entry.uturnAllowed&&session.manners)session.manners.Deduct("redmovement"+entry.junction.name,12,"유턴 조건 위반",5);}
    else {e=LawEvaluator.Signal(entry.id,Day,entry.observed,left,entry.left,settings);if(left&&!entry.edited&&entry.junction.leftTurnMode==LeftTurnMode.Permissive)e.rules[0].verdict=!entry.observed.known||entry.observed.forward!=SignalColor.Red?LawVerdict.Deferred:LawVerdict.Violation;}
    var situation=session.GetComponent<RightTurnSituation>();if(right&&situation&&situation.Active&&situation.junction==entry.junction)e.scenario="R"+situation.variant;
    e.junction=entry.junction.name;e.tripId=tripId;e.occupied=session.jobs.trip.State==TripState.OnTrip;e.assisted=session.assisted.Active;e.speed=taxi.body.velocity.magnitude;e.seconds=(float)session.business.ledger.Elapsed;
    if(right)AddSlowTurnFinding(e);if(entry.encroached)e.Add("L09",LawVerdict.Violation,1);ledger.RecordIncident(e);entry=null;
   }
  }
  var training=session.GetComponent<ConfusionPractice>();var zones=session.GetComponent<ServiceLawZones>();
  if(entry==null)foreach(var j in session.traffic.junctions)for(int axis=0;axis<2;axis++)for(int sign=-1;sign<=1;sign+=2){
   if(!j.SameLevel(taxi.transform.position)||training&&training.Owns(j)||zones&&zones.Owns(j))continue;
   if(!j.signalized&&!j.scenarioSignal)continue;
   var dir=session.traffic.AxisDirection(j,axis)*sign;if(Vector3.Dot(taxi.transform.forward,dir)<.7f)continue;var stop=session.traffic.StopPosition(j,axis,sign);var planeNormal=session.traffic.StopNormal(j,axis,sign);
   float before=Vector3.Dot(previous-stop,planeNormal),after=Vector3.Dot(front-stop,planeNormal),lane=Vector3.Dot(front-j.center,TrafficSystem.Right(dir));string key=j.ApproachKey(axis,sign);
   if(after< -8||after>8)stops.Remove(key);
   if(!(after>=-3&&after<=TrafficJunction.StopLineEntryTolerance)&&!(before<TrafficJunction.StopLineEntryTolerance&&after>=TrafficJunction.StopLineEntryTolerance))continue;
   if((lane<=.15f||lane>=j.halfWidth[axis])&&!session.traffic.DirectedApproach(j,axis,sign,taxi.transform.position,taxi.transform.forward))continue;
   if(after>=-3&&after<=TrafficJunction.StopLineEntryTolerance&&taxi.body.velocity.magnitude<.05f)stops[key]=true;
   if(before<TrafficJunction.StopLineEntryTolerance&&after>=TrafficJunction.StopLineEntryTolerance){string laneId=session.traffic.ApproachLaneId(j,taxi.transform.position,taxi.transform.forward);var observed=session.traffic.Observe(j,axis,sign,dir,taxi.gameObject);bool uturnSigned=session.traffic.UturnCondition(laneId)!=null;entry=new Entry{edited=j.editorProgram!=null,left=session.traffic.LeftEntrySignal(j,axis,sign,laneId),junction=j,direction=dir,axis=axis,sign=sign,stopped=stops.ContainsKey(key),observed=observed,uturnSigned=uturnSigned,uturnLane=uturnSigned?laneId:null,uturnAllowed=uturnSigned&&observed.PedestrianClear&&session.traffic.UturnPermitted(j,axis,sign,laneId),id=ids.Next("event"),necessaryBefore=session.manners?session.manners.necessaryBrakeEvents:0};stops.Remove(key);break;}
  }
  previous=front;
 }
 LawEvent UturnEvent(string id,RoadObservation observed,bool allowed){var e=new LawEvent{recoveryPolicyVersion=1,id=id,day=Day,family="signal",observation=observed.Copy(),action="유턴",reason="진입 시점 유턴 보조표지·신호"};e.Add("L01",allowed?LawVerdict.Compliant:LawVerdict.Violation,ContentTuning.Int("law.redStraight.penalty",settings.redStraightPenalty));return e;}
 bool passengerTab;
 public void OpenHistory(bool passengers=false){if(session.SettingsOpen||session.FullMapOpen||session.ChoiceOpen)return;passengerTab=passengers;if(session.PracticeMenuOpen||session.PracticeBusy||session.business.restartPrompt||session.services.open||session.business.pendingPayment>=0||session.business.preparing||session.business.taxPrompt)return;showHistory=true;if(!PvpNativeLan.RunningOnline){session.paused=true;Time.timeScale=0;}}
 public void CloseHistory(){showHistory=false;if(!PvpNativeLan.RunningOnline){session.paused=false;Time.timeScale=session.business.ShowingSummary?0:1;}}
 void Update(){if(session.business.LogbookOpen||session.IsSimulationBot||session.SettingsOpen||session.business.IntroInputBlocked)return;if(!session.PracticeMenuOpen&&!session.PracticeBusy&&!session.business.restartPrompt&&session.business.pendingPayment<0&&!session.business.preparing&&!session.services.open&&!session.business.taxPrompt&&Input.GetKeyDown(KeyCode.F8)){if(showHistory)CloseHistory();else OpenHistory();}}
 static string PassengerHistoryText(PassengerResult r){bool modern=!string.IsNullOrEmpty(r.bonusReason);string settlement=modern?RideReceiptSummary.History(r)+"\n"+PassengerScoreView.Recorded(r).Baseline+"\n"+PassengerScoreView.Recorded(r).Breakdown+" · 초과 "+r.excessScore+"점\n"+r.bonusReason:"지급 "+r.paid.ToString("N0")+"원 · 만족도 "+r.score+" / 요구 "+r.required;return r.day+"일 · "+KoreanText.Stop(r.pickup)+" → "+KoreanText.Stop(r.destination)+"\n"+r.outcome+" · 약정 "+r.quoted.ToString("N0")+"원 · 운송 "+r.elapsed.ToString("0")+"초\n"+settlement+"\n"+r.request+"\n도착 "+r.arrivalElapsed.ToString("0")+"초 / 하차 "+r.disembarkElapsed.ToString("0")+"초 · "+(r.drunk?"취객 ":"")+(r.vomited?"구토 ":"")+(r.wakeDelayed?"기상 지연 ":"")+"청결 "+r.cleanlinessAfter+" · "+r.timeReason+"\n"+(r.hasDrivingScore?"하차 시 운전 점수 "+r.drivingScore+"점\n":"")+r.mannerReason;}
 void OnGUI(){if(session.IsSimulationBot)return;
  var style=new GUIStyle(GUI.skin.label){font=KoreanText.Font,fontSize=14,wordWrap=true};var button=new GUIStyle(GUI.skin.button){font=KoreanText.Font,fontSize=14};
  if(!showHistory){if(session.ShowHints&&!session.business.ShowingSummary&&!session.business.preparing&&!session.services.open)GUI.Label(new Rect(420,70,650,24),"F8 운전·운송 기록 · "+ledger.DaySummary(Day).Split('\n')[0],style);return;}
  GUI.depth=-120;var box=new Rect(40,35,Mathf.Min(900,Screen.width-80),Screen.height-70);CasualUI.Panel(box);CasualUI.RoundedFill(new Rect(box.x,box.y,6,box.height),CasualUI.Blue);
  GUI.Label(new Rect(60,45,box.width-150,55),"운전 점수 "+ledger.TotalScore+"점 · "+Day+"일차 · "+ledger.DaySummary(Day),style);
  if(KeyHints.Button(new Rect(box.xMax-122,45,102,28),"닫기","Esc",button))CloseHistory();
  if(GUI.Button(new Rect(60,107,180,30),"법규 사건",button)){passengerTab=false;scroll=Vector2.zero;}
  if(GUI.Button(new Rect(250,107,180,30),"승객 운송 결과",button)){passengerTab=true;scroll=Vector2.zero;}
  GUI.Label(new Rect(60,143,box.width-40,55),passengerTab?"운전 점수는 승차 운임 보정, 승객 만족도는 감액·보너스에 반영됩니다.":"출구: "+ledger.Summary("exit","L06")+" / 우회전 정지: "+ledger.Summary("right","L02"),style);
  var all=ledger.Events;var rides=session.business.passengers;int count=passengerTab?rides.Count:all.Length;float height=passengerTab?215:235;
  var rowText=new string[count];var rowHeights=new float[count];var rowY=new float[count];float contentHeight=0;if(passengerTab)for(int i=0;i<count;i++){rowText[i]=PassengerHistoryText(rides[count-1-i]);rowY[i]=contentHeight;rowHeights[i]=Mathf.Max(100,style.CalcHeight(new GUIContent(rowText[i]),box.width-96)+14);contentHeight+=rowHeights[i];}
  scroll=GUI.BeginScrollView(new Rect(60,202,box.width-40,box.height-192),scroll,new Rect(0,0,box.width-65,Mathf.Max(80,passengerTab?contentHeight:count*height)));
  if(count==0)GUI.Label(new Rect(0,0,box.width-80,50),"아직 기록이 없습니다. 관찰되지 않은 상황은 준수로 간주하지 않습니다.",style);
  for(int i=0;i<count;i++){
   float y=passengerTab?rowY[i]:i*height;
   if(passengerTab){CasualUI.RoundedFill(new Rect(0,y,box.width-80,rowHeights[i]-6),CasualUI.Soft);GUI.Label(new Rect(8,y+4,box.width-96,rowHeights[i]-12),rowText[i],style);continue;}
   var e=all[all.Length-1-i];string rules="";foreach(var r in e.rules)rules+=r.rule+" "+Label(r.verdict)+"  ";
   string condition=e.observation==null?"신호 대기열·진입·상대 방해 관찰":("전방 "+SignalLabel(e.observation.forward)+" / 우회전 전용 "+(e.observation.dedicated?SignalLabel(e.observation.right):"없음")+" / 보행 "+PedestrianLabel(e.observation.pedestrian));
   string practice="";foreach(var r in session.business.practices)if(r.sourceId==e.id)practice="연습: "+r.action+" · "+r.EvaluationText();
   GUI.Label(new Rect(0,y,box.width-80,180),e.day+"일 · "+e.junction+" · "+e.action+" · 사건 감점 "+e.Deduction+"\n"+rules+"\n조건: "+condition+"\n"+e.reason+"\n"+(e.occupied?"승객 탑승":"빈차")+" · "+(e.assisted?"조향 보조 사용":"수동 조향")+" · 영업 "+e.seconds.ToString("0")+"초\n"+practice,style);
   bool replay=e.practice!=null||!string.IsNullOrEmpty(e.scenario)&&(e.scenario.StartsWith("R")||e.scenario.StartsWith("C"));var runner=session.GetComponent<PracticeSession>();
   GUI.enabled=replay&&session.business.ShowingSummary&&!runner.Busy;
   if(GUI.Button(new Rect(0,y+184,245,30),session.business.ShowingSummary?"같은 조건 연습 (별도 창)":"복습은 하루 결산에서 가능",button))runner.Begin(e);GUI.enabled=true;
   GUI.Label(new Rect(255,y+184,box.width-335,40),runner.notice,style);
  }
  GUI.EndScrollView();
 }
 static string SignalLabel(SignalColor c){return c==SignalColor.Red?"적색":c==SignalColor.Green?"녹색":"황색";}
 static string PedestrianLabel(PedestrianState p){return p==PedestrianState.None?"없음":p==PedestrianState.Intending?"횡단 의도":p==PedestrianState.Crossing?"횡단 중":"미확인";}
 static string Label(LawVerdict v){return v==LawVerdict.Compliant?"준수":v==LawVerdict.Violation?"위반":v==LawVerdict.Deferred?"보류":"평가 기회 없음";}
}
