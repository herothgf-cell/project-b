using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

// Fab Megascans application candidate 5 (docs/proposals/2026-11-28-fab-megascans-application-candidates.md):
// vending machines and litter bins so stops, taxi ranks and roadside facilities read from a distance.
// - every game passenger stop (catalogue): a Korean two-slot street bin (general / recycling) on the pavement behind the kerb
// - every taxi rank: a pair of vending machines and a bin (added when the ranks are set up)
// - restaurants, rest areas and parking: a vending machine and a bin by the entrance
// Hand-made low-poly cartoon pieces, no brand marks; visual only (no colliders), one mesh per area.
public static class StreetFurniture {
 public const string RootName="자판기와 휴지통",RankRootName="승강장 자판기";
 public static int Bins {get;private set;}
 public static int Machines {get;private set;}
 public static int RankMachines {get;private set;}
 public static readonly List<(Vector3 at,Vector3 front)> Placed=new List<(Vector3,Vector3)>();

 const int Grey=0,Lid=1,Slot=2,Blue=3,Green=4,Panel=5,Dark=6,BodyBase=7;
 static readonly Color[] Bodies={new Color(.80f,.17f,.15f),new Color(.18f,.38f,.72f),new Color(.93f,.93f,.90f),new Color(.95f,.62f,.12f)};
 static readonly Color[] Cans={new Color(.85f,.18f,.16f),new Color(.98f,.80f,.18f),new Color(.20f,.55f,.85f),new Color(.30f,.70f,.36f),new Color(.95f,.95f,.95f)};
 static int Subs {get{return BodyBase+Bodies.Length+Cans.Length;}}
 sealed class Parts {public readonly List<Vector3> v=new List<Vector3>();public readonly List<int>[] t;public Parts(int n){t=new List<int>[n];for(int i=0;i<n;i++)t[i]=new List<int>();}}

 public static void Draw(MapData map,Transform parent){
  Bins=Machines=0;Placed.Clear();
  if(map==null||map.mapId!="eungye")return;
  var roads=new UtilityPoles.SegmentGrid(map);var parts=new Dictionary<Vector2Int,Parts>();
  var catalog=PassengerStopCatalog.For(map);var stops=catalog!=null&&catalog.Stops!=null&&catalog.Stops.Length>0?catalog.Stops:map.stops;
  if(stops!=null)foreach(var s in stops){
   var dir=s.Direction;dir.y=0;if(dir.sqrMagnitude<.01f)continue;dir.Normalize();var right=TrafficSystem.Right(dir);
   if(Spot(map,roads,s.Kerb-dir*3.5f,right,out var at)){Bin(Chunk(parts,at),at,-right);Bins++;Placed.Add((at,-right));}
  }
  foreach(string kind in new[]{"restaurant","rest","parking"})foreach(var service in ProjectMapScene.Services(map,kind)){
   var dir=service.Direction;dir.y=0;if(dir.sqrMagnitude<.01f)continue;dir.Normalize();var right=TrafficSystem.Right(dir);
   var basePoint=service.Position+right*4.2f;uint h=DrunkRideState.Hash((service.name??kind)+":"+kind);
   if(Spot(map,roads,basePoint+dir*2.5f,right,out var m)){Machine(Chunk(parts,m),m,-right,(int)(h%(uint)Bodies.Length),h);Machines++;Placed.Add((m,-right));
    if(Spot(map,roads,m+dir*1.3f,right,out var b)){Bin(Chunk(parts,b),b,-right);Bins++;}}
  }
  if(parts.Count==0)return;
  var old=parent.Find(RootName);if(old)UnityEngine.Object.Destroy(old.gameObject);
  Render(parts,parent,RootName);
  Debug.Log("STREET_FURNITURE bins="+Bins+" machines="+Machines);
 }
 // Taxi ranks are resolved at run time (TaxiRanks.Initialize): two machines and a bin ahead of the rank's stop.
 public static void DrawRanks(MapData map,Transform parent,IEnumerable<(Vector3 kerb,Vector3 dir,string id)> ranks){
  RankMachines=0;if(map==null||parent==null)return;
  var roads=new UtilityPoles.SegmentGrid(map);var parts=new Dictionary<Vector2Int,Parts>();
  foreach(var r in ranks){
   var dir=r.dir;dir.y=0;if(dir.sqrMagnitude<.01f)continue;dir.Normalize();var right=TrafficSystem.Right(dir);uint h=DrunkRideState.Hash(r.id??"rank");
   if(!Spot(map,roads,r.kerb+dir*4.5f,right,out var a))continue;
   Machine(Chunk(parts,a),a,-right,(int)(h%(uint)Bodies.Length),h);RankMachines++;Placed.Add((a,-right));
   var second=a+dir*1.02f;if(Clear(map,roads,second)){Machine(Chunk(parts,second),second,-right,(int)((h>>3)%(uint)Bodies.Length),h>>5);RankMachines++;}
   var bin=a+dir*2.2f;if(Clear(map,roads,bin)){Bin(Chunk(parts,bin),bin,-right);Bins++;}
  }
  var old=parent.Find(RankRootName);if(old)UnityEngine.Object.Destroy(old.gameObject);
  if(parts.Count>0)Render(parts,parent,RankRootName);
  Debug.Log("STREET_FURNITURE rankMachines="+RankMachines);
 }

 // A pavement spot near the wanted point: off every carriageway and out of buildings, stepping away from the kerb.
 static bool Spot(MapData map,UtilityPoles.SegmentGrid roads,Vector3 near,Vector3 away,out Vector3 at){
  for(float step=1.2f;step<=4.2f;step+=.3f){var p=near+away*step;p.y=0;if(Clear(map,roads,p)){at=p;return true;}}
  at=Vector3.zero;return false;
 }
 static bool Clear(MapData map,UtilityPoles.SegmentGrid roads,Vector3 p){
  if(roads.Near(p,.45f)||RoadsidePlacement.InBuilding(map,p))return false;
  foreach(var q in UtilityPoles.Positions){var d=q-p;d.y=0;if(d.sqrMagnitude<.9f*.9f)return false;}
  return true;
 }

 static void Machine(Parts c,Vector3 at,Vector3 front,int body,uint seed){
  var rot=Quaternion.LookRotation(front,Vector3.up);var right=rot*Vector3.right;
  Vector3 P(float x,float y,float z){return at+right*x+Vector3.up*y+front*z;}
  Box(c,BodyBase+body,P(0,.92f,0),rot,new Vector3(.92f,1.84f,.72f));
  Box(c,Panel,P(0,1.74f,.365f),rot,new Vector3(.82f,.16f,.02f));
  Box(c,Panel,P(-.08f,1.28f,.365f),rot,new Vector3(.66f,.66f,.02f));
  for(int row=0;row<3;row++)for(int col=0;col<5;col++){uint h=seed^(uint)(row*31+col*7);Box(c,BodyBase+Bodies.Length+(int)(h*2654435761u>>28)%Cans.Length,P(-.34f+col*.13f,1.06f+row*.2f,.385f),rot,new Vector3(.085f,.15f,.03f));}
  Box(c,Dark,P(.36f,1.22f,.37f),rot,new Vector3(.1f,.42f,.03f));
  Box(c,Dark,P(0,.36f,.37f),rot,new Vector3(.62f,.2f,.03f));
  Box(c,Dark,P(0,.02f,0),rot,new Vector3(.94f,.05f,.74f));
 }
 static void Bin(Parts c,Vector3 at,Vector3 front){
  var rot=Quaternion.LookRotation(front,Vector3.up);var right=rot*Vector3.right;
  Vector3 P(float x,float y,float z){return at+right*x+Vector3.up*y+front*z;}
  Box(c,Grey,P(0,.47f,0),rot,new Vector3(.86f,.94f,.42f));
  Box(c,Lid,P(0,.97f,0),rot,new Vector3(.9f,.07f,.46f));
  foreach(float x in new[]{-.21f,.21f})Box(c,Slot,P(x,.8f,.215f),rot,new Vector3(.3f,.1f,.02f));
  Box(c,Blue,P(-.21f,.6f,.215f),rot,new Vector3(.3f,.12f,.015f));Box(c,Green,P(.21f,.6f,.215f),rot,new Vector3(.3f,.12f,.015f));
  Box(c,Dark,P(0,.02f,0),rot,new Vector3(.88f,.04f,.44f));
 }

 static void Render(Dictionary<Vector2Int,Parts> parts,Transform parent,string name){
  var root=new GameObject(name).transform;root.SetParent(parent,false);var mats=new Material[Subs];
  mats[Grey]=WorldBuilder.Mat("휴지통 몸체",new Color(.55f,.58f,.58f));mats[Lid]=WorldBuilder.Mat("휴지통 뚜껑",new Color(.32f,.35f,.36f));mats[Slot]=WorldBuilder.Mat("휴지통 투입구",new Color(.08f,.08f,.09f));
  mats[Blue]=WorldBuilder.Mat("휴지통 재활용 표시",new Color(.18f,.42f,.80f));mats[Green]=WorldBuilder.Mat("휴지통 일반 표시",new Color(.22f,.62f,.32f));
  mats[Panel]=WorldBuilder.Mat("자판기 진열창",new Color(.92f,.95f,.96f));mats[Dark]=WorldBuilder.Mat("자판기 투출구",new Color(.10f,.10f,.11f));
  for(int i=0;i<Bodies.Length;i++)mats[BodyBase+i]=WorldBuilder.Mat("자판기 몸체 "+i,Bodies[i]);
  for(int i=0;i<Cans.Length;i++)mats[BodyBase+Bodies.Length+i]=WorldBuilder.Mat("자판기 음료 "+i,Cans[i]);
  foreach(var pair in parts){
   var mesh=new Mesh{name="Street furniture "+pair.Key};mesh.SetVertices(pair.Value.v);mesh.subMeshCount=Subs;for(int i=0;i<Subs;i++)mesh.SetTriangles(pair.Value.t[i],i);mesh.RecalculateNormals();mesh.RecalculateBounds();
   var go=new GameObject(name+" 묶음 "+pair.Key);go.transform.SetParent(root,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterials=mats;
  }
 }
 static Parts Chunk(Dictionary<Vector2Int,Parts> chunks,Vector3 p){var k=new Vector2Int(Mathf.FloorToInt(p.x/200),Mathf.FloorToInt(p.z/200));if(!chunks.TryGetValue(k,out var c))chunks[k]=c=new Parts(Subs);return c;}
 static void Box(Parts c,int sub,Vector3 centre,Quaternion rot,Vector3 size){
  var h=size*.5f;var faces=new[]{(Vector3.right,Vector3.up,Vector3.forward),(Vector3.left,Vector3.up,Vector3.back),(Vector3.up,Vector3.forward,Vector3.right),(Vector3.down,Vector3.back,Vector3.right),(Vector3.forward,Vector3.up,Vector3.left),(Vector3.back,Vector3.up,Vector3.right)};
  foreach(var f in faces){var n=f.Item1;var u=f.Item2;var r=f.Item3;int s=c.v.Count;
   Vector3 Q(float a,float b){return centre+rot*(Vector3.Scale(n,h)+Vector3.Scale(u,h)*a+Vector3.Scale(r,h)*b);}
   c.v.Add(Q(-1,-1));c.v.Add(Q(1,-1));c.v.Add(Q(1,1));c.v.Add(Q(-1,1));
   bool out_=Vector3.Dot(Vector3.Cross(c.v[s+1]-c.v[s],c.v[s+2]-c.v[s]),rot*n)>0;
   if(out_)c.t[sub].AddRange(new[]{s,s+1,s+2,s,s+2,s+3});else c.t[sub].AddRange(new[]{s,s+2,s+1,s,s+3,s+2});
  }
 }
}

// -streetFurnitureShot: counts the pieces and saves views of a taxi rank (if any) and a passenger stop.
public class StreetFurnitureProbe : MonoBehaviour {
 static bool Has(string a){return Array.IndexOf(Environment.GetCommandLineArgs(),a)>=0;}
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Attach(){if(Has("-streetFurnitureShot"))new GameObject("Street furniture probe").AddComponent<StreetFurnitureProbe>();}
 Camera cam;string folder;
 IEnumerator Start(){
  DriveSession s=null;float wait=0;var report=new StringBuilder();
  while((s==null||s.world==null||s.world.map==null)&&wait<40){s=FindObjectOfType<DriveSession>();wait+=Time.unscaledDeltaTime;yield return null;}
  while(s!=null&&!s.business&&wait<60){wait+=Time.unscaledDeltaTime;yield return null;}
  yield return new WaitForSecondsRealtime(3f);
  folder=Path.GetFullPath(Path.Combine("artifacts","street-furniture"));Directory.CreateDirectory(folder);
  int stops=s&&s.jobs!=null&&s.jobs.stops!=null?s.jobs.stops.Length:0;int ranks=s&&s.ranks?s.ranks.ranks.Count:0;
  bool ok=s!=null&&StreetFurniture.Bins>=stops/2&&StreetFurniture.Machines>0&&(ranks==0||StreetFurniture.RankMachines>=ranks);
  report.AppendLine("stops="+stops+" bins="+StreetFurniture.Bins+" machines="+StreetFurniture.Machines+" ranks="+ranks+" rankMachines="+StreetFurniture.RankMachines);
  int onRoad=0;if(s)foreach(var p in StreetFurniture.Placed)if(RoadsidePlacement.OnRoad(s.world.map,p.at,.2f))onRoad++;report.AppendLine("pieces on a road surface="+onRoad);ok&=onRoad==0;
  if(s!=null&&SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null&&StreetFurniture.Placed.Count>0){
   if(s.drivingCamera)s.drivingCamera.enabled=false;cam=new GameObject("Furniture capture").AddComponent<Camera>();cam.fieldOfView=58;cam.nearClipPlane=.05f;cam.farClipPlane=600;cam.enabled=false;Time.timeScale=0;
   int shot=0;if(ranks>0){var r=s.ranks.ranks[0];var right=TrafficSystem.Right(r.dir);var at=r.kerb+r.dir*4.5f+right*2;yield return Shot("rank",at-right*9+r.dir*7+Vector3.up*2.2f,at+Vector3.up*.9f);report.AppendLine("rank view "+r.data.name+" at "+r.kerb.ToString("F0"));shot++;}
   foreach(var p in StreetFurniture.Placed){if(shot>=3)break;var side=TrafficSystem.Right(p.front);yield return Shot("piece"+shot,p.at+p.front*4.5f+side*2.2f+Vector3.up*1.7f,p.at+Vector3.up*.7f);shot++;}
  }
  report.AppendLine("success="+ok);File.WriteAllText(Path.Combine(folder,"street-furniture.txt"),report.ToString());
  Debug.Log("STREET_FURNITURE_"+(ok?"OK":"FAILED")+"\n"+report);Application.Quit(ok?0:1);
 }
 IEnumerator Shot(string name,Vector3 from,Vector3 at){
  cam.transform.SetPositionAndRotation(from,Quaternion.LookRotation(at-from));
  yield return new WaitForEndOfFrame();
  var rt=new RenderTexture(1600,900,24){antiAliasing=4};var prev=RenderTexture.active;cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
  var tex=new Texture2D(1600,900,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();
  File.WriteAllBytes(Path.Combine(folder,"street-furniture-"+name+".png"),tex.EncodeToPNG());
  cam.targetTexture=null;RenderTexture.active=prev;Destroy(tex);rt.Release();Destroy(rt);
 }
}
