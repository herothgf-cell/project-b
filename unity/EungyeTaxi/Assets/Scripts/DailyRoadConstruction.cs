using System;
using System.Runtime.CompilerServices;
using UnityEngine;

// Construction day card: one curb-side lane closes for the day.
// The first site was survey #48 (Y08), westbound Gyeysu-ro in front of the Hyundai Oilbank.
// 2026-11-28: six more sites across Eungye (sites 4 and 6 replaced the same day: closing the lane
// changes that cut across their work zones cut off a downstream stop).
// 2026-11-29: sites 0, 3 and 5 replaced: their stretches were cut off from every passenger stop
// (no route reached them even with the lane open), so no fare ever met the work zone.
// Each was found by DailyRoadConstructionSiteFinder
// (straight outermost lane, open lane of the same direction on its left, no passenger stop,
// predecessors and successors keep another way, every stop pair stays reachable, on the network
// the stops reach and used by fare routes while open) and is
// re-checked by DailyRoadConstructionChecks. A campaign moves to the next site on each
// construction day (the condition rotation repeats every five days).
public static class DailyRoadConstruction {
 public sealed class Site {public readonly string laneId,road,place;public Site(string laneId,string road,string place){this.laneId=laneId;this.road=road;this.place=place;}}
 public static readonly Site[] Sites={
  new Site("local:5427:14252:4512:13708:part:1","계수로","은계중교"),
  // 2026-12-02: map r114 (Daeeun-ro signalised junction) cut the Daeeun-ro lane to 8.8 m; replaced.
  // 2026-12-02: the refitted stop EG-GAME-10-B sits on the next piece of the 제일풍경채더숲 lane; replaced.
  new Site("A2218G611417:1","수인로","골드웨이1차"),
  // 2026-12-02: after map r113 (J4396 lanes) closing the 은행우남 lane left its feeder without another way; replaced.
  new Site("local:6118:12259:4679:13430:part:1","은계로","우평라비엔"),
  new Site("local:1149:5713:2360:7756:part:1","은행로","은행푸르지오4차"),
  new Site("local:7737:9374:7933:6566:part:1","은계로","우미린더퍼스트"),
  new Site("editor:segment:bG9jYWw6ODI2NTo2MzA1OjkwNTY6MTA4NTE:r43-58-east-gate-outer","은계중앙로","은계네이처포레"),
  // 2026-12-02: the refitted stop S06-B sits on the next piece of the 은행대우2차 lane; replaced.
  new Site("editor:segment:bG9jYWw6ODEzMTozOTc3OjgyMDM6NjE1OTpwYXJ0OjI:c6993f3176eb4531a1f571f8efb69a3c","은계로","은계네이처포레 서쪽"),
 };
 public static int ActiveSite {get;private set;}
 public static Site Active {get{return Sites[ActiveSite];}}
 public static string RoadLabel {get{return Active.road+" 서행 · "+Active.place+" 앞";}}

 // Same campaign and day = same site; consecutive construction days use consecutive sites.
 public static int SiteFor(string seed,int conditionDay){
  uint state=2166136261;foreach(char c in seed??""){state^=c;state*=16777619;}
  int cycle=(Math.Max(1,conditionDay)-1)/5;
  return (int)((state%(uint)Sites.Length+(uint)cycle)%(uint)Sites.Length);
 }

 // {road} and {place} in condition-card and radio text. Texts saved from the single-site
 // version still name Gyeysu-ro and the Hyundai Oilbank; they are swapped for the current site.
 public static string Fill(string text){
  if(string.IsNullOrEmpty(text))return text;
  text=text.Replace("계수로 현대오일뱅크 앞","{road} {place} 앞").Replace("현대오일뱅크 앞","{place} 앞").Replace("계수로","{road}");
  return text.Replace("{road}",Active.road).Replace("{place}",Active.place);
 }

 sealed class Segment {
  public int edge=-1;public int[] extra=Array.Empty<int>();
  public Vector3[] points=Array.Empty<Vector3>();
 }
 static readonly ConditionalWeakTable<MapData,Segment[]> segments=new ConditionalWeakTable<MapData,Segment[]>();
 static Segment For(MapData map,int site){
  if(map==null||site<0||site>=Sites.Length)return null;
  return segments.GetValue(map,m=>new Segment[Sites.Length])[site]??=Find(map,site);
 }
 static Segment Find(MapData map,int site){
  var result=new Segment();
  if(map.mapId!="eungye"||!map.hybrid||map.hdEdges==null)return result;
  string id=Sites[site].laneId;
  int edge=Array.FindIndex(map.hdEdges,e=>e.id==id&&!e.disabled);
  if(edge<0)return result;
  result.edge=edge;
  result.points=Array.ConvertAll(map.hdEdges[edge].points,p=>p.V());
  result.extra=Overlapping(map,edge,result.points);
  return result;
 }
 // 2026-11-28 construction-day drive: lane changes that cut across the work zone (from the open lane
 // into the lane after the closure, before the closure ends) close with it; the merge out of the
 // closure toward the open lane stays open, otherwise guidance and
 // traffic steer through the cones. Same direction, a sample within 1.7 m of the closed centreline
 // and away from both of its ends.
 public static int[] Overlapping(MapData map,int edge,Vector3[] lane){
  float length=0;var at=new float[lane.Length];for(int i=1;i<lane.Length;i++){length+=Flat(lane[i]-lane[i-1]).magnitude;at[i]=length;}
  var dir=Flat(lane[lane.Length-1]-lane[0]).normalized;var found=new System.Collections.Generic.List<int>();
  for(int e=0;e<map.hdEdges.Length;e++){
   var other=map.hdEdges[e];if(e==edge||other.disabled||other.points==null||other.points.Length<2)continue;
   var a=other.points[0].V();var b=other.points[other.points.Length-1].V();if(Vector3.Dot(Flat(b-a).normalized,dir)<.5f)continue;
   // only moves toward the closed (curb) side: merging out of the closure toward the open lane stays open
   var left=new Vector3(-dir.z,0,dir.x);if(Vector3.Dot(Flat(b-lane[0]),left)>Vector3.Dot(Flat(a-lane[0]),left)-1f)continue;
   bool hit=false;
   var samples=new System.Collections.Generic.List<Vector3>();
   for(int k=1;k<other.points.Length;k++){var p0=other.points[k-1].V();var p1=other.points[k].V();int n=Mathf.Max(1,Mathf.CeilToInt(Flat(p1-p0).magnitude));for(int j=0;j<=n;j++)samples.Add(Vector3.Lerp(p0,p1,j/(float)n));}
   foreach(var p in samples){if(hit)break;
    for(int i=1;i<lane.Length;i++){
     var s=Flat(lane[i]-lane[i-1]);float len=s.magnitude;if(len<1e-4f)continue;float t=Mathf.Clamp01(Vector3.Dot(Flat(p-lane[i-1]),s)/(len*len));
     float along=at[i-1]+t*len,dist=Flat(p-(lane[i-1]+s*t)).magnitude;
     if(dist<1.7f&&along>1.5f&&along<length-1.5f){hit=true;break;}
    }
   }
   if(hit)found.Add(e);
  }
  return found.ToArray();
 }
 static Vector3 Flat(Vector3 v){v.y=0;return v;}
 public static int[] ExtraEdges(MapData map,int site){return For(map,site)?.extra??Array.Empty<int>();}
 public static int EdgeIndex(MapData map){return EdgeIndex(map,ActiveSite);}
 public static int EdgeIndex(MapData map,int site){return For(map,site)?.edge??-1;}
 // World-space centerline for map overlays. The returned points are shared.
 public static Vector3[] Preview(MapData map){return Preview(map,ActiveSite);}
 public static Vector3[] Preview(MapData map,int site){return For(map,site)?.points??Array.Empty<Vector3>();}
 static bool Supported(DriveSession session){
  return session&&session.world&&session.business&&!session.business.SimulationSession&&!RoadMapRuntime.Trial&&!PracticeSession.Enabled;
 }
 public static Vector3[] Preview(DriveSession session){return Supported(session)?Preview(session.world.map):Array.Empty<Vector3>();}

 // Map-only use (editor checks). Selecting another site reopens the previous one.
 public static bool Apply(MapData map,bool closed){return Apply(map,closed,ActiveSite);}
 public static bool Apply(MapData map,bool closed,int site){
  if(site<0||site>=Sites.Length)return false;
  if(site!=ActiveSite){int old=EdgeIndex(map,ActiveSite);if(old>=0)map.hdEdges[old].ClosedForConstruction=false;foreach(int extra in ExtraEdges(map,ActiveSite))map.hdEdges[extra].ClosedForConstruction=false;ActiveSite=site;}
  int index=EdgeIndex(map,site);
  if(index<0)return false;
  map.hdEdges[index].ClosedForConstruction=closed;
  foreach(int extra in ExtraEdges(map,site))map.hdEdges[extra].ClosedForConstruction=closed;
  return true;
 }

 public static bool Apply(DriveSession session,bool closed){return Apply(session,closed,ActiveSite);}
 public static bool Apply(DriveSession session,bool closed,int site){
  if(!Supported(session)||site<0||site>=Sites.Length)return false;
  if(site!=ActiveSite){Set(session,ActiveSite,false);ActiveSite=site;}
  return Set(session,site,closed);
 }
 static bool Set(DriveSession session,int site,bool closed){
  var map=session.world.map;
  int index=EdgeIndex(map,site);
  if(index<0)return false;
  var district=session.traffic?session.traffic.GetComponent<DistrictTraffic>():null;
  var edges=new System.Collections.Generic.List<int>{index};edges.AddRange(ExtraEdges(map,site));
  foreach(int e in edges){
   var lane=map.hdEdges[e];if(lane.ClosedForConstruction==closed)continue;
   lane.ClosedForConstruction=closed;
   if(session.jobs&&session.jobs.nav)session.jobs.nav.LaneAvailabilityChanged(e,closed);
   if(district)district.LaneAvailabilityChanged(e,closed);
  }
  if(site==ActiveSite)ConstructionZoneProps.Sync(session,closed);
  return true;
 }
}
