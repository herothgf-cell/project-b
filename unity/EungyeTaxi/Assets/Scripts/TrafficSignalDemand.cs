using System;
using System.Collections.Generic;
using UnityEngine;
public partial class TrafficSystem {
 readonly Dictionary<TrafficJunction,int[]> signalDemand=new Dictionary<TrafficJunction,int[]>();
 readonly Dictionary<TrafficJunction,DemandSignalClock> demandClocks=new Dictionary<TrafficJunction,DemandSignalClock>();
 DriveSession[] signalDrivers=new DriveSession[0];float nextDemandScan,nextDriverScan,lastDemandClock;bool signalClockStarted,replicaSignalClock;
 public int AdaptiveSignalCount {get{return demandClocks.Count;}}
 public bool ReplicaSignalRuntime {get{return replicaSignalClock;}}
 bool Adaptive(TrafficJunction j){return j!=null&&j.gameProgram!=null&&j.editorProgram==null&&!j.scenarioSignal&&(!manualClock||replicaSignalClock);}
 DemandSignalClock DemandClock(TrafficJunction j){DemandSignalClock value;if(!demandClocks.TryGetValue(j,out value)){value=new DemandSignalClock(j.gameProgram);demandClocks[j]=value;signalDemand[j]=new int[j.gameProgram.stages.Length];}return value;}
 // Read-only snapshot for probes (2026-11-26 signal countdown check).
 public DemandSignalState DemandState(TrafficJunction j){return Adaptive(j)?DemandClock(j).Capture(j.name):null;}
 float GameSignalTime(TrafficJunction j){return Adaptive(j)?DemandClock(j).ProgramTime:Clock+j.offset;}
 public float EstimatedGreenWait(TrafficJunction j,int axis,int sign,int turn){
  if(j==null||turn>0||turn==UturnMovement.Turn||j.scenarioSignal)return -1;
  if(turn==-1&&AuthoredPermissiveLeft(j,axis,sign))turn=0;
  if(Adaptive(j))return DemandClock(j).EstimateGreen(axis,sign,turn);
  var p=j.editorProgram??j.gameProgram;if(p==null)return -1;float now=j.editorProgram!=null?Clock:Clock+j.offset;
  return p.SecondsToGreen(axis,sign,turn,now);
 }
 void AddDemand(TrafficJunction j,int axis,int sign,int turn){
  if(!Adaptive(j))return;DemandClock(j);var counts=signalDemand[j];
  if(turn==-1&&AuthoredPermissiveLeft(j,axis,sign))turn=0;
  for(int i=0;i<counts.Length;i++)foreach(string id in j.gameProgram.stages[i].groups){bool found=false;foreach(var g in j.gameProgram.groups)if(g.id==id&&!g.pedestrian&&g.axis==axis&&g.sign==sign&&g.turn==turn){found=true;break;}if(found){counts[i]++;break;}}
 }
 // Demand does not grant a movement. Only an existing protected stage and an
 // enabled directed lane/connector can supply intent when no indicator is set.
 // 2026-12-04 (user report at J4396, "left arrows after the demand signals"): the intent is read from the lane
 // that feeds this junction's connectors, followed along the taxi's own lane when the approach is split into
 // segments (J7917 since the 11-16 lane survey), from the connector itself when the taxi has crept past the
 // stop line, and a U-turn signed for the left signal asks for the same protected stage.
 bool InferredLeftDemand(DriveSession driver,TrafficJunction j,int axis,int sign){string reason;return InferredLeftDemand(driver,j,axis,sign,out reason);}
 public string InferredLeftReason(DriveSession driver,TrafficJunction j,int axis,int sign){string reason;InferredLeftDemand(driver,j,axis,sign,out reason);return reason;}
 // reason names the first check that rejected the inferred left (probe diagnostics); "left" when accepted.
 bool InferredLeftDemand(DriveSession driver,TrafficJunction j,int axis,int sign,out string reason){
  if(j.gameProgram==null){reason="program";return false;}if(j.facility!=null&&!j.facility.allowLeft){reason="allowLeft";return false;}if(!HasLeftMovement(j,axis,sign)){reason="hasLeft";return false;}
  var taxi=driver.taxi;var direction=StopNormal(j,axis,sign);
  float gap=Vector3.Dot(StopPosition(j,axis,sign)-taxi.transform.position,direction);
  if(gap< -TaxiStopOvershoot||gap>40){reason="gap "+gap.ToString("0.0");return false;}
  var nav=driver.jobs?driver.jobs.nav:null;var graph=editorGraph??(nav?nav.hd:null);
  if(graph==null||roadMap==null||!ReferenceEquals(graph.edges,roadMap.hdEdges)){reason="graph";return false;}
  float at;int current=graph.Nearest(taxi.transform.position,taxi.transform.forward,out at);if(current<0){reason="no lane";return false;}
  var lane=graph.edges[current];var path=graph.paths[current];
  if(lane.disabled||lane.change!=0||lane.next==null){reason="lane "+lane.id+" turn="+lane.turn+" change="+lane.change;return false;}
  if(Vector3.Dot(taxi.transform.forward,path.Tangent(at))<.8f){reason="heading";return false;}
  float width=3.5f;if(roadMap.editorDocument!=null){var authored=Array.Find(roadMap.editorDocument.lanes,l=>l.id==lane.id);if(authored==null||authored.disabled){reason="unauthored lane "+lane.id;return false;}width=authored.width;}
  float error;path.Project(taxi.transform.position,out error);if(error>width*.5f){reason="lane offset "+error.ToString("0.00")+">"+(width*.5f).ToString("0.00");return false;}
  // Crept past the stop line: the taxi already stands on this junction's connector, which is the movement.
  if(lane.turn!=0){
   int entry=ConnectorEntry(graph,current);
   bool on=entry>=0&&!graph.edges[entry].disabled&&JunctionConnector(graph,current,j)&&LeftIntent(graph,entry,current,j);reason=on?"left":"connector "+lane.id+" turn="+lane.turn;return on;
  }
  // Split approach lanes: follow the taxi's own lane (single straight continuation) to the lane feeding the connectors.
  int feeder=current;float ahead=path.length-at;
  while(!FeedsJunction(graph,feeder,j)&&ahead<=40){int next=OnlyContinuation(graph,feeder);if(next<0)break;feeder=next;ahead+=graph.paths[next].length;}
  if(!FeedsJunction(graph,feeder,j)||ahead>40){reason="no feeder within 40 m ("+graph.edges[feeder].id+")";return false;}
  // The feeder's direction over its last 6 m: reviewed lanes may jog sideways into the connector in the last metres (J8066 r43:O01).
  var feed=graph.paths[feeder];var tail=feed.Position(feed.length)-feed.Position(Mathf.Max(0,feed.length-6));tail.y=0;
  if(tail.sqrMagnitude<.01f||Vector3.Dot(tail.normalized,direction)<.8f){reason="heading";return false;}
  bool dedicated=true,hasLeft=false;
  reason="exit index";foreach(int next in graph.edges[feeder].next){if(next<0||next>=graph.edges.Length)return false;if(graph.edges[next].disabled)continue;bool left=LeftIntent(graph,feeder,next,j);hasLeft|=left;if(!left)dedicated=false;}
  if(!hasLeft){reason="no left exit";return false;}
  // A lane whose only enabled exits ask for the left stage (left turns, left-signal U-turns) supplies
  // its own movement intent, including manual driving with no navigation destination.
  reason="left";if(dedicated)return true;
  if(!nav||!nav.HasDestination||nav.RetainingPreviousRoute||nav.vehicle!=taxi.transform||nav.hd==null||!ReferenceEquals(nav.hd.edges,graph.edges)){reason="nav state";return false;}
  var route=nav.hdRoute;
  if(route==null||route.path==null||route.edges.Count<2||route.ends.Count!=route.edges.Count||nav.hdGoal<0||nav.hdGoal>=graph.edges.Length||graph.edges[nav.hdGoal].disabled||float.IsNaN(nav.hdGoalAt)||float.IsInfinity(nav.hdGoalAt)||nav.hdGoalAt<0||nav.hdGoalAt>graph.paths[nav.hdGoal].length){reason="route goal";return false;}
  reason="route chain";for(int i=0;i<route.edges.Count;i++){
   int edge=route.edges[i];if(edge<0||edge>=graph.edges.Length||graph.edges[edge].disabled)return false;
   if(i>0&&(graph.edges[route.edges[i-1]].next==null||Array.IndexOf(graph.edges[route.edges[i-1]].next,edge)<0))return false;
  }
  if(route.edges[route.edges.Count-1]!=nav.hdGoal){reason="route end";return false;}
  var goal=graph.paths[nav.hdGoal].Position(nav.hdGoalAt);
  float goalError=Vector3.Distance(goal,nav.destination),endError=Vector3.Distance(goal,route.path.Position(route.path.length));
  if(float.IsNaN(goalError)||goalError>.5f||float.IsNaN(endError)||endError>.5f){reason="goal error "+goalError.ToString("0.00")+"/"+endError.ToString("0.00");return false;}
  float progress=route.path.Project(taxi.transform.position,out error);
  if(error>width*.5f||Vector3.Dot(taxi.transform.forward,route.path.Tangent(progress))<.8f){reason="route offset "+error.ToString("0.00");return false;}
  int index=0;while(index<route.ends.Count&&progress>=route.ends[index]-.01f)index++;
  if(index>=route.edges.Count-1){reason="route index";return false;}
  int routed=route.edges[index];
  if(routed!=current){
   var other=graph.edges[routed];
   // Parallel portal IDs can represent the same physical lane and endpoints.
   if(lane.status!="provisional-portal"||other.status!=lane.status||other.fromNode!=lane.fromNode||other.toNode!=lane.toNode){reason="route lane "+other.id+" != "+lane.id;return false;}
  }
  // The route's movement at this junction: the first turning connector ahead, within 40 m, before any lane change.
  for(int k=index;k<route.edges.Count-1;k++){
   if(route.ends[k]-progress>40){reason="route movement beyond 40 m";return false;}
   int from=route.edges[k],to=route.edges[k+1];var e=graph.edges[to];
   if(e.change!=0){reason="route changes lane first";return false;}
   if(e.turn==0)continue;
   bool result=JunctionConnector(graph,to,j)&&LeftIntent(graph,from,to,j);reason=result?"left":"route turns "+e.id+" turn="+e.turn;return result;
  }
  reason="route has no movement here";return false;
 }
 // A taxi whose middle has crept up to this far past the stop line still waits on that approach.
 const float TaxiStopOvershoot=3;
 bool LeftIntent(HdRoadGraph graph,int incoming,int connector,TrafficJunction j){return DemandLeftConnector(graph,incoming,connector,j)||LeftSignalUturn(graph,incoming,connector,j);}
 // A U-turn signed "좌회전 신호시" or "좌회전·보행 신호시" goes on the same protected left stage, so it asks for it too.
 bool LeftSignalUturn(HdRoadGraph graph,int incoming,int connector,TrafficJunction j){
  if(connector<0||connector>=graph.edges.Length||graph.edges[incoming].next==null||Array.IndexOf(graph.edges[incoming].next,connector)<0)return false;
  var u=graph.edges[connector];if(u.disabled||u.turn!=UturnMovement.Turn||u.change!=0||u.ruleId!=j.name||u.next==null)return false;
  bool exit=false;foreach(int next in u.next)if(next>=0&&next<graph.edges.Length&&!graph.edges[next].disabled){exit=true;break;}if(!exit)return false;
  var condition=UturnCondition(graph.edges[incoming].id);
  return condition!=null&&(condition.type==UturnMovement.LeftGreen||condition.type==UturnMovement.LeftOrPedestrianGreen);
 }
 // Connector of this junction: its own rule id, or a native NGII connector whose middle is nearest this junction (32 m).
 bool JunctionConnector(HdRoadGraph graph,int connector,TrafficJunction j){
  var c=graph.edges[connector];if(c.ruleId==j.name)return true;if(c.status!="ngii")return false;
  var path=graph.paths[connector];var middle=path.Position(path.length*.5f);TrafficJunction nearest=null;float distance=32;
  foreach(var candidate in junctions){float d=Vector3.Distance(middle,candidate.center);if(d<distance){nearest=candidate;distance=d;}}
  return nearest==j;
 }
 bool FeedsJunction(HdRoadGraph graph,int lane,TrafficJunction j){
  var e=graph.edges[lane];if(e.disabled||e.turn!=0||e.change!=0||e.next==null)return false;
  foreach(int next in e.next)if(next>=0&&next<graph.edges.Length&&!graph.edges[next].disabled&&graph.edges[next].turn!=0&&graph.edges[next].change==0&&JunctionConnector(graph,next,j))return true;
  return false;
 }
 // The single enabled straight continuation of a lane, or -1 at a fork, lane change only or dead end.
 static int OnlyContinuation(HdRoadGraph graph,int lane){
  var e=graph.edges[lane];if(e.next==null)return -1;int found=-1;
  foreach(int next in e.next){if(next<0||next>=graph.edges.Length||graph.edges[next].disabled||graph.edges[next].change!=0)continue;if(graph.edges[next].turn!=0||found>=0)return -1;found=next;}
  return found;
 }
 // The straight lane that enters a turning connector, or -1 (cached per graph).
 int[] connectorEntries;HdRoadGraph connectorEntriesGraph;
 int ConnectorEntry(HdRoadGraph graph,int connector){
  if(connectorEntries==null||!ReferenceEquals(connectorEntriesGraph,graph)){
   connectorEntries=new int[graph.edges.Length];for(int i=0;i<connectorEntries.Length;i++)connectorEntries[i]=-1;connectorEntriesGraph=graph;
   for(int i=0;i<graph.edges.Length;i++){var e=graph.edges[i];if(e.disabled||e.turn!=0||e.change!=0||e.next==null)continue;foreach(int n in e.next)if(n>=0&&n<graph.edges.Length&&graph.edges[n].turn!=0&&connectorEntries[n]<0)connectorEntries[n]=i;}
  }
  return connector>=0&&connector<connectorEntries.Length?connectorEntries[connector]:-1;
 }
 bool DemandLeftConnector(HdRoadGraph graph,int incoming,int connector,TrafficJunction j){
  if(connector<0||connector>=graph.edges.Length||Array.IndexOf(graph.edges[incoming].next,connector)<0)return false;
  var left=graph.edges[connector];if(left.disabled||left.turn!=-1||left.change!=0||left.next==null)return false;
  bool exit=false;foreach(int next in left.next)if(next>=0&&next<graph.edges.Length&&!graph.edges[next].disabled){exit=true;break;}if(!exit)return false;
  if(graph.edges[incoming].ruleId==j.name&&left.ruleId==j.name)return true;
  if((graph.edges[incoming].status!="ngii"&&graph.edges[incoming].status!="provisional-portal")||left.status!="ngii")return false;
  // Native NGII rule IDs belong to individual edges. Use the same bounded
  // nearest-junction association as native protected-movement discovery.
  var path=graph.paths[connector];var middle=path.Position(path.length*.5f);TrafficJunction nearest=null;float distance=32;
  foreach(var candidate in junctions){float d=Vector3.Distance(middle,candidate.center);if(d<distance){nearest=candidate;distance=d;}}
  return nearest==j;
 }
 // PvP A2 (2026-11-10 user report: almost no signal waits). With only a few
 // bots and NPCs the demand clock rested in green for whoever arrived. Recall
 // keeps both straight stages and the walk stage in every cycle, like a fixed
 // urban signal, while protected left stages still appear only on demand.
 public bool signalRecall;
 public static bool RecallStage(RoadMapSignalProgram program,int stage){foreach(string id in program.stages[stage].groups)foreach(var g in program.groups)if(g.id==id&&(g.pedestrian||g.turn==0))return true;return false;}
 void ScanSignalDemand(){
  foreach(var j in junctions)if(Adaptive(j))DemandClock(j);foreach(var pair in signalDemand)Array.Clear(pair.Value,0,pair.Value.Length);
  if(signalRecall)foreach(var pair in signalDemand)for(int i=0;i<pair.Value.Length;i++)if(RecallStage(pair.Key.gameProgram,i))pair.Value[i]++;
  foreach(var car in cars)if(car&&car.enabled&&car.Visible&&car.route!=null)foreach(var stop in car.route.stops){
   float gap=stop.distance-car.distance;if(gap<-.1f||gap>Mathf.Max(40,car.speed*7+12))continue;
   var dir=car.route.Tangent(Mathf.Max(0,stop.distance));AddDemand(stop.junction,stop.axis,Sign(dir,stop.axis,stop.junction),stop.Movement(car.route));
  }
  // One cache for all taxis, including bots and remote humans on the host.
  if(Clock>=nextDriverScan){signalDrivers=FindObjectsOfType<DriveSession>();nextDriverScan=Clock+2;}
  foreach(var driver in signalDrivers)if(driver&&driver.traffic==this&&driver.taxi){
   var taxi=driver.taxi;TrafficJunction best;int bestAxis,bestSign;TaxiDemandApproach(taxi.transform,out best,out bestAxis,out bestSign);
   if(best!=null)AddDemand(best,bestAxis,bestSign,TaxiDemandTurn(driver,best,bestAxis,bestSign));
  }
  if(ambientPedestrians)foreach(var actor in ambientPedestrians.actors)if(actor&&actor.route.crossing&&!actor.state.deferredReveal&&(!actor.Crossing&&actor.state.rest<=.5f||actor.Crossing)){
   var j=actor.route.junction;if(!Adaptive(j))continue;var counts=signalDemand[j];for(int i=0;i<counts.Length;i++)foreach(string id in j.gameProgram.stages[i].groups){bool found=false;foreach(var g in j.gameProgram.groups)if(g.id==id&&g.pedestrian){found=true;break;}if(found){counts[i]++;break;}}
  }
 }
 // The movement a taxi's demand is filed under: the indicator, else an inferred left, else straight.
 public int TaxiDemandTurn(DriveSession driver,TrafficJunction j,int axis,int sign){
  var indicators=driver.taxi.GetComponent<TaxiSignals>();int turn=indicators?indicators.direction:0;
  if(turn==0&&InferredLeftDemand(driver,j,axis,sign))turn=-1;return turn;
 }
 // The approach a taxi waits on for the demand clock: the nearest stop line ahead (or just passed) facing the taxi.
 public float TaxiDemandApproach(Transform taxi,out TrafficJunction best,out int bestAxis,out int bestSign){
  best=null;bestAxis=0;bestSign=1;float nearest=100;
  foreach(var j in junctions)if(Adaptive(j)&&j.SameLevel(taxi.position))for(int axis=0;axis<2;axis++){
   int sign=Sign(taxi.forward,axis,j);var dir=AxisDirection(j,axis)*sign;if(Vector3.Dot(taxi.forward,dir)<.8f)continue;
   var normal=StopNormal(j,axis,sign);var delta=StopPosition(j,axis,sign)-taxi.position;float along=Vector3.Dot(delta,normal);float lateral=Mathf.Abs(Vector3.Dot(delta,Right(normal)));
   if(along< -TaxiStopOvershoot||along>nearest||lateral>j.halfWidth[axis]+3)continue;
   best=j;bestAxis=axis;bestSign=sign;nearest=along;
  }
  return nearest;
 }
 public string TaxiDemandDiagnostic(Transform taxi,TrafficJunction held,int axis,int sign){
  TrafficJunction best;int a,s;float along=TaxiDemandApproach(taxi,out best,out a,out s);
  var normal=StopNormal(held,axis,sign);var delta=StopPosition(held,axis,sign)-taxi.position;
  return " demandTarget="+(best==null?"none":best.name+"/"+a+"/"+s+" along="+along.ToString("F1"))+" held: dot="+Vector3.Dot(taxi.forward,AxisDirection(held,axis)*sign).ToString("F2")+" along="+Vector3.Dot(delta,normal).ToString("F1")+" lateral="+Mathf.Abs(Vector3.Dot(delta,Right(normal))).ToString("F1")+" half="+held.halfWidth[axis].ToString("F1")+" sameLevel="+held.SameLevel(taxi.position)+" adaptive="+Adaptive(held);
 }
 // Probe view of the lane intent behind a taxi's demand: inferred left, lane under the taxi and its exits.
 public string TaxiLaneDiagnostic(DriveSession driver,TrafficJunction j,int axis,int sign){
  var taxi=driver.taxi;var nav=driver.jobs?driver.jobs.nav:null;var graph=editorGraph??(nav?nav.hd:null);
  string why;bool inferred=InferredLeftDemand(driver,j,axis,sign,out why);string text=" inferredLeft="+inferred+" why="+why+" hasLeft="+HasLeftMovement(j,axis,sign);
  if(graph==null)return text+" graph=none";
  float at;int current=graph.Nearest(taxi.transform.position,taxi.transform.forward,out at);if(current<0)return text+" lane=none";
  var lane=graph.edges[current];text+=" lane="+lane.id+" turn="+lane.turn+" change="+lane.change+" status="+lane.status+" rule="+lane.ruleId+" left="+(graph.paths[current].length-at).ToString("F1")+" exits=";
  if(lane.next!=null)foreach(int n in lane.next)if(n>=0&&n<graph.edges.Length){var e=graph.edges[n];text+="["+e.id+" turn="+e.turn+" off="+e.disabled+" leftConn="+DemandLeftConnector(graph,current,n,j)+"]";}
  return text;
 }
 void TickSignalDemand(){
  if(manualClock||replicaSignalClock||Time.timeScale<=0)return;float now=Clock;if(!signalClockStarted){lastDemandClock=now;signalClockStarted=true;}
  if(now>=nextDemandScan){ScanSignalDemand();nextDemandScan=now+.25f;}
  float dt=Mathf.Clamp(now-lastDemandClock,0,1);lastDemandClock=now;
  foreach(var pair in demandClocks)if(Adaptive(pair.Key))pair.Value.Step(dt,signalDemand[pair.Key],ambientPedestrians&&ambientPedestrians.CrossingOccupied(pair.Key));
 }
 public DemandSignalState[] CaptureSignalRuntime(){var states=new List<DemandSignalState>();foreach(var j in junctions)if(Adaptive(j))states.Add(DemandClock(j).Capture(j.name));return states.ToArray();}
 public void RestoreSignalRuntime(DemandSignalState[] states){
  if(states==null)throw new ArgumentException("Missing authoritative signal runtime");if(states.Length>junctions.Count)throw new ArgumentException("Invalid signal count");var seen=new HashSet<string>();
  foreach(var state in states){var j=state==null?null:junctions.Find(x=>x.name==state.junction);if(j==null||j.gameProgram==null||j.editorProgram!=null||!seen.Add(j.name))throw new ArgumentException("Invalid signal junction");DemandClock(j).Restore(state);}replicaSignalClock=true;
 }
}
