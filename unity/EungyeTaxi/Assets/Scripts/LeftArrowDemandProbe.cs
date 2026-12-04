using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

// User report 2026-12-04 (F2 screenshot at J4396_13458): a taxi in the south-east left-turn pocket, stopped
// a little past the stop line on the crosswalk with the guidance line turning left. Does the protected left
// arrow come on? For taxi poses along the guided route (front from 3 m before to 6 m past the stop line) this
// records which signal movement the taxi's demand is filed under, then holds the taxi at chosen poses with
// no other traffic and waits for the left arrow on the approach's signal head.
public sealed class LeftArrowDemandProbe : MonoBehaviour {
 const string Flag="-leftArrowCheck";const string Junction="J4396_13458";
 static readonly Vector3 PocketPose=new Vector3(457.9f,0,1328.3f),PocketHeading=new Vector3(-.77f,0,.64f);
 DriveSession s;readonly StringBuilder report=new StringBuilder();string output;bool failed;
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void Attach(){if(Array.IndexOf(Environment.GetCommandLineArgs(),Flag)>=0){Application.runInBackground=true;new GameObject("Left arrow demand acceptance").AddComponent<LeftArrowDemandProbe>();}}
 void Fail(string text){failed=true;report.AppendLine("FAIL "+text);}
 IEnumerator Start(){
  float limit=Time.realtimeSinceStartup+180;
  while(!(s=FindObjectsOfType<DriveSession>().FirstOrDefault(x=>!x.IsSimulationBot))||!s.StartupReady){if(!FindObjectOfType<DriveSession>()){var mode=FindObjectOfType<UnifiedModeBootstrap>();if(mode)mode.StartSingle();}if(Time.realtimeSinceStartup>limit){Fail("startup timeout");Finish();yield break;}yield return null;}
  output=ContentTuningRuntime.Argument("-leftArrowOutput");if(string.IsNullOrEmpty(output))output=Path.GetFullPath("artifacts/left-arrow");Directory.CreateDirectory(output);
  s.business.preparing=false;s.paused=false;Time.timeScale=1;
  var traffic=s.traffic;var j=traffic.junctions.FirstOrDefault(x=>x.name==Junction);
  if(j==null||j.gameProgram==null){Fail("junction or game program missing: "+(j==null?"no junction":"no program"));Finish();yield break;}
  var heading=PocketHeading.normalized;int axis=Mathf.Abs(Vector3.Dot(heading,traffic.AxisDirection(j,0)))>=Mathf.Abs(Vector3.Dot(heading,traffic.AxisDirection(j,1)))?0:1;int sign=traffic.Sign(heading,axis,j);
  // 1. The signal program and the approach's signal head.
  var p=j.gameProgram;int leftStage=-1;
  for(int i=0;i<p.stages.Length;i++){var parts=p.stages[i].groups.Select(id=>p.groups.First(g=>g.id==id)).Select(g=>g.pedestrian?"walk "+g.axis+"/"+g.sign:g.axis+"/"+g.sign+" turn "+g.turn).ToArray();
   report.AppendLine("INFO stage "+i+" "+p.stages[i].name+" green="+p.stages[i].green+" groups=["+string.Join(", ",parts)+"]");
   if(p.stages[i].groups.Any(id=>p.groups.Any(g=>g.id==id&&!g.pedestrian&&g.axis==axis&&g.sign==sign&&g.turn==-1)))leftStage=i;}
  int head=-1;for(int i=0;i<j.lampAxes.Count;i++)if(j.lampAxes[i]==axis&&j.lampSigns[i]==sign)head=i;
  report.AppendLine("INFO approach "+axis+"/"+sign+" leftStage="+leftStage+" hasLeft="+traffic.HasLeftMovement(j,axis,sign)+" permissive="+traffic.PermissiveLeft(j,axis,sign)+" head="+head+" arrowParts="+(head<0?0:j.leftLamps[head].Length));
  if(leftStage<0)Fail("no protected left stage for "+axis+"/"+sign);
  if(head<0||j.leftLamps[head].Length==0)Fail("signal head has no left arrow for "+axis+"/"+sign);
  // 2. The guided left route from the pocket lane.
  var nav=s.jobs.nav;var graph=nav.hd;float at;int pocket=graph.Nearest(PocketPose,heading,out at);
  var lane=graph.edges[pocket];report.AppendLine("INFO pocket lane="+lane.id+" turn="+lane.turn+" rule="+lane.ruleId+" exits="+string.Join(",",(lane.next??new int[0]).Where(n=>n>=0&&n<graph.edges.Length).Select(n=>graph.edges[n].id+"(turn "+graph.edges[n].turn+(graph.edges[n].disabled?" off":"")+")")));
  int connector=(lane.next??new int[0]).Where(n=>n>=0&&n<graph.edges.Length&&!graph.edges[n].disabled&&graph.edges[n].turn==-1&&graph.edges[n].ruleId==Junction&&graph.edges[n].next!=null&&graph.edges[n].next.Length>0).DefaultIfEmpty(-1).First();
  if(connector<0){Fail("pocket lane has no left connector");Finish();yield break;}
  int exit=graph.edges[connector].next.First(n=>n>=0&&n<graph.edges.Length&&!graph.edges[n].disabled);
  foreach(var c in traffic.cars){c.respawn=false;c.Recycle();c.enabled=false;}
  var stop=traffic.StopPosition(j,axis,sign);var normal=traffic.StopNormal(j,axis,sign);
  float half=2.3f;var col=s.taxi.GetComponentInChildren<Collider>();if(col)half=col.bounds.extents.z;
  Place(graph.paths[pocket].Position(Mathf.Max(0,graph.paths[pocket].length-12)),graph.paths[pocket].Tangent(Mathf.Max(0,graph.paths[pocket].length-12)));
  var chain=new System.Collections.Generic.List<int>{pocket,connector,exit};float goalAt=Mathf.Min(20,graph.paths[exit].length*.6f);
  var route=Guide(chain,Mathf.Max(0,graph.paths[pocket].length-12),goalAt);yield return null;
  report.AppendLine("INFO nav after one frame: active="+nav.active+" vehicle="+(nav.vehicle==s.taxi.transform)+" ownRoute="+(nav.hdRoute!=null)+" sameRoute="+(nav.hdRoute==route)+" instruction="+nav.instruction);
  if(route==null||route.path==null){Fail("no guided route");Finish();yield break;}
  route=Guide(chain,Mathf.Max(0,graph.paths[pocket].length-12),goalAt);
  report.AppendLine("INFO route="+string.Join(" > ",route.edges.Take(4).Select(e=>graph.edges[e].id))+" connector="+graph.edges[connector].id+" exit="+graph.edges[exit].id+" stop="+stop.x.ToString("0.0")+","+stop.z.ToString("0.0")+" half="+half.ToString("0.00"));
  if(route.edges.IndexOf(connector)<0)Fail("guided route does not use the pocket's left connector");
  // Route distance where the taxi front is `front` m past the stop line.
  Func<float,float> centerAt=front=>{for(float d=0;d<route.path.length;d+=.05f){var f=route.path.Position(d)+route.path.Tangent(d)*half;if(Vector3.Dot(f-stop,normal)>=front)return d;}return -1;};
  // 3. Demand filing along the route, indicator off.
  foreach(float front in new[]{-3f,-1f,0f,1f,2f,2.5f,3f,4f,5f,6f}){
   float d=centerAt(front);if(d<0){Fail("route never reaches front +"+front);continue;}
   Place(route.path.Position(d),route.path.Tangent(d));Guide(chain,Mathf.Max(0,graph.paths[pocket].length-12),goalAt);
   report.AppendLine("POSE front "+front.ToString("+0.0;-0.0")+"m: "+Filing(j,axis,sign,leftStage));
  }
  // 4. Every adaptive approach with a left (or left-signal U-turn) connector: does the signal head have an arrow, and does
  //    a guided taxi with no indicator request the left stage when its front is 8 m (queued) or 1 m before the stop line,
  //    or when its middle has crept 2 m past it? The route starts about 50 m upstream so split approach lanes are covered.
  var preceding=new System.Collections.Generic.Dictionary<int,int>();
  for(int i=0;i<graph.edges.Length;i++){var e=graph.edges[i];if(e.disabled||e.turn!=0||e.change!=0||e.next==null)continue;foreach(int n in e.next)if(n>=0&&n<graph.edges.Length&&!preceding.ContainsKey(n))preceding[n]=i;}
  int approaches=0,noArrow=0,noStage=0,skipped=0;var miss=new System.Collections.Generic.Dictionary<string,int>();
  for(int i=0;i<graph.edges.Length;i++){
   var e=graph.edges[i];if(e.disabled||e.turn!=0||e.change!=0||e.next==null||string.IsNullOrEmpty(e.ruleId))continue;
   var jj=traffic.junctions.FirstOrDefault(q=>q.name==e.ruleId);if(jj==null||jj.gameProgram==null||jj.editorProgram!=null||jj.scenarioSignal)continue;
   var path=graph.paths[i];var h=path.Position(path.length)-path.Position(Mathf.Max(0,path.length-6));h.y=0;h=h.sqrMagnitude>.01f?h.normalized:path.Tangent(path.length);int ax=Mathf.Abs(Vector3.Dot(h,traffic.AxisDirection(jj,0)))>=Mathf.Abs(Vector3.Dot(h,traffic.AxisDirection(jj,1)))?0:1;int sg=traffic.Sign(h,ax,jj);
   int stage=Array.FindIndex(jj.gameProgram.stages,st=>st.groups.Any(id=>jj.gameProgram.groups.Any(g=>g.id==id&&!g.pedestrian&&g.axis==ax&&g.sign==sg&&g.turn==-1)));
   var stopAt=traffic.StopPosition(jj,ax,sg);var stopNormal=traffic.StopNormal(jj,ax,sg);
   foreach(int n in e.next){
    if(n<0||n>=graph.edges.Length)continue;var c=graph.edges[n];if(c.disabled||c.ruleId!=jj.name||c.next==null)continue;
    string kind=c.turn==-1?"left":c.turn==UturnMovement.Turn?"uturn":null;if(kind==null)continue;
    if(kind=="uturn"){var cond=traffic.UturnCondition(e.id);if(cond==null||cond.type!=UturnMovement.LeftGreen&&cond.type!=UturnMovement.LeftOrPedestrianGreen)continue;}
    int exitEdge=c.next.Where(q=>q>=0&&q<graph.edges.Length&&!graph.edges[q].disabled).DefaultIfEmpty(-1).First();if(exitEdge<0)continue;
    string key=jj.name+"/"+ax+"/"+sg+" "+kind+" "+e.id;approaches++;
    if(stage<0){noStage++;report.AppendLine("APPROACH "+key+": no protected left stage (permissive="+traffic.PermissiveLeft(jj,ax,sg)+" hasLeft="+traffic.HasLeftMovement(jj,ax,sg)+")");continue;}
    int hd=-1;for(int k=0;k<jj.lampAxes.Count;k++)if(jj.lampAxes[k]==ax&&jj.lampSigns[k]==sg)hd=k;bool arrow=hd>=0&&jj.leftLamps[hd].Length>0;if(!arrow)noArrow++;
    // Guided route: about 50 m of the incoming chain, the connector and its exit.
    var lanes=new System.Collections.Generic.List<int>{i,n,exitEdge};float back=path.length;int from=i;
    while(back<50&&preceding.TryGetValue(from,out int before)&&!lanes.Contains(before)){from=before;lanes.Insert(0,from);back+=graph.paths[from].length;}
    float startAt=Mathf.Max(0,back-50);float endAt=Mathf.Min(15,graph.paths[exitEdge].length*.5f);
    var r=Guide(lanes,startAt,endAt);if(r==null||r.path==null){skipped++;report.AppendLine("APPROACH "+key+": route compose failed, skipped");continue;}
    var rp=r.path;
    float laneEndGap=Vector3.Dot(stopAt-path.Position(path.length),stopNormal);float connectorStart=r.ends[lanes.Count-3];
    string line="APPROACH "+key+" stage="+stage+" arrow="+arrow+" laneEndGap="+laneEndGap.ToString("0.0");
    // A U-turn that leaves more than 8 m before the stop line waits at its own entrance (upstream gate), not at the line.
    bool gate=kind=="uturn"&&laneEndGap>8;
    foreach(var pose in new[]{new{name="front 8 m before",front=-8f,line=true},new{name="front 1 m before",front=-1f,line=true},new{name="middle 2 m past",front=2f+half,line=true},new{name="front 1 m before connector",front=-1f,line=false}}){
     float d=-1;
     if(pose.line){if(gate)continue;for(float t=0;t<rp.length;t+=.05f){if(Vector3.Dot(rp.Position(t)+rp.Tangent(t)*half-stopAt,stopNormal)>=pose.front){d=t;break;}}}
     else{if(laneEndGap<1)continue;d=connectorStart+pose.front-half;}
     if(d<=0){line+=" | "+pose.name+": not on route";continue;}
     Place(rp.Position(d),rp.Tangent(d));Guide(lanes,startAt,endAt);
     TrafficJunction best;int a2,s2;float along=traffic.TaxiDemandApproach(s.taxi.transform,out best,out a2,out s2);
     int turn=best==null?99:traffic.TaxiDemandTurn(s,best,a2,s2);bool left=best==jj&&a2==ax&&s2==sg&&turn==-1;
     line+=" | "+pose.name+": "+(best==null?"no approach":best.name+"/"+a2+"/"+s2+" along="+along.ToString("0.0")+" turn="+turn)+(left?" LEFT":" MISSED why="+(best==null?"-":traffic.InferredLeftReason(s,best,a2,s2)));
     // Past the line on a sharp connector the taxi has already turned off the approach (heading over 36 degrees): nothing left to ask for.
     if(!left&&best==null&&pose.name=="middle 2 m past"&&Vector3.Dot(s.taxi.transform.forward,traffic.AxisDirection(jj,ax)*sg)<.8f){line+=" (already turning, n/a)";continue;}
     if(!left){string mk=kind+" "+pose.name;miss[mk]=miss.TryGetValue(mk,out int m)?m+1:1;}
    }
    report.AppendLine(line);
   }
  }
  foreach(var kv in miss)Fail("map-wide "+kv.Key+" missed the left stage at "+kv.Value+" approaches");
  report.AppendLine("INFO map-wide approaches="+approaches+" noStage="+noStage+" skipped="+skipped+" stageWithoutArrow="+noArrow+" missed="+string.Join(", ",miss.Select(kv=>kv.Key+"="+kv.Value)));
  // 5. Hold the taxi and wait for the arrow (other traffic removed, so only the taxi asks for the left stage).
  Time.timeScale=4;
  foreach(var c in new[]{new{front=-1f,indicator=0,name="1 m before the line, no indicator"},new{front=4.3f,indicator=0,name="screenshot pose (middle 2 m past the line), no indicator"},new{front=4.3f,indicator=-1,name="screenshot pose, left indicator"}}){
   // Each case starts from the beginning of the first straight stage, so a left green left over from the previous case cannot pass it.
   var clock=(DemandSignalClock)typeof(TrafficSystem).GetMethod("DemandClock",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(traffic,new object[]{j});
   clock.Restore(new DemandSignalState{junction=j.name,stage=0,elapsed=0,green=Mathf.Min(4,j.gameProgram.stages[0].green),demand=new int[j.gameProgram.stages.Length]});
   float d=centerAt(c.front);Place(route.path.Position(d),route.path.Tangent(d));var signals=s.taxi.GetComponent<TaxiSignals>();signals.Clear();if(c.indicator!=0)signals.Toggle(c.indicator);
   Guide(chain,Mathf.Max(0,graph.paths[pocket].length-12),goalAt);string filed=Filing(j,axis,sign,leftStage);bool redAtStart=traffic.LeftSignal(j,axis,sign)!=SignalColor.Green;
   float start=Time.time,green=-1;bool lit=false;string seen="";
   while(Time.time-start<150){Hold(route.path.Position(d),route.path.Tangent(d));Guide(chain,Mathf.Max(0,graph.paths[pocket].length-12),goalAt);
    if(traffic.LeftSignal(j,axis,sign)==SignalColor.Green){green=Time.time-start;yield return null;lit=head>=0&&(j.lampStates[head]&8)!=0;break;}
    var state=traffic.DemandState(j);if(state!=null){string now="s"+state.stage+"["+string.Join(",",state.demand)+"]";if(!seen.EndsWith(now))seen+=(seen.Length>0?" ":"")+now;}
    yield return new WaitForSeconds(.25f);}
   signals.Clear();
   report.AppendLine("WAIT "+c.name+": "+filed+" redAtStart="+redAtStart+" leftGreenAfter="+(green<0?"never(150s)":green.ToString("0.0")+"s")+" arrowLit="+lit+" stages="+(seen.Length>300?seen.Substring(seen.Length-300):seen));
   if(!redAtStart)Fail("left arrow already green at the start: "+c.name);else if(green<0)Fail("left arrow never came: "+c.name);else if(!lit)Fail("left green but the arrow lamp stayed dark: "+c.name);
   yield return new WaitForSeconds(2);
  }
  Time.timeScale=1;Finish();
 }
 string Filing(TrafficJunction held,int axis,int sign,int leftStage){
  var traffic=s.traffic;TrafficJunction best;int a,sg;float along=traffic.TaxiDemandApproach(s.taxi.transform,out best,out a,out sg);
  string text="middle="+s.taxi.transform.position.x.ToString("0.0")+","+s.taxi.transform.position.z.ToString("0.0")+" yaw="+s.taxi.transform.eulerAngles.y.ToString("0")+" target="+(best==null?"none":best.name+"/"+a+"/"+sg+" along="+along.ToString("0.0"));
  if(best!=null){int turn=traffic.TaxiDemandTurn(s,best,a,sg);text+=" turn="+turn+(best==held&&a==axis&&sg==sign&&turn==-1?" (left stage "+leftStage+")":" (not the left stage)");}
  return text+traffic.TaxiLaneDiagnostic(s,held,axis,sign);
 }
 // The navigation's own state for a guided drive along exactly these lanes (as the regression tests compose it).
 HdRoadGraph.RoutePath Guide(System.Collections.Generic.List<int> lanes,float startAt,float goalAt){
  var nav=s.jobs.nav;var graph=nav.hd;int goal=lanes[lanes.Count-1];var route=graph.Compose(lanes,startAt,goalAt);if(route==null)return null;
  nav.active=true;nav.freeGuidance=false;nav.hdGoal=goal;nav.hdGoalAt=goalAt;nav.destination=graph.paths[goal].Position(goalAt);nav.hdRoute=route;nav.path.Clear();nav.path.AddRange(route.path.points);
  return route;
 }
 void Place(Vector3 position,Vector3 forward){forward.y=0;var t=s.taxi;t.body.isKinematic=true;t.body.velocity=Vector3.zero;t.body.angularVelocity=Vector3.zero;t.body.position=position+Vector3.up*.15f;t.body.rotation=Quaternion.LookRotation(forward.normalized);t.transform.SetPositionAndRotation(t.body.position,t.body.rotation);Physics.SyncTransforms();}
 void Hold(Vector3 position,Vector3 forward){var t=s.taxi;if((t.transform.position-(position+Vector3.up*.15f)).sqrMagnitude>.01f)Place(position,forward);}
 void Finish(){
  string line=(failed?"LEFT_ARROW_FAIL":"LEFT_ARROW_OK")+" "+Junction;report.AppendLine(line);Debug.Log(report.ToString());
  try{if(output!=null)File.WriteAllText(Path.Combine(output,"report.txt"),report.ToString());}catch(Exception){}
  Application.Quit(failed?1:0);
 }
}
