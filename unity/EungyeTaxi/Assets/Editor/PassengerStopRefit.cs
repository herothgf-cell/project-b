using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

// Map edits move lanes, crossings and stop lines; a game passenger stop pinned to the old geometry is then
// rejected (PassengerStopCatalogReport). This tool slides each rejected stop along its own approach (the
// original lane, or one piece of it when an authoring split broke the continuous lineage) and asks the
// game's own validator for the nearest admissible spot to the original bay. It writes proposals only:
// artifacts/passenger-stops/refit.json (stopId, laneId, laneAt, x, z, dx, dz, passengerX, passengerZ).
// Unity.exe -batchmode -quit -nographics -projectPath unity/EungyeTaxi -executeMethod PassengerStopRefit.Run
public static class PassengerStopRefit {
 [Serializable] public sealed class Fit {public bool compact;public float bayOffset=-1;public string stopId,laneId,reason;public float laneAt,x,z,dx,dz,passengerX,passengerZ,shift;}
 [Serializable] sealed class Output {public Fit[] fits;public string[] unresolved;}
 public static void Run(){
  var map=ProjectMapStore.Load(ProjectMapBuild.Root).Compose();
  var catalog=PassengerStopCatalog.For(map);var rejected=new HashSet<string>(catalog.Rejected.Select(r=>r.Split(':')[0].Trim()));
  var data=JsonUtility.FromJson<PassengerStopCatalogData>(Resources.Load<TextAsset>("eungye-passenger-stops").text);
  var t=typeof(PassengerStopCatalog);var geometryType=t.GetNestedType("Geometry",BindingFlags.NonPublic);
  var geometry=Activator.CreateInstance(geometryType,map);var graph=new HdRoadGraph(map);
  var validate=t.GetMethod("Validate",BindingFlags.NonPublic|BindingFlags.Static);
  var fits=new List<Fit>();var unresolved=new List<string>();
  foreach(var original in data.candidates){
   if(!rejected.Contains(original.stopId))continue;
   var origin=new Vector3(original.x,0,original.z);var dir0=new Vector3(original.dx,0,original.dz).normalized;
   var lanes=new List<string>{original.laneId};
   if(map.editorDocument!=null)lanes.AddRange(map.editorDocument.lanes.Where(l=>RoadMapAuthoringOperations.Origin(l)==original.laneId&&l.id!=original.laneId).Select(l=>l.id));
   for(int e=0;e<map.hdEdges.Length;e++){var h=map.hdEdges[e];if(h.disabled||h.turn!=0||h.change!=0||graph.paths[e]==null||lanes.Contains(h.id))continue;float err;float at=graph.paths[e].Project(origin,out err);if(err<2.5f&&Vector3.Dot(graph.paths[e].Tangent(at).normalized,dir0)>.98f)lanes.Add(h.id);}
   Fit best=null;string lastReason="";
   foreach(var laneId in lanes){
    int edge=Array.FindIndex(map.hdEdges,x=>x.id==laneId&&!x.disabled&&x.turn==0&&x.change==0);if(edge<0)continue;
    var path=LineagePath(map,graph,laneId,edge);if(path==null)continue;
    float err0;float anchor=path.Project(origin,out err0);
    for(float d=0;d<=70;d+=.5f)foreach(float sign in d==0?new[]{1f}:new[]{-1f,1f}){
     float at=Mathf.Round((anchor+sign*d)*2)/2;if(at<0||at>path.length)continue;
     var pos=path.Position(at);var dir=path.Tangent(at);dir.y=0;dir.Normalize();var right=TrafficSystem.Right(dir);var passenger=pos+right*(original.bayOffset+2.4f);
     var c=Copy(original);c.laneId=laneId;c.laneAt=at;c.x=pos.x;c.z=pos.z;c.dx=dir.x;c.dz=dir.z;c.passengerX=passenger.x;c.passengerZ=passenger.z;
     var args=new object[]{map,graph,geometry,c,null,null};
     if((bool)validate.Invoke(null,args)){float shift=Vector3.Distance(new Vector3(pos.x,0,pos.z),origin);if(best==null||shift<best.shift)best=new Fit{stopId=c.stopId,laneId=laneId,laneAt=at,x=pos.x,z=pos.z,dx=dir.x,dz=dir.z,passengerX=passenger.x,passengerZ=passenger.z,shift=shift};goto nextLane;}
     lastReason=(string)args[5];
    }
    nextLane:;
   }
   // second pass: the same kerb line further on (pieces of the same outer lane, parallel and within 1.5 m of
   // the original lane line, up to 150 m away), searched over their whole length
   foreach(bool compact in new[]{original.compactBay,true})if(best==null)for(int e=0;e<map.hdEdges.Length;e++){var h=map.hdEdges[e];if(h.disabled||h.turn!=0||h.change!=0||graph.paths[e]==null)continue;var path=graph.paths[e];
    var mid=path.Position(path.length*.5f);var off=mid-origin;off.y=0;if(off.magnitude>150||Mathf.Abs(Vector3.Dot(off,TrafficSystem.Right(dir0)))>1.5f||Vector3.Dot(path.Tangent(path.length*.5f).normalized,dir0)<.98f)continue;
    var full=LineagePath(map,graph,h.id,e);if(full==null)continue;
    for(float at=0;at<=full.length;at+=.5f){var pos=full.Position(at);var dir=full.Tangent(at);dir.y=0;dir.Normalize();var right=TrafficSystem.Right(dir);var passenger=pos+right*(original.bayOffset+2.4f);
     float shift=Vector3.Distance(new Vector3(pos.x,0,pos.z),origin);if(best!=null&&shift>=best.shift)continue;
     var c=Copy(original);c.compactBay=compact;c.laneId=h.id;c.laneAt=at;c.x=pos.x;c.z=pos.z;c.dx=dir.x;c.dz=dir.z;c.passengerX=passenger.x;c.passengerZ=passenger.z;
     var args=new object[]{map,graph,geometry,c,null,null};
     if((bool)validate.Invoke(null,args))best=new Fit{compact=compact,stopId=c.stopId,laneId=h.id,laneAt=at,x=pos.x,z=pos.z,dx=dir.x,dz=dir.z,passengerX=passenger.x,passengerZ=passenger.z,shift=shift};else lastReason=(string)args[5];}
   }
   // third pass: lanes up to four links ahead or behind the original approach (straight, no lane change),
   // with other bay depths as well; the nearest admitted spot wins
   if(best==null){
    var reach=new HashSet<int>();var frontier=new List<int>();
    foreach(var id in lanes){int e0=Array.FindIndex(map.hdEdges,x=>x.id==id);if(e0>=0&&reach.Add(e0))frontier.Add(e0);}
    var prev=new List<int>[map.hdEdges.Length];for(int e=0;e<map.hdEdges.Length;e++)prev[e]=new List<int>();
    for(int e=0;e<map.hdEdges.Length;e++)if(map.hdEdges[e].next!=null)foreach(int n in map.hdEdges[e].next)if(n>=0&&n<prev.Length)prev[n].Add(e);
    for(int step=0;step<4;step++){var nextFrontier=new List<int>();foreach(int e in frontier){var around=new List<int>(prev[e]);if(map.hdEdges[e].next!=null)around.AddRange(map.hdEdges[e].next);foreach(int n in around)if(n>=0&&n<map.hdEdges.Length&&!map.hdEdges[n].disabled&&map.hdEdges[n].change==0&&reach.Add(n))nextFrontier.Add(n);}frontier=nextFrontier;}
    var depths=new List<float>{original.bayOffset};for(float o=3.1f;o<=(original.reviewedOpposite?8f:3.9f)+.01f;o+=.4f)if(Mathf.Abs(o-original.bayOffset)>.05f)depths.Add(o);
    foreach(int e in reach){var h=map.hdEdges[e];if(h.turn!=0||graph.paths[e]==null||Vector3.Dot(graph.paths[e].Tangent(graph.paths[e].length*.5f).normalized,dir0)<.9f)continue;var full=LineagePath(map,graph,h.id,e);if(full==null)continue;
     foreach(bool compact in new[]{original.compactBay,true})foreach(float depth in depths)for(float at=0;at<=full.length;at+=.5f){
      var pos=full.Position(at);float shift=Vector3.Distance(new Vector3(pos.x,0,pos.z),origin);if(best!=null&&shift>=best.shift)continue;
      var dir=full.Tangent(at);dir.y=0;dir.Normalize();var right=TrafficSystem.Right(dir);var passenger=pos+right*(depth+2.4f);
      var c=Copy(original);c.compactBay=compact;c.bayOffset=depth;c.laneId=h.id;c.laneAt=at;c.x=pos.x;c.z=pos.z;c.dx=dir.x;c.dz=dir.z;c.passengerX=passenger.x;c.passengerZ=passenger.z;
      var args=new object[]{map,graph,geometry,c,null,null};
      if((bool)validate.Invoke(null,args))best=new Fit{compact=compact,bayOffset=depth,stopId=c.stopId,laneId=h.id,laneAt=at,x=pos.x,z=pos.z,dx=dir.x,dz=dir.z,passengerX=passenger.x,passengerZ=passenger.z,shift=shift};else lastReason=(string)args[5];}
    }
   }
   if(best!=null)fits.Add(best);else unresolved.Add(original.stopId+": "+lastReason);
  }
  var folder=Path.GetFullPath(Path.Combine("..","..","artifacts","passenger-stops"));Directory.CreateDirectory(folder);
  File.WriteAllText(Path.Combine(folder,"refit.json"),JsonUtility.ToJson(new Output{fits=fits.ToArray(),unresolved=unresolved.ToArray()},true));
  Debug.Log("PASSENGER_STOP_REFIT fits="+fits.Count+" unresolved="+unresolved.Count+"\n"+string.Join("\n",fits.Select(f=>f.stopId+" "+f.laneId+"@"+f.laneAt+" shift="+f.shift.ToString("F1")+(f.compact?" compact":"")+(f.bayOffset>0?" bay="+f.bayOffset.ToString("F1"):"")))+"\n"+string.Join("\n",unresolved));
 }
 // Same lineage rule as PassengerStopCatalog.Validate: a lane cut into authoring pieces is measured as one path.
 static AssistedRoadNetwork.Path LineagePath(MapData map,HdRoadGraph graph,string laneId,int edge){
  if(map.editorDocument==null)return graph.paths[edge];
  var lineage=map.editorDocument.lanes.Where(l=>RoadMapAuthoringOperations.Origin(l)==laneId).OrderBy(l=>l.sourceOffset).ToArray();
  if(lineage.Length<=1)return graph.paths[edge];
  var points=new List<Vector3>();float offset=lineage[0].sourceOffset;
  for(int k=0;k<lineage.Length;k++){var lane=lineage[k];int index=Array.FindIndex(graph.edges,e=>e.id==lane.id&&!e.disabled&&e.turn==0&&e.change==0);if(index<0)return null;var segment=graph.paths[index];
   if(k>0&&(Mathf.Abs(lane.sourceOffset-offset)>.02f||lineage[k-1].toNode!=lane.fromNode||!lineage[k-1].next.Contains(lane.id)||Vector3.Distance(points.Last(),segment.points[0])>.02f))return null;
   if(k==0)points.Add(segment.points[0]);points.AddRange(segment.points.Skip(1));offset=lane.sourceOffset+segment.length;}
  return new AssistedRoadNetwork.Path(points.ToArray());
 }
 static PassengerStopCandidate Copy(PassengerStopCandidate c){return JsonUtility.FromJson<PassengerStopCandidate>(JsonUtility.ToJson(c));}
}
