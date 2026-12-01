using UnityEngine;

// Only catalog-validated fictional bays; never infer real-world permission.
public sealed partial class StopOccupancySystem : MonoBehaviour {
 public DriveSession session;StopOccupancyPolicy policy=new StopOccupancyPolicy();GameObject car;
 int sequence,observedDay;double nextAt=60,lastElapsed=-1;string attemptedTrip="",observedCampaign;MapStop stop;
 public bool IsOccupied(string stopId){var s=policy.Capture();return (policy.Blocking||s.alternativeReturning)&&s.stopId==stopId;}
 public bool IsOccupied(int index){if(session.simulationMatch&&session.simulationMatch.PassengerWorld)return session.simulationMatch.PassengerWorld.IsOccupied(index);var e=session.jobs.Catalog.Entry(index);return e!=null&&IsOccupied(e.StopId);}
 public bool AffectsActive {get{var j=session.jobs;return j.Active&&j.current!=null&&(IsOccupied(j.trip.State==TripState.ToPickup?j.current.pickup:j.PassengerViaPending?j.PassengerViaStop:j.current.drop)||AlternativeMatchesActive());}}
 public string Status {get{if(session.simulationMatch&&session.simulationMatch.PassengerWorld)return session.simulationMatch.PassengerWorld.Status(session);var s=policy.Capture();if(!AffectsActive)return "";if(s.alternativeAccepted&&!s.alternativeReturning)return s.alternativePickup?"게임 전용 대체 승차 지점 · 승객 이동 "+Mathf.FloorToInt(s.walkedMetres)+"/"+Mathf.CeilToInt(s.walkingMetres)+"m":"게임 전용 대체 하차 지점 · 승객은 차 안에 있습니다";return "승하차 공간 일시 점유 · "+(s.remaining>0?Mathf.CeilToInt(s.remaining)+"초 후 이동":"차량이 앞쪽으로 이동 중")+"\n"+(CanOfferAlternative?"검증된 게임 전용 대체 지점 선택 가능":"원래 위치 대기")+" · 기한 보호1회";}}
 public bool Resolve(bool useAlternative){if(!AffectsActive||session.paused||session.taxi.body.velocity.magnitude>.1f)return false;if(useAlternative)return !session.simulationMatch&&AcceptAlternative();Protect();session.jobs.message=Status;return true;}
 bool Visible(Vector3 p){foreach(var camera in Camera.allCameras){if(!camera.enabled)continue;var v=camera.WorldToViewportPoint(p+Vector3.up);if(v.z>0&&v.z<camera.farClipPlane&&v.x>-.05f&&v.x<1.05f&&v.y>-.05f&&v.y<1.05f)return true;}return false;}
 bool Clear(Vector3 p,bool newSpawn=false){
  var j=session.jobs;if(Vector3.Distance(p,session.taxi.transform.position)<(newSpawn?7:4.8f))return false;
  foreach(var c in session.traffic.cars)if(c&&c.Visible&&Vector3.Distance(p,c.transform.position)<7)return false;
  if(j.people!=null)foreach(var person in j.people)if(person&&person.activeInHierarchy&&Vector3.Distance(p,person.transform.position)<2)return false;
  foreach(var collider in Physics.OverlapBox(p+Vector3.up*.9f,new Vector3(1.05f,.55f,2.5f),Quaternion.LookRotation(stop.Direction),~0,QueryTriggerInteraction.Ignore))if(collider&&!(car&&collider.transform.IsChildOf(car.transform))&&collider.bounds.max.y>p.y+.5f)return false;
  return true;
 }
 // Emergency passengers are never held up: no event on their ride, and the emergency-room bay itself stays clear.
 bool Spawn(int index){
  if(index==session.jobs.HospitalStop)return false;
  var entry=session.jobs.Catalog.Entry(index);if(entry==null||!session.jobs.Catalog.IsAdditional(index)||entry.EvidenceStatus!="game-only-field-unverified")return false;
  var s=entry.Stop;if(Vector3.Distance(s.Kerb,session.taxi.transform.position)<100||Visible(s.Kerb))return false;
  stop=s;if(!Clear(s.Kerb,true)||!Clear(s.Kerb+s.Direction*7,true))return false;
  if(policy.AlternativeActive||!policy.Begin("occupancy:"+session.law.ids.campaign+":"+(++sequence),entry.StopId))return false;
  MakeCar();Protect();session.jobs.RefreshWaitingPassengers();session.business.SaveCheckpoint();return true;
 }
 void MakeCar(){if(car||stop==null)return;car=GameObject.CreatePrimitive(PrimitiveType.Cube);car.name="일시 정차 차량 · "+policy.Capture().eventId;car.transform.SetPositionAndRotation(stop.Kerb+stop.Direction*policy.Capture().exitMetres+Vector3.up*.8f,Quaternion.LookRotation(stop.Direction));car.transform.localScale=new Vector3(1.8f,1.35f,4.3f);car.GetComponent<Renderer>().sharedMaterial=WorldBuilder.Mat("Occupancy car",new Color(.32f,.39f,.46f));var cabin=GameObject.CreatePrimitive(PrimitiveType.Cube);cabin.transform.SetParent(car.transform,false);cabin.transform.localPosition=new Vector3(0,.5f,-.08f);cabin.transform.localScale=new Vector3(.8f,.4f,.5f);cabin.GetComponent<Renderer>().sharedMaterial=WorldBuilder.Mat("Occupancy windows",new Color(.08f,.15f,.2f));if(Application.isPlaying)Destroy(cabin.GetComponent<Collider>());else DestroyImmediate(cabin.GetComponent<Collider>());}
 void Protect(){if(!AffectsActive)return;float extra=policy.Protection();if(extra<=0)return;if(session.jobs.trip.ExtendForSystemDelay(extra)){policy.Protected(session.law.tripId);if(session.jobs.trip.State==TripState.OnTrip){session.jobs.current.seconds+=extra;session.requests.ExemptSystemRoute("승하차 공간 점유 "+policy.Capture().eventId);}session.jobs.message=Status;session.business.SaveCheckpoint();}}
 void Update(){
  if(session&&session.simulationMatch)return;
  if(!session||!session.business||!session.business.enabledCampaign||!session.business.ledger.Operating||session.business.preparing||session.paused||session.PracticeBusy||PracticeSession.Enabled)return;
  double now=session.business.ledger.Elapsed;
  int day=session.business.ledger.Day;
  string campaign=session.law.ids.campaign;
  if(observedDay!=0&&observedDay!=day||observedCampaign!=null&&observedCampaign!=campaign||lastElapsed>=0&&now<lastElapsed){
   if(car){if(Application.isPlaying)Destroy(car);else DestroyImmediate(car);car=null;}
   policy=new StopOccupancyPolicy();stop=null;attemptedTrip="";nextAt=60;lastElapsed=now;
  }
  observedDay=day;observedCampaign=campaign;
  float delta=lastElapsed<0?0:(float)System.Math.Max(0,now-lastElapsed);lastElapsed=now;
  AdvanceAlternativeRuntime(delta);
  if(policy.Active){
   if(!car&&stop!=null&&Clear(stop.Kerb+stop.Direction*policy.Capture().exitMetres))MakeCar();
   Protect();var old=policy.Capture();bool clear=car&&Clear(stop.Kerb+stop.Direction*Mathf.Min(7,old.exitMetres+1));policy.Advance(delta,clear);
   var state=policy.Capture();if(car)car.transform.position=stop.Kerb+stop.Direction*state.exitMetres+Vector3.up*.8f;
   if(car&&!policy.Blocking&&!Visible(car.transform.position)&&Vector3.Distance(car.transform.position,session.taxi.transform.position)>50){Destroy(car);car=null;policy.Removed();nextAt=now+120;session.business.SaveCheckpoint();}
   return;
  }
  var j=session.jobs;if(j.Active&&j.current!=null){string key=session.law.tripId+":"+j.trip.State;if(key!=attemptedTrip){attemptedTrip=key;if(string.IsNullOrEmpty(j.current.scenarioId)&&j.current.variety!=CallBoardRules.Emergency&&DrunkRideState.Hash(j.current.candidateSeed+":occupancy")%100<35)Spawn(j.trip.State==TripState.ToPickup?j.current.pickup:j.current.drop);}}
  else if(now>=nextAt){nextAt=now+120;var entries=j.Catalog.Entries;for(int n=0;n<entries.Count;n++){int index=(n+sequence)%entries.Count;if(Spawn(index))break;}}
 }
 // Presentation lives in ServiceLawZones' sliding TIP, not a floating modal.
 public StopOccupancySnapshot Capture(){ReconcileAlternativeTrip();var s=policy.Capture();s.sequence=sequence;s.day=observedDay;s.campaign=observedCampaign;s.nextAt=nextAt;s.attemptedTrip=attemptedTrip;return s;}
 public void Restore(StopOccupancySnapshot s){observedCampaign=s!=null&&!string.IsNullOrEmpty(s.campaign)?s.campaign:session.law.ids.campaign;observedDay=s!=null&&s.day>0?s.day:session.business.ledger.Day;lastElapsed=session.business.ledger.Elapsed;policy=StopOccupancyPolicy.Restore(s);if(car){Destroy(car);car=null;}if(s==null||s.version==0)return;sequence=s.sequence;nextAt=s.nextAt;attemptedTrip=s.attemptedTrip;stop=null;if(policy.Active){int i=session.jobs.Catalog.IndexOf(s.stopId);if(!session.jobs.Catalog.IsAdditional(i))throw new System.ArgumentException("Saved occupancy bay unavailable");stop=session.jobs.stops[i];} RestoreAlternative(); }
 void OnDestroy(){if(car){if(Application.isPlaying)Destroy(car);else DestroyImmediate(car);}}
}
