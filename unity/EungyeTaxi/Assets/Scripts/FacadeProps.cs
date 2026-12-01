using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

// Fab Megascans application candidate 4 (docs/proposals/2026-11-28-fab-megascans-application-candidates.md):
// outdoor air-conditioner units on low-rise walls and, on street-facing ground floors, a shop front of dark
// glass with a sign band. The grey building boxes gain a sense of floors and of shops. Hand-made low-poly
// cartoon pieces (no Megascans mesh is shipped); the sign faces carry blank lettering bars, no real names.
// Apartment towers (above 24 m) are left alone: their units sit inside balconies. Visual only, chunked meshes.
public static class FacadeProps {
 public const string RootName="건물 벽면 소품";
 const float MinHeight=3.5f,MaxHeight=24f,Floor=2.8f,Cell=150;
 const int ShopLimit=900,UnitLimit=3600;
 public static int ShopFaces {get;private set;}
 public static int Units {get;private set;}
 public static Vector3[] ShopFronts=new Vector3[0];
 public static Vector3[] ShopNormals=new Vector3[0];

 const int Glass=0,Frame=1,Casing=2,Fan=3,Inset=4,Letter=5,SignBase=6;
 static readonly Color[] SignColours={new Color(.80f,.20f,.16f),new Color(.16f,.36f,.70f),new Color(.98f,.74f,.14f),new Color(.18f,.55f,.33f),new Color(.95f,.48f,.12f),new Color(.45f,.25f,.55f)};
 sealed class Parts {public readonly List<Vector3> v=new List<Vector3>();public readonly List<int>[] t;public Parts(int n){t=new List<int>[n];for(int i=0;i<n;i++)t[i]=new List<int>();}}

 public static void Draw(MapData map,Transform parent){
  ShopFaces=Units=0;ShopFronts=new Vector3[0];ShopNormals=new Vector3[0];
  if(map==null||map.mapId!="eungye"||map.buildings==null||map.roads==null)return;
  var roads=new UtilityPoles.SegmentGrid(map);int subs=SignBase+SignColours.Length;
  var chunks=new Dictionary<Vector2Int,Parts>();var fronts=new List<Vector3>();var normals=new List<Vector3>();
  foreach(var b in map.buildings){
   if(b?.points==null||b.points.Length<3||b.height<MinHeight||b.height>MaxHeight)continue;
   if(SceneBuildingVisibility.Hidden(map,b.id)||b.id==HomeGarage.BuildingId)continue;
   float area=0;for(int i=0;i<b.points.Length;i++){var a=b.points[i];var c=b.points[(i+1)%b.points.Length];area+=a.x*c.z-c.x*a.z;}
   uint seed=DrunkRideState.Hash(b.id??b.name??"building");int floors=Mathf.Max(1,Mathf.FloorToInt(b.height/Floor));
   for(int i=0;i<b.points.Length;i++){
    var start=b.points[i].V();var end=b.points[(i+1)%b.points.Length].V();start.y=end.y=0;var line=end-start;float span=line.magnitude;if(span<2.5f||span>70)continue;
    var along=line/span;var outward=TrafficSystem.Right(along)*(area>=0?1:-1);var mid=(start+end)*.5f;
    var parts=Chunk(chunks,mid,subs);uint faceSeed=Mix(seed,(uint)i*7919u);
    bool street=false;if(span>=4.5f)for(float k=1.5f;k<=12&&!street;k+=1.5f)street=roads.Near(mid+outward*k,0);
    int firstUnitFloor=0;
    if(street&&ShopFaces<ShopLimit&&b.height>=MinHeight){ShopFront(parts,start,along,outward,span,faceSeed);ShopFaces++;fronts.Add(mid);normals.Add(outward);firstUnitFloor=1;}
    // units: about one slot in ten, never on a shop front's ground floor or across its sign band, at most three per face
    int slots=Mathf.Max(1,Mathf.FloorToInt((span-1)/3.6f));int onFace=0;
    for(int f=firstUnitFloor;f<floors&&Units<UnitLimit&&onFace<3;f++)for(int s=0;s<slots&&onFace<3;s++){
     uint h=Mix(faceSeed,(uint)(f*131+s*17+1));if(h%100>=(street?7u:11u))continue;
     float x=(s+.5f)*span/slots+((h>>8)%100/100f-.5f)*.8f;x=Mathf.Clamp(x,.7f,span-.7f);float y=street&&f==1?4.3f:f*Floor+(f==0?.25f:.55f);
     Unit(parts,start+along*x+Vector3.up*y,along,outward,(h>>16)%2==0);Units++;onFace++;
    }
   }
  }
  if(chunks.Count==0)return;
  var old=parent.Find(RootName);if(old)UnityEngine.Object.Destroy(old.gameObject);
  var root=new GameObject(RootName).transform;root.SetParent(parent,false);
  var mats=new Material[subs];
  mats[Glass]=WorldBuilder.Mat("상가 유리",new Color(.17f,.24f,.30f));mats[Glass].SetFloat("_Glossiness",.6f);
  mats[Frame]=WorldBuilder.Mat("상가 창틀",new Color(.36f,.37f,.39f));mats[Casing]=WorldBuilder.Mat("실외기 외함",new Color(.88f,.88f,.85f));mats[Fan]=WorldBuilder.Mat("실외기 팬",new Color(.24f,.25f,.27f));
  mats[Inset]=WorldBuilder.Mat("간판 바탕",new Color(.96f,.95f,.90f));mats[Letter]=WorldBuilder.Mat("간판 글자 자리",new Color(.17f,.17f,.19f));
  for(int c=0;c<SignColours.Length;c++)mats[SignBase+c]=WorldBuilder.Mat("간판틀 "+c,SignColours[c]);
  foreach(var pair in chunks){
   var mesh=new Mesh{name="Facade props "+pair.Key};if(pair.Value.v.Count>65000)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
   mesh.SetVertices(pair.Value.v);mesh.subMeshCount=subs;for(int i=0;i<subs;i++)mesh.SetTriangles(pair.Value.t[i],i);mesh.RecalculateNormals();mesh.RecalculateBounds();
   var go=new GameObject("벽면 소품 묶음 "+pair.Key);go.transform.SetParent(root,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterials=mats;
  }
  ShopFronts=fronts.ToArray();ShopNormals=normals.ToArray();
  Debug.Log("FACADE_PROPS shopFronts="+ShopFaces+" units="+Units+" chunks="+chunks.Count);
 }

 // Ground-floor shop front: dark glass with mullions and a door gap, a sign band above split into one to
 // three coloured panels, each with a pale face and dark lettering bars.
 static void ShopFront(Parts p,Vector3 start,Vector3 along,Vector3 outward,float span,uint seed){
  float inset=.35f,width=span-inset*2;var rot=Quaternion.LookRotation(outward,Vector3.up);
  Vector3 At(float x,float y,float off){return start+along*(inset+x)+Vector3.up*y+outward*off;}
  Box(p,Glass,At(width*.5f,1.45f,.03f),rot,new Vector3(width,2.5f,.04f));
  int bays=Mathf.Max(1,Mathf.RoundToInt(width/2.4f));
  for(int k=0;k<=bays;k++)Box(p,Frame,At(width*k/bays,1.45f,.06f),rot,new Vector3(.08f,2.5f,.07f));
  Box(p,Frame,At(width*.5f,.22f,.06f),rot,new Vector3(width,.12f,.07f));Box(p,Frame,At(width*.5f,2.72f,.06f),rot,new Vector3(width,.08f,.07f));
  int door=(int)(seed%(uint)bays);Box(p,Frame,At(width*(door+.5f)/bays,1.25f,.065f),rot,new Vector3(.05f,2.05f,.07f));
  int panels=width<6?1:width<13?2:3;if(seed%5==0&&panels>1)panels--;
  float gap=.18f,pw=(width-gap*(panels-1))/panels;
  for(int k=0;k<panels;k++){
   uint h=Mix(seed,(uint)(k*977+3));int colour=SignBase+(int)(h%(uint)SignColours.Length);float x=k*(pw+gap)+pw*.5f;
   Box(p,colour,At(x,3.32f,.12f),rot,new Vector3(pw,.95f,.2f));
   Box(p,Inset,At(x,3.32f,.225f),rot,new Vector3(pw-.24f,.62f,.02f));
   // lettering: one or two words of close glyph blocks of slightly different heights, centred on the face
   int words=pw>4.2f?2:1;var counts=new int[words];float glyph=.36f,inner=.06f,wordGap=.42f,total=-wordGap;
   for(int w=0;w<words;w++){counts[w]=2+(int)((h>>(4+w*3))%3u);total+=counts[w]*glyph+(counts[w]-1)*inner+wordGap;}
   float scale=Mathf.Min(1,(pw-.7f)/total);float lx=x-total*scale*.5f;int ink=(h>>12)%3==0?colour:Letter;
   for(int w=0;w<words;w++){for(int g=0;g<counts[w];g++){float gh=.36f+((h>>(g*2+w))%3u)*.04f;Box(p,ink,At(lx+glyph*scale*.5f,3.32f,.24f),rot,new Vector3(glyph*scale,gh,.015f));lx+=(glyph+inner)*scale;}lx+=(wordGap-inner)*scale;}
  }
 }
 // Outdoor unit on a wall bracket: pale casing, a dark round fan on one side, a vent strip on the other.
 static void Unit(Parts p,Vector3 foot,Vector3 along,Vector3 outward,bool fanLeft){
  var rot=Quaternion.LookRotation(outward,Vector3.up);var centre=foot+outward*.36f+Vector3.up*.33f;
  Box(p,Frame,foot+outward*.24f-along*.28f,rot,new Vector3(.04f,.04f,.48f));Box(p,Frame,foot+outward*.24f+along*.28f,rot,new Vector3(.04f,.04f,.48f));
  Box(p,Casing,centre,rot,new Vector3(.82f,.62f,.30f));
  float side=fanLeft?-1:1;Disc(p,Fan,centre+outward*.152f+along*side*.13f,along,outward,.24f,10);
  for(int k=0;k<3;k++)Box(p,Fan,centre+outward*.152f-along*side*.28f+Vector3.up*(-.12f+k*.12f),rot,new Vector3(.18f,.035f,.01f));
 }

 static uint Mix(uint a,uint b){uint x=a^(b*2654435761u);x^=x>>15;x*=2246822519u;x^=x>>13;return x;}
 static Parts Chunk(Dictionary<Vector2Int,Parts> chunks,Vector3 p,int subs){var k=new Vector2Int(Mathf.FloorToInt(p.x/Cell),Mathf.FloorToInt(p.z/Cell));if(!chunks.TryGetValue(k,out var c))chunks[k]=c=new Parts(subs);return c;}
 static void Box(Parts c,int sub,Vector3 centre,Quaternion rot,Vector3 size){
  var h=size*.5f;var faces=new[]{(Vector3.right,Vector3.up,Vector3.forward),(Vector3.left,Vector3.up,Vector3.back),(Vector3.up,Vector3.forward,Vector3.right),(Vector3.down,Vector3.back,Vector3.right),(Vector3.forward,Vector3.up,Vector3.left),(Vector3.back,Vector3.up,Vector3.right)};
  foreach(var f in faces){var n=f.Item1;var u=f.Item2;var r=f.Item3;int s=c.v.Count;
   Vector3 P(float a,float b){return centre+rot*(Vector3.Scale(n,h)+Vector3.Scale(u,h)*a+Vector3.Scale(r,h)*b);}
   c.v.Add(P(-1,-1));c.v.Add(P(1,-1));c.v.Add(P(1,1));c.v.Add(P(-1,1));
   bool front=Vector3.Dot(Vector3.Cross(c.v[s+1]-c.v[s],c.v[s+2]-c.v[s]),rot*n)>0;
   if(front)c.t[sub].AddRange(new[]{s,s+1,s+2,s,s+2,s+3});else c.t[sub].AddRange(new[]{s,s+2,s+1,s,s+3,s+2});
  }
 }
 static void Disc(Parts c,int sub,Vector3 centre,Vector3 right,Vector3 normal,float r,int sides){
  int s=c.v.Count;c.v.Add(centre);for(int i=0;i<sides;i++){float a=i*Mathf.PI*2/sides;c.v.Add(centre+(right*Mathf.Cos(a)+Vector3.up*Mathf.Sin(a))*r);}
  bool front=Vector3.Dot(Vector3.Cross(c.v[s+1]-centre,c.v[s+2]-centre),normal)>0;
  for(int i=0;i<sides;i++){int a=s+1+i,b=s+1+(i+1)%sides;if(front)c.t[sub].AddRange(new[]{s,a,b});else c.t[sub].AddRange(new[]{s,b,a});}
 }
}

// -facadePropsShot: counts shop fronts and units and saves street-level and raised views (artifacts/facade-props).
public class FacadePropsProbe : MonoBehaviour {
 static bool Has(string a){return Array.IndexOf(Environment.GetCommandLineArgs(),a)>=0;}
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Attach(){if(Has("-facadePropsShot"))new GameObject("Facade props probe").AddComponent<FacadePropsProbe>();}
 Camera cam;string folder;
 IEnumerator Start(){
  DriveSession s=null;float wait=0;var report=new StringBuilder();
  while((s==null||s.world==null||s.world.map==null)&&wait<40){s=FindObjectOfType<DriveSession>();wait+=Time.unscaledDeltaTime;yield return null;}
  while(s!=null&&!s.business&&wait<60){wait+=Time.unscaledDeltaTime;yield return null;}
  yield return new WaitForSecondsRealtime(2f);
  folder=Path.GetFullPath(Path.Combine("artifacts","facade-props"));Directory.CreateDirectory(folder);
  bool ok=s!=null&&FacadeProps.ShopFaces>30&&FacadeProps.Units>100&&s.world.transform.Find(FacadeProps.RootName);
  report.AppendLine("shopFronts="+FacadeProps.ShopFaces+" units="+FacadeProps.Units);
  if(s!=null&&SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null&&FacadeProps.ShopFronts.Length>0){
   if(s.drivingCamera)s.drivingCamera.enabled=false;cam=new GameObject("Facade capture").AddComponent<Camera>();cam.fieldOfView=62;cam.nearClipPlane=.08f;cam.farClipPlane=700;cam.enabled=false;Time.timeScale=0;
   var all=FacadeProps.ShopFronts;int best=0,bestCount=-1;for(int i=0;i<all.Length;i++){int n=0;foreach(var q in all)if((q-all[i]).sqrMagnitude<45*45)n++;if(n>bestCount){bestCount=n;best=i;}}
   var p0=all[best];var nrm=FacadeProps.ShopNormals[best];var along=TrafficSystem.Right(nrm);
   report.AppendLine("view shop="+p0.ToString("F0")+" neighbours="+bestCount);
   yield return Shot("street",p0+nrm*13+along*5+Vector3.up*1.6f,p0-along*8+Vector3.up*3.2f);
   yield return Shot("front",p0+nrm*7+Vector3.up*2.2f,p0+Vector3.up*2.4f);
   yield return Shot("raised",p0+nrm*26+along*20+Vector3.up*16,p0+Vector3.up*3);
  }
  report.AppendLine("success="+ok);File.WriteAllText(Path.Combine(folder,"facade-props.txt"),report.ToString());
  Debug.Log("FACADE_PROPS_"+(ok?"OK":"FAILED")+"\n"+report);Application.Quit(ok?0:1);
 }
 IEnumerator Shot(string name,Vector3 from,Vector3 at){
  cam.transform.SetPositionAndRotation(from,Quaternion.LookRotation(at-from));
  yield return new WaitForEndOfFrame();
  var rt=new RenderTexture(1600,900,24){antiAliasing=4};var prev=RenderTexture.active;cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
  var tex=new Texture2D(1600,900,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();
  File.WriteAllBytes(Path.Combine(folder,"facade-"+name+".png"),tex.EncodeToPNG());
  cam.targetTexture=null;RenderTexture.active=prev;Destroy(tex);rt.Release();Destroy(rt);
 }
}
