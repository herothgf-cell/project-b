using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Runs the left-turn signal regression tests in one batch launch and reports each one
// (2026-12-04: left arrows after the demand-responsive signal change).
public static class LeftSignalAuditRunner {
 // The regression fixtures' poses (incoming lane end - back) with a composed left route: why the inferred left is rejected.
 public static void Diagnose(){
  var map=ProjectMapStore.Load(ProjectMapBuild.Root).Compose();var host=new GameObject("left audit diagnose");var driverObject=new GameObject("left audit driver");driverObject.SetActive(false);
  try{
   var system=host.AddComponent<TrafficSystem>();system.Build(map,false);
   var driver=driverObject.AddComponent<DriveSession>();var taxi=driverObject.AddComponent<TaxiController>();driverObject.AddComponent<TaxiSignals>();var nav=driverObject.AddComponent<RoadNavigation>();var jobs=driverObject.AddComponent<PassengerJobs>();
   driver.traffic=system;driver.taxi=taxi;driver.jobs=jobs;jobs.nav=nav;nav.vehicle=taxi.transform;nav.hd=new HdRoadGraph(map);var graph=nav.hd;
   foreach(var entry in new[]{new[]{"J7917_2565","local:7322:2546:7735:2544","join:local:7322:2546:7735:2544:-1"},new[]{"J7973_3744","A2218G610050:0","A2218G611104:0"},new[]{"J4396_13458","reviewed:T1-SE:pocket","join:reviewed:T1-SE:left"}}){
    var j=system.junctions.Single(x=>x.name==entry[0]);int incoming=Array.FindIndex(map.hdEdges,e=>e.id==entry[1]),left=Array.FindIndex(map.hdEdges,e=>e.id==entry[2]);
    if(incoming<0||left<0){Debug.Log("LEFT_AUDIT_DIAG "+entry[0]+" missing lane "+entry[1]+"/"+entry[2]);continue;}
    int exit=graph.edges[left].next.First(n=>!graph.edges[n].disabled);var lane=graph.paths[incoming];
    var c=graph.edges[left];Debug.Log("LEFT_AUDIT_DIAG "+j.name+" lane="+entry[1]+" length="+lane.length.ToString("0.0")+" connector="+c.id+" turn="+c.turn+" rule="+c.ruleId+" status="+c.status+" laneRule="+graph.edges[incoming].ruleId+" exits="+string.Join(",",graph.edges[incoming].next.Select(n=>graph.edges[n].id+"(turn "+graph.edges[n].turn+" rule "+graph.edges[n].ruleId+")")));
    foreach(float back in new[]{20f,10f,6f,4f,1f}){
     float at=Mathf.Max(0,lane.length-back);taxi.transform.SetPositionAndRotation(lane.Position(at),Quaternion.LookRotation(lane.Tangent(at)));
     nav.active=true;nav.freeGuidance=false;nav.hdGoal=exit;nav.hdGoalAt=graph.paths[exit].length;nav.destination=graph.paths[exit].Position(nav.hdGoalAt);nav.hdRoute=graph.Compose(new System.Collections.Generic.List<int>{incoming,left,exit},at,nav.hdGoalAt);nav.path.Clear();nav.path.AddRange(nav.hdRoute.path.points);
     TrafficJunction best;int a,s;float along=system.TaxiDemandApproach(taxi.transform,out best,out a,out s);
     var w=Vector3.Dot(system.StopPosition(j,a,s)-taxi.transform.position,system.StopNormal(j,a,s));
     Debug.Log("LEFT_AUDIT_DIAG "+j.name+" back="+back+" target="+(best==null?"none":best.name+"/"+a+"/"+s+" along="+along.ToString("0.0"))+" stopGap="+w.ToString("0.0")+system.TaxiLaneDiagnostic(driver,j,a,s));
    }
   }
   // TrafficSignalLeftDemandRegressionTests.CheckJ1927 fixture.
   {var j=system.junctions.Single(x=>x.name=="J1927_5181");int portal=Array.FindIndex(graph.edges,e=>e.id=="portal:A222BC004232:0:in"),left=Array.FindIndex(graph.edges,e=>e.id=="A222BC004192:0");
    var pose=new Vector3(201.78096f,0,545.7985f);float error,at=graph.paths[portal].Project(pose,out error);int exit=graph.edges[left].next.First();
    nav.active=true;nav.freeGuidance=false;nav.hdGoal=exit;nav.hdGoalAt=graph.paths[exit].length;nav.destination=graph.paths[exit].Position(nav.hdGoalAt);
    nav.hdRoute=graph.Compose(new System.Collections.Generic.List<int>{portal,left,exit},Mathf.Max(0,at-4),nav.hdGoalAt);nav.path.Clear();nav.path.AddRange(nav.hdRoute.path.points);
    taxi.transform.SetPositionAndRotation(pose,Quaternion.Euler(0,212.90007f,0));float nearestAt;int nearest=graph.Nearest(pose,taxi.transform.forward,out nearestAt);
    TrafficJunction best;int a,s;float along=system.TaxiDemandApproach(taxi.transform,out best,out a,out s);
    Debug.Log("LEFT_AUDIT_DIAG J1927 portalError="+error.ToString("0.00")+" portalAt="+at.ToString("0.0")+"/"+graph.paths[portal].length.ToString("0.0")+" portalNext="+string.Join(",",graph.edges[portal].next.Select(n=>graph.edges[n].id+"(turn "+graph.edges[n].turn+" "+graph.edges[n].status+" rule "+graph.edges[n].ruleId+")"))+" nearest="+(nearest<0?"none":graph.edges[nearest].id+" status="+graph.edges[nearest].status+" turn="+graph.edges[nearest].turn)+" target="+(best==null?"none":best.name+"/"+a+"/"+s+" along="+along.ToString("0.0"))+" why="+(best==null?"-":system.InferredLeftReason(driver,best,a,s)));}
  }finally{UnityEngine.Object.DestroyImmediate(driverObject);UnityEngine.Object.DestroyImmediate(host);}
 }
 public static void DiagnoseOnly(){try{Diagnose();}catch(Exception e){Debug.Log("LEFT_AUDIT_DIAG error "+e);}EditorApplication.Exit(0);}
 public static void DiagnoseAndBuild(){try{Diagnose();}catch(Exception e){Debug.Log("LEFT_AUDIT_DIAG error "+e);}PrototypeBuild.BuildHybridTrial();}
 public static void Run(){int failures=Tests();EditorApplication.Exit(failures==0?0:1);}
 // The tests, then the trial player (-trialOutput) for the runtime -leftArrowCheck.
 public static void RunAndBuild(){Tests();PrototypeBuild.BuildHybridTrial();}
 static int Tests(){
  int failures=0;
  try{Diagnose();}catch(Exception e){Debug.Log("LEFT_AUDIT_DIAG error "+e);}
  foreach(var test in new (string name,Action run)[]{
   ("TrafficSignalLeftDemandRegressionTests.Run",TrafficSignalLeftDemandRegressionTests.Run),
   ("PersistentGreenLeftTests.Run",PersistentGreenLeftTests.Run),
   ("PersistentGreenLeftTests.Lifecycle",PersistentGreenLeftTests.Lifecycle),
   ("NativeLeftSignalRegressionTests.Run",NativeLeftSignalRegressionTests.Run),
  }){
   try{test.run();Debug.Log("LEFT_AUDIT PASS "+test.name);}
   catch(Exception e){failures++;var inner=e is System.Reflection.TargetInvocationException&&e.InnerException!=null?e.InnerException:e;Debug.Log("LEFT_AUDIT FAIL "+test.name+": "+inner.Message+"\n"+inner.StackTrace);}
  }
  Debug.Log("LEFT_AUDIT failures="+failures);
  return failures;
 }
}
