using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

// A taxi stopped just before a stop line must count as demand for that approach, or an adaptive
// signal never serves it (construction-day drive, 2026-12-02: J4396 and J7801 held the taxi at red forever).
// Ordinary cars' real routes give the lane positions: for every adaptive stop ahead of a car, a taxi pose
// 1 m before that line (pivot one half-length further back) is checked against TaxiDemandApproach.
public sealed class TaxiSignalDemandProbe : MonoBehaviour {
 const string Flag="-taxiDemandCheck";
 DriveSession s;readonly StringBuilder report=new StringBuilder();string output;
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void Attach(){if(Array.IndexOf(Environment.GetCommandLineArgs(),Flag)>=0){Application.runInBackground=true;new GameObject("Taxi signal demand acceptance").AddComponent<TaxiSignalDemandProbe>();}}
 static bool Adaptive(TrafficJunction j){return j!=null&&j.gameProgram!=null&&j.editorProgram==null&&!j.scenarioSignal;}
 IEnumerator Start(){
  float limit=Time.realtimeSinceStartup+180;
  while(!(s=FindObjectsOfType<DriveSession>().FirstOrDefault(x=>!x.IsSimulationBot))||!s.StartupReady){if(!FindObjectOfType<DriveSession>()){var mode=FindObjectOfType<UnifiedModeBootstrap>();if(mode)mode.StartSingle();}if(Time.realtimeSinceStartup>limit){Finish(false,"startup timeout");yield break;}yield return null;}
  output=ContentTuningRuntime.Argument("-taxiDemandOutput");if(string.IsNullOrEmpty(output))output=Path.GetFullPath("artifacts/taxi-demand");Directory.CreateDirectory(output);
  s.business.preparing=false;s.paused=false;Time.timeScale=1;
  var traffic=s.traffic;var probe=new GameObject("Taxi demand pose").transform;
  float half=2.3f;var col=s.taxi.GetComponentInChildren<Collider>();if(col)half=col.bounds.extents.z;
  var tested=new HashSet<string>();var failed=new Dictionary<string,string>();int samples=0;
  // The two taxi poses the construction-day drive held at red for good (straight, about 1 m before the line).
  foreach(var c in new[]{new{j="J4396_13458",x=457.9f,z=1328.3f,fx=-.77f,fz=.64f,axis=0,sign=-1},new{j="J7801_9629",x=802.3f,z=979.6f,fx=-.85f,fz=-.52f,axis=0,sign=1}}){
   var held=traffic.junctions.FirstOrDefault(x=>x.name==c.j);string key=c.j+"/"+c.axis+"/"+c.sign+" construction-day pose";tested.Add(key);
   if(held==null){failed[key]="junction missing";continue;}
   probe.SetPositionAndRotation(new Vector3(c.x,.5f,c.z),Quaternion.LookRotation(new Vector3(c.fx,0,c.fz)));
   TrafficJunction best;int a,sg;traffic.TaxiDemandApproach(probe,out best,out a,out sg);
   string diag=traffic.TaxiDemandDiagnostic(probe,held,c.axis,c.sign);
   // The real taxi at the same pose: which movement its demand is filed under.
   var t=s.taxi;t.body.velocity=Vector3.zero;t.body.angularVelocity=Vector3.zero;t.body.position=probe.position+Vector3.up*.15f;t.body.rotation=probe.rotation;t.transform.SetPositionAndRotation(t.body.position,t.body.rotation);Physics.SyncTransforms();
   diag+=traffic.TaxiLaneDiagnostic(s,held,c.axis,c.sign);report.AppendLine("INFO "+key+":"+diag);
   if(best!=held||a!=c.axis||sg!=c.sign)failed[key]=diag;
  }
  // Signed U-turns: the law reads the lane at the moment the front (middle + 2 m forward) crosses the stop line. There the middle can
  // already be on the U-turn connector; the lane read must still be the signed approach (J2145, 2026-12-02). A U-turn that leaves
  // before the stop line (J866) is judged by UpstreamUturnObserver on its own signed lane instead.
  foreach(var c in new[]{new{j="J2145_15970",fx=-.93f,fz=.37f,lane="draft:green31:A:left"}}){
   var held=traffic.junctions.FirstOrDefault(x=>x.name==c.j);string key=c.j+" signed U-turn lane at the stop line";tested.Add(key);
   if(held==null){failed[key]="junction missing";continue;}
   var f=new Vector3(c.fx,0,c.fz).normalized;int axis=Mathf.Abs(Vector3.Dot(f,traffic.AxisDirection(held,0)))>=Mathf.Abs(Vector3.Dot(f,traffic.AxisDirection(held,1)))?0:1;int sign=traffic.Sign(f,axis,held);
   var stop=traffic.StopPosition(held,axis,sign);var normal=traffic.StopNormal(held,axis,sign);
   foreach(float past in new[]{0f,.5f,1f,2f}){
    var p=stop+normal*(TrafficJunction.StopLineEntryTolerance+past)-f*2;p.y=.5f;
    string nearest=traffic.EditorLaneId(p,f),approach=traffic.ApproachLaneId(held,p,f);string k=key+" +"+past.ToString("0.0")+"m";tested.Add(k);
    report.AppendLine("INFO "+k+": axis="+axis+" sign="+sign+" middle="+p.x.ToString("0.0")+","+p.z.ToString("0.0")+" nearest="+nearest+" approach="+approach+" signed="+(traffic.UturnCondition(approach)!=null));
    if(approach!=c.lane||traffic.UturnCondition(approach)==null)failed[k]="approach="+approach+" expected "+c.lane+" (nearest "+nearest+")";
   }
  }
  float until=Time.time+float.Parse(ContentTuningRuntime.Argument("-taxiDemandSeconds")??"90");
  while(Time.time<until){
   foreach(var car in traffic.cars){if(!car||!car.enabled||!car.Visible||car.route==null)continue;
    foreach(var stop in car.route.stops){if(!Adaptive(stop.junction)||stop.distance-car.distance<-1)continue;
     foreach(float gap in new[]{.8f,2.5f}){float at=stop.distance-gap-half;if(at<0)continue;
      var p=car.route.Position(at);var dir=car.route.Tangent(at);dir.y=0;if(dir.sqrMagnitude<.01f)continue;dir.Normalize();
      int sign=traffic.Sign(dir,stop.axis,stop.junction);
      // Lane key: approach plus the lateral offset from the stop facility, to 0.5 m, so each lane is one entry.
      var normal=traffic.StopNormal(stop.junction,stop.axis,sign);var delta=traffic.StopPosition(stop.junction,stop.axis,sign)-p;
      float lateral=Vector3.Dot(delta,Quaternion.Euler(0,90,0)*normal),along=Vector3.Dot(delta,normal);
      string key=stop.junction.name+"/"+stop.axis+"/"+sign+" lane "+(Mathf.Round(lateral*2)/2).ToString("0.0")+" gap "+gap.ToString("0.0");
      samples++;if(!tested.Add(key))continue;
      probe.SetPositionAndRotation(p+Vector3.up*.65f,Quaternion.LookRotation(dir));
      TrafficJunction best;int a,sg;float found=traffic.TaxiDemandApproach(probe,out best,out a,out sg);
      if(best!=stop.junction||a!=stop.axis||sg!=sign)failed[key]="got "+(best==null?"none":best.name+"/"+a+"/"+sg+" along="+found.ToString("0.0"))+" | expected along="+along.ToString("0.0")+" lateral="+lateral.ToString("0.0")+" half="+stop.junction.halfWidth[stop.axis].ToString("0.0")+" at "+p.x.ToString("0.0")+","+p.z.ToString("0.0");
     }
    }
   }
   yield return new WaitForSeconds(.5f);
  }
  var junctions=new HashSet<string>(tested.Select(k=>k.Split('/')[0]));
  report.AppendLine("INFO samples="+samples+" lanes="+tested.Count+" junctions="+junctions.Count+" taxi half-length="+half.ToString("0.00"));
  foreach(var f in failed.OrderBy(x=>x.Key))report.AppendLine("FAIL "+f.Key+": "+f.Value);
  Finish(failed.Count==0&&tested.Count>0,"lanes="+tested.Count+" failed="+failed.Count);
 }
 void Finish(bool ok,string summary){
  string line=(ok?"TAXI_DEMAND_OK ":"TAXI_DEMAND_FAIL ")+summary;report.AppendLine(line);Debug.Log(line);
  try{if(output!=null)File.WriteAllText(Path.Combine(output,"report.txt"),report.ToString());}catch(Exception){}
  Application.Quit(ok?0:1);
 }
}
