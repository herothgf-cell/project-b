using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

// Fab Megascans application candidate 3 (docs/proposals/2026-11-28-fab-megascans-application-candidates.md):
// Korean concrete utility poles with cross-arms, insulators, the odd pole transformer and sagging wires.
// The Megascans pole kit is Japanese and is not shipped; these are hand-made low-poly cartoon meshes.
// Eungye new town has buried lines, so poles stand only along alleys and narrow streets (old Eunhaeng-dong
// blocks) next to buildings, on one side of each street. Visual only: no colliders, chunked meshes.
public static class UtilityPoles {
 public const string RootName="전신주와 전선";
 const float MaxRoadWidth=8.5f,Spacing=30,MinGap=12,MaxSpan=42,PoleHeight=10f,Cell=150;
 const int Limit=1400;
 public static int PoleCount {get;private set;}
 public static int SpanCount {get;private set;}
 public static int TransformerCount {get;private set;}
 public static Vector3[] Positions=new Vector3[0];

 sealed class Pole {public Vector3 at,across;public bool transformer;}
 sealed class Batch {
  public readonly List<Vector3> v=new List<Vector3>();public readonly List<int>[] t={new List<int>(),new List<int>(),new List<int>(),new List<int>(),new List<int>()};
 }
 const int Concrete=0,Steel=1,Insulator=2,Can=3,Wire=4;

 public static void Draw(MapData map,Transform parent){
  PoleCount=SpanCount=TransformerCount=0;Positions=new Vector3[0];
  if(map==null||map.mapId!="eungye"||map.roads==null||map.buildings==null)return;
  var roads=new SegmentGrid(map);var buildings=BuildingGrid(map);
  var blocked=new List<Vector3>();if(map.stops!=null)foreach(var s in map.stops)blocked.Add(s.V());
  if(map.editorDocument!=null&&map.editorDocument.facilities!=null)foreach(var f in map.editorDocument.facilities)blocked.Add(f.Position);
  var placed=new Dictionary<Vector2Int,List<Vector3>>();var poles=new List<Pole>();var spans=new List<(Pole a,Pole b)>();
  foreach(var road in map.roads){
   if(poles.Count>=Limit)break;
   if(road==null||road.points==null||road.points.Length<2||road.width<=0||road.width>MaxRoadWidth)continue;
   bool elevated=false;foreach(var p in road.points)if(p.elevation>.5f)elevated=true;if(elevated)continue;
   uint seed=DrunkRideState.Hash(road.id??road.name??"road");float side=seed%2==0?1:-1;
   Pole previous=null;float carry=6;int index=0;
   for(int i=1;i<road.points.Length&&poles.Count<Limit;i++){
    var a=road.points[i-1].V();var b=road.points[i].V();a.y=b.y=0;float len=Vector3.Distance(a,b);if(len<.01f)continue;var f=(b-a)/len;var right=TrafficSystem.Right(f);
    for(float t=carry;t<len;t+=Spacing){
     var centre=a+f*t;Vector3 spot=Vector3.zero;bool ok=false;
     for(float out_=0;out_<=2f&&!ok;out_+=.25f){var c=centre+right*side*(road.width*.5f+.6f+out_);if(!roads.Near(c,.35f)&&!InBuilding(map,buildings,c)&&Clear(blocked,c,3)){spot=c;ok=true;}}
     if(!ok||!BuildingNear(buildings,spot,26)||Crowded(placed,spot)){previous=null;index++;continue;}
     var pole=new Pole{at=spot,across=right*side,transformer=(DrunkRideState.Hash((road.id??"")+":"+index)%5)==0};
     poles.Add(pole);Remember(placed,spot);
     if(previous!=null&&Vector3.Distance(previous.at,spot)<=MaxSpan)spans.Add((previous,pole));
     previous=pole;index++;
    }
    carry=Mathf.Repeat(carry-len,Spacing);
   }
  }
  if(poles.Count==0)return;
  LinkLoose(map,buildings,poles,spans);
  var old=parent.Find(RootName);if(old)UnityEngine.Object.Destroy(old.gameObject);
  var root=new GameObject(RootName).transform;root.SetParent(parent,false);
  var chunks=new Dictionary<Vector2Int,Batch>();
  foreach(var p in poles){AddPole(ChunkAt(chunks,p.at),p);if(p.transformer)TransformerCount++;}
  foreach(var s in spans)AddSpan(ChunkAt(chunks,(s.a.at+s.b.at)*.5f),s.a,s.b);
  var mats=new[]{WorldBuilder.Mat("전신주 콘크리트",new Color(.70f,.70f,.67f)),WorldBuilder.Mat("전신주 완금",new Color(.30f,.31f,.33f)),WorldBuilder.Mat("전신주 애자",new Color(.86f,.86f,.82f)),WorldBuilder.Mat("주상 변압기",new Color(.55f,.60f,.58f)),WorldBuilder.Mat("전선",new Color(.06f,.06f,.07f))};
  foreach(var pair in chunks){
   var mesh=new Mesh{name="Utility poles "+pair.Key};if(pair.Value.v.Count>65000)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
   mesh.SetVertices(pair.Value.v);mesh.subMeshCount=5;for(int i=0;i<5;i++)mesh.SetTriangles(pair.Value.t[i],i);mesh.RecalculateNormals();mesh.RecalculateBounds();
   var go=new GameObject("전신주 묶음 "+pair.Key);go.transform.SetParent(root,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;
   var r=go.AddComponent<MeshRenderer>();r.sharedMaterials=mats;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
  }
  PoleCount=poles.Count;SpanCount=spans.Count;var list=new Vector3[poles.Count];for(int i=0;i<poles.Count;i++)list[i]=poles[i].at;Positions=list;
  Debug.Log("UTILITY_POLES poles="+PoleCount+" spans="+SpanCount+" transformers="+TransformerCount+" chunks="+chunks.Count);
 }

 // A pole left without a wire at a street end or across a junction takes the nearest pole within reach,
 // as long as the line does not pass through a building. Each pole carries at most three spans.
 static void LinkLoose(MapData map,Dictionary<Vector2Int,List<MapBuilding>> buildings,List<Pole> poles,List<(Pole a,Pole b)> spans){
  var degree=new Dictionary<Pole,int>();var linked=new HashSet<(Pole,Pole)>();foreach(var p in poles)degree[p]=0;
  foreach(var s in spans){degree[s.a]++;degree[s.b]++;linked.Add((s.a,s.b));linked.Add((s.b,s.a));}
  for(int pass=0;pass<2;pass++)foreach(var p in poles){
   if(degree[p]>=2)continue;Pole best=null;float nearest=36*36;
   foreach(var q in poles){if(q==p||degree[q]>=3||linked.Contains((p,q)))continue;float d=(q.at-p.at).sqrMagnitude;if(d<9*9||d>=nearest)continue;
    bool blocked=false;for(int k=1;k<8&&!blocked;k++)blocked=InBuilding(map,buildings,Vector3.Lerp(p.at,q.at,k/8f));if(blocked)continue;best=q;nearest=d;}
   if(best==null)continue;spans.Add((p,best));degree[p]++;degree[best]++;linked.Add((p,best));linked.Add((best,p));
  }
 }
 // Wire attachment points: two cross-arm ends, the pole-top pin, and the lower street-side cable.
 static Vector3[] Attach(Pole p){
  var up=Vector3.up;var road=-p.across;
  return new[]{p.at+up*9.28f-Cross(p)*.82f,p.at+up*9.28f+Cross(p)*.82f,p.at+up*(PoleHeight-.05f)+road*.05f,p.at+up*7.15f+road*.22f};
 }
 static Vector3 Cross(Pole p){return p.across;}
 static Vector3 Along(Pole p){return TrafficSystem.Right(-p.across);}

 static void AddPole(Batch c,Pole p){
  var rot=Quaternion.LookRotation(Along(p),Vector3.up);
  // tapered concrete shaft with a darker foot band left to the concrete colour (cartoon, no texture)
  Piece(c,Concrete,p.at,rot,(v,t)=>{ConstructionZoneProps.Frustum(v,t,0,PoleHeight,.19f,.125f,10);ConstructionZoneProps.Cap(v,t,PoleHeight,.125f,10);});
  // cross-arm across the street direction, with braces
  Box(c,Steel,p.at+Vector3.up*9.2f,rot,new Vector3(1.95f,.09f,.09f));
  Box(c,Steel,p.at+Vector3.up*8.95f+Cross(p)*.42f,rot*Quaternion.Euler(0,0,-32),new Vector3(.62f,.04f,.04f));
  Box(c,Steel,p.at+Vector3.up*8.95f-Cross(p)*.42f,rot*Quaternion.Euler(0,0,32),new Vector3(.62f,.04f,.04f));
  foreach(float x in new[]{-.82f,.82f})Piece(c,Insulator,p.at+Vector3.up*9.245f+Cross(p)*x,Quaternion.identity,(v,t)=>{ConstructionZoneProps.Frustum(v,t,0,.07f,.06f,.06f,8);ConstructionZoneProps.Frustum(v,t,.07f,.1f,.075f,.04f,8);ConstructionZoneProps.Cap(v,t,.1f,.04f,8);});
  Piece(c,Insulator,p.at+Vector3.up*PoleHeight,Quaternion.identity,(v,t)=>{ConstructionZoneProps.Frustum(v,t,0,.12f,.05f,.04f,8);ConstructionZoneProps.Cap(v,t,.12f,.04f,8);});
  // lower cable bracket on the street side
  var road=-p.across;Box(c,Steel,p.at+Vector3.up*7.15f+road*.13f,Quaternion.LookRotation(road),new Vector3(.06f,.06f,.26f));
  if(p.transformer){
   // pole-mounted transformer can on the building side, on a bracket, with a short lead to the arm
   var back=p.across;var at=p.at+back*.5f+Vector3.up*6.9f;
   Box(c,Steel,p.at+back*.25f+Vector3.up*7.45f,Quaternion.LookRotation(back),new Vector3(.08f,.08f,.5f));
   Box(c,Steel,p.at+back*.25f+Vector3.up*6.85f,Quaternion.LookRotation(back),new Vector3(.08f,.08f,.5f));
   Piece(c,Can,at,Quaternion.identity,(v,t)=>{ConstructionZoneProps.Frustum(v,t,0,.95f,.27f,.27f,12);ConstructionZoneProps.Frustum(v,t,.95f,1.05f,.27f,.22f,12);ConstructionZoneProps.Cap(v,t,1.05f,.22f,12);ConstructionZoneProps.Cap(v,t,0,.27f,12);});
   Piece(c,Insulator,at+Vector3.up*1.05f,Quaternion.identity,(v,t)=>{ConstructionZoneProps.Frustum(v,t,0,.14f,.045f,.035f,8);ConstructionZoneProps.Cap(v,t,.14f,.035f,8);});
   Tube(c,Wire,at+Vector3.up*1.19f,p.at+Vector3.up*9.28f+Cross(p)*.82f,.014f);
  }
 }
 static void AddSpan(Batch c,Pole a,Pole b){
  var pa=Attach(a);var pb=Attach(b);
  // keep each wire on the same side: match cross-arm ends by their offset along the span's right vector
  var span=b.at-a.at;span.y=0;var right=TrafficSystem.Right(span.normalized);
  if(Vector3.Dot(pa[0]-pa[1],right)*Vector3.Dot(pb[0]-pb[1],right)<0){var x=pb[0];pb[0]=pb[1];pb[1]=x;}
  float length=span.magnitude;float sag=Mathf.Clamp(length*.022f,.35f,.9f);
  for(int w=0;w<4;w++){
   float radius=w==3?.028f:.017f;Vector3 prev=pa[w];const int Steps=6;
   for(int s=1;s<=Steps;s++){float u=s/(float)Steps;var q=Vector3.Lerp(pa[w],pb[w],u)-Vector3.up*(sag*(w==3?1.25f:1f)*4*u*(1-u));Tube(c,Wire,prev,q,radius);prev=q;}
  }
 }

 // ---- mesh helpers -------------------------------------------------------------------------------
 static Batch ChunkAt(Dictionary<Vector2Int,Batch> chunks,Vector3 p){var k=new Vector2Int(Mathf.FloorToInt(p.x/Cell),Mathf.FloorToInt(p.z/Cell));if(!chunks.TryGetValue(k,out var c))chunks[k]=c=new Batch();return c;}
 static void Piece(Batch c,int sub,Vector3 at,Quaternion rot,Action<List<Vector3>,List<int>> build){
  var v=new List<Vector3>();var t=new List<int>();build(v,t);int start=c.v.Count;foreach(var p in v)c.v.Add(at+rot*p);foreach(int i in t)c.t[sub].Add(start+i);
 }
 static void Box(Batch c,int sub,Vector3 centre,Quaternion rot,Vector3 size){
  var h=size*.5f;var faces=new[]{(Vector3.right,Vector3.up,Vector3.forward),(Vector3.left,Vector3.up,Vector3.back),(Vector3.up,Vector3.forward,Vector3.right),(Vector3.down,Vector3.back,Vector3.right),(Vector3.forward,Vector3.up,Vector3.left),(Vector3.back,Vector3.up,Vector3.right)};
  foreach(var f in faces){var n=f.Item1;var u=f.Item2;var r=f.Item3;int s=c.v.Count;
   Vector3 P(float a,float b){var local=Vector3.Scale(n,h)+Vector3.Scale(u,h)*a+Vector3.Scale(r,h)*b;return centre+rot*local;}
   c.v.Add(P(-1,-1));c.v.Add(P(1,-1));c.v.Add(P(1,1));c.v.Add(P(-1,1));
   // Unity front faces: Cross(e1,e2) points out
   var e1=c.v[s+1]-c.v[s];var e2=c.v[s+2]-c.v[s];bool outward=Vector3.Dot(Vector3.Cross(e1,e2),rot*n)>0;
   if(outward)c.t[sub].AddRange(new[]{s,s+1,s+2,s,s+2,s+3});else c.t[sub].AddRange(new[]{s,s+2,s+1,s,s+3,s+2});
  }
 }
 static void Tube(Batch c,int sub,Vector3 a,Vector3 b,float r){
  var d=b-a;if(d.sqrMagnitude<1e-6f)return;var f=d.normalized;var side=Vector3.Cross(f,Vector3.up);if(side.sqrMagnitude<1e-4f)side=Vector3.Cross(f,Vector3.right);side.Normalize();var up=Vector3.Cross(side,f);
  int s=c.v.Count;var ring=new[]{side,up,-side,-up};
  foreach(var o in ring)c.v.Add(a+o*r);foreach(var o in ring)c.v.Add(b+o*r);
  for(int i=0;i<4;i++){int j=(i+1)%4;c.t[sub].AddRange(new[]{s+i,s+4+i,s+4+j,s+i,s+4+j,s+j});}
 }

 // ---- placement helpers ----------------------------------------------------------------------------
 internal sealed class SegmentGrid {
  readonly Dictionary<Vector2Int,List<(Vector3 a,Vector3 b,float half)>> cells=new Dictionary<Vector2Int,List<(Vector3,Vector3,float)>>();const float Size=24;
  public SegmentGrid(MapData map){
   foreach(var road in map.roads){if(road?.points==null)continue;for(int i=1;i<road.points.Length;i++){var a=road.points[i-1].V();var b=road.points[i].V();a.y=b.y=0;float half=road.width*.5f;
    var min=Vector3.Min(a,b)-Vector3.one*(half+2);var max=Vector3.Max(a,b)+Vector3.one*(half+2);
    for(int x=Mathf.FloorToInt(min.x/Size);x<=Mathf.FloorToInt(max.x/Size);x++)for(int z=Mathf.FloorToInt(min.z/Size);z<=Mathf.FloorToInt(max.z/Size);z++){var k=new Vector2Int(x,z);if(!cells.TryGetValue(k,out var l))cells[k]=l=new List<(Vector3,Vector3,float)>();l.Add((a,b,half));}}}
  }
  public bool Near(Vector3 p,float clearance){p.y=0;if(!cells.TryGetValue(new Vector2Int(Mathf.FloorToInt(p.x/Size),Mathf.FloorToInt(p.z/Size)),out var l))return false;
   foreach(var s in l){var d=s.b-s.a;float q=d.sqrMagnitude<1e-4f?0:Mathf.Clamp01(Vector3.Dot(p-s.a,d)/d.sqrMagnitude);if((p-(s.a+d*q)).sqrMagnitude<=(s.half+clearance)*(s.half+clearance))return true;}return false;}
 }
 static Dictionary<Vector2Int,List<MapBuilding>> BuildingGrid(MapData map){
  var g=new Dictionary<Vector2Int,List<MapBuilding>>();
  foreach(var b in map.buildings){if(b?.points==null||b.points.Length<3)continue;var seen=new HashSet<Vector2Int>();foreach(var p in b.points){var k=new Vector2Int(Mathf.FloorToInt(p.x/32),Mathf.FloorToInt(p.z/32));if(seen.Add(k)){if(!g.TryGetValue(k,out var l))g[k]=l=new List<MapBuilding>();l.Add(b);}}}
  return g;
 }
 static bool InBuilding(MapData map,Dictionary<Vector2Int,List<MapBuilding>> grid,Vector3 p){
  for(int dx=-1;dx<=1;dx++)for(int dz=-1;dz<=1;dz++){if(!grid.TryGetValue(new Vector2Int(Mathf.FloorToInt(p.x/32)+dx,Mathf.FloorToInt(p.z/32)+dz),out var l))continue;
   foreach(var b in l){bool inside=false;for(int i=0,k=b.points.Length-1;i<b.points.Length;k=i++){var a=b.points[i];var c=b.points[k];if((a.z>p.z)!=(c.z>p.z)&&p.x<(c.x-a.x)*(p.z-a.z)/(c.z-a.z)+a.x)inside=!inside;}if(inside)return true;
    // keep a hand's width off the wall
    for(int i=0,k=b.points.Length-1;i<b.points.Length;k=i++){var a=b.points[k].V();var c=b.points[i].V();a.y=c.y=0;var d=c-a;float q=d.sqrMagnitude<1e-4f?0:Mathf.Clamp01(Vector3.Dot(p-a,d)/d.sqrMagnitude);var pp=p;pp.y=0;if((pp-(a+d*q)).sqrMagnitude<.45f*.45f)return true;}}}
  return false;
 }
 static bool BuildingNear(Dictionary<Vector2Int,List<MapBuilding>> grid,Vector3 p,float radius){
  for(int dx=-1;dx<=1;dx++)for(int dz=-1;dz<=1;dz++){if(!grid.TryGetValue(new Vector2Int(Mathf.FloorToInt(p.x/32)+dx,Mathf.FloorToInt(p.z/32)+dz),out var l))continue;foreach(var b in l)foreach(var q in b.points){var d=new Vector2(q.x-p.x,q.z-p.z);if(d.sqrMagnitude<radius*radius)return true;}}
  return false;
 }
 static bool Clear(List<Vector3> blocked,Vector3 p,float r){foreach(var b in blocked){var d=b-p;d.y=0;if(d.sqrMagnitude<r*r)return false;}return true;}
 static bool Crowded(Dictionary<Vector2Int,List<Vector3>> placed,Vector3 p){var k=new Vector2Int(Mathf.FloorToInt(p.x/MinGap),Mathf.FloorToInt(p.z/MinGap));for(int dx=-1;dx<=1;dx++)for(int dz=-1;dz<=1;dz++){if(!placed.TryGetValue(new Vector2Int(k.x+dx,k.y+dz),out var l))continue;foreach(var q in l)if((q-p).sqrMagnitude<MinGap*MinGap)return true;}return false;}
 static void Remember(Dictionary<Vector2Int,List<Vector3>> placed,Vector3 p){var k=new Vector2Int(Mathf.FloorToInt(p.x/MinGap),Mathf.FloorToInt(p.z/MinGap));if(!placed.TryGetValue(k,out var l))placed[k]=l=new List<Vector3>();l.Add(p);}
}

// -utilityPoleShot: counts the poles and saves street-level and raised views (artifacts/utility-poles).
public class UtilityPolesProbe : MonoBehaviour {
 static bool Has(string a){return Array.IndexOf(Environment.GetCommandLineArgs(),a)>=0;}
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Attach(){if(Has("-utilityPoleShot"))new GameObject("Utility pole probe").AddComponent<UtilityPolesProbe>();}
 Camera cam;string folder;
 IEnumerator Start(){
  DriveSession s=null;float wait=0;var report=new StringBuilder();
  while((s==null||s.world==null||s.world.map==null)&&wait<40){s=FindObjectOfType<DriveSession>();wait+=Time.unscaledDeltaTime;yield return null;}
  while(s!=null&&!s.business&&wait<60){wait+=Time.unscaledDeltaTime;yield return null;}
  yield return new WaitForSecondsRealtime(2f);
  folder=Path.GetFullPath(Path.Combine("artifacts","utility-poles"));Directory.CreateDirectory(folder);
  bool ok=s!=null&&UtilityPoles.PoleCount>50&&UtilityPoles.SpanCount>UtilityPoles.PoleCount/3&&s.world.transform.Find(UtilityPoles.RootName);
  report.AppendLine("poles="+UtilityPoles.PoleCount+" spans="+UtilityPoles.SpanCount+" transformers="+UtilityPoles.TransformerCount);
  // no pole on a carriageway or inside the closed construction lanes' road
  int onRoad=0;if(s!=null)foreach(var p in UtilityPoles.Positions)if(RoadsidePlacement.OnRoad(s.world.map,p,.2f))onRoad++;report.AppendLine("poles on a road surface="+onRoad);ok&=onRoad==0;
  if(s!=null&&SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null&&UtilityPoles.Positions.Length>0){
   if(s.drivingCamera)s.drivingCamera.enabled=false;cam=new GameObject("Pole capture").AddComponent<Camera>();cam.fieldOfView=62;cam.nearClipPlane=.08f;cam.farClipPlane=700;cam.enabled=false;Time.timeScale=0;
   // pick the pole with the most neighbours within 70 m: a street with a run of wires
   var all=UtilityPoles.Positions;int best=0,bestCount=-1;for(int i=0;i<all.Length;i++){int n=0;foreach(var q in all)if((q-all[i]).sqrMagnitude<70*70)n++;if(n>bestCount){bestCount=n;best=i;}}
   var p0=all[best];Vector3 next=p0;float nd=float.MaxValue;foreach(var q in all){float d=(q-p0).sqrMagnitude;if(d>1&&d<nd){nd=d;next=q;}}
   var along=(next-p0);along.y=0;along.Normalize();var side=TrafficSystem.Right(along);
   report.AppendLine("view pole="+p0.ToString("F0")+" neighbours="+bestCount);
   yield return Shot("street",p0-along*14-side*3.5f+Vector3.up*1.4f,p0+along*20+Vector3.up*5.5f);
   yield return Shot("close",p0-side*4.5f+along*2.5f+Vector3.up*5,p0+Vector3.up*8.3f);
   yield return Shot("raised",p0-along*30-side*18+Vector3.up*24,p0+along*25);
  }
  report.AppendLine("success="+ok);File.WriteAllText(Path.Combine(folder,"utility-poles.txt"),report.ToString());
  Debug.Log("UTILITY_POLES_"+(ok?"OK":"FAILED")+"\n"+report);Application.Quit(ok?0:1);
 }
 IEnumerator Shot(string name,Vector3 from,Vector3 at){
  cam.transform.SetPositionAndRotation(from,Quaternion.LookRotation(at-from));
  yield return new WaitForEndOfFrame();
  var rt=new RenderTexture(1600,900,24){antiAliasing=4};var prev=RenderTexture.active;cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
  var tex=new Texture2D(1600,900,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();
  File.WriteAllBytes(Path.Combine(folder,"utility-poles-"+name+".png"),tex.EncodeToPNG());
  cam.targetTexture=null;RenderTexture.active=prev;Destroy(tex);rt.Release();Destroy(rt);
 }
}
