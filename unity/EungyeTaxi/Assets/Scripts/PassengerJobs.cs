using UnityEngine;
[System.Serializable] public class JobOffer {public string scenarioId="",pickupStopId,dropStopId,mapRevision,catalogRevision,stopEvidence,candidateSeed,storyId;public int reunionKind,studentBoardMinute;public double reunionBoardTime,quietThanksAt;public bool studentRadioOff;public float pickupSeconds;public int zoneIndex=-1;public int pickup,drop,fare,requiredScore;public float seconds,distance,waitSeconds;public int timingPolicyVersion,urgency;public float safeRouteSeconds;public int variety;public int mission,missionBonus,missionGreenRun,missionGreenBest;public float missionDriveSeconds;public float meterMetres,meterSlowSeconds;public bool missionVoid;}
[System.Serializable] public sealed class PassengerJobsSnapshot {
 // 2026-11-24 chained dispatch: the call reserved near the drop-off (absent in older saves).
 public JobOffer chained;public bool hasChained;
 public int activityVersion;public bool situationPresent,errandPresent;public PassengerSituationState situation;public PassengerErrandState errand;
 public int choiceEffectsVersion;public bool choiceEffectsPresent,choiceEffectsLegacyTransport;public ChoiceEffectLedger choiceEffects;public double choiceEffectsElapsed;public string choiceEffectsTrip,choiceEffectsOwner;
 public int behaviorVersion;public bool behaviorPresent;public PassengerBehaviorState behavior;
 public JobOffer current;public JobOffer[] offers;public FareTripSnapshot trip;public string offerId,message,careStatus;public DrunkRideState drunk;
 public PassengerReward reward;public PassengerRequestUISnapshot request;public DrivingMannersSnapshot manners;
 public int startSatisfaction,startDeficit,cleanBonus,passengerVia,completed,failed,balance,boardingCollisionEvents,boardingRedEvents,generation;public float referenceSeconds,boardingDistance,resultSeconds;public bool changeApplied,deadlineNotice;public float[] cooldown;
 public string[] stopIds;public MapStop[] stops;public int previousPickup=-1,previousDrop=-1;
 public bool presenceCaptured,hasCurrent,hasDrunk,hasReward,hasChoice,hasServiceZones;public bool[] offerPresent;
 public ScenarioChoiceSnapshot choice;public ServiceLawZonesSnapshot serviceZones;
 public int initialFare,settlementPolicyVersion;public bool drivingFareCaptured;public int boardingDrivingScore,comfortRecovered;
 public bool waitingCaptured;public bool[] roadsideWaiting;public int waitingGeneration;public float waitingRefreshSeconds;
 public bool navigationCaptured,navFastest;public int navAvoidEdge=-1,navObservedEdge=-1,navPassedObservedEdge=-1;
}
public partial class PassengerJobs : MonoBehaviour {
 public int OfferGeneration {get{return generation;}}
 public int OfferPhase {get{return offerPhase;}}
 public DriveSession session;public readonly FareTrip trip=new FareTrip(); public JobOffer[] offers=new JobOffer[3];public JobOffer current;
 public int balance,completed,failed;public string message="1·2·3으로 호출 선택 / 길가 손님 옆에 정차 후 F";
 public RoadNavigation nav;public MapStop[] stops;public GameObject[] people;public float[] cooldown;GameObject marker;float resultUntil,nextOfferRetry;int generation;int offerPhase=-1;bool deadlineNotice,passengerChangeApplied;int passengerVia=-1;public int PassengerViaStop {get{return passengerVia;}}public bool PassengerViaPending {get{return passengerVia>=0;}}public string OfferId {get;private set;}
 bool[] roadsideWaiting;string waitingSeed="";int waitingGeneration;double nextWaitingRefresh;
 string seedCampaign;int seedDay=int.MinValue;string seedCache;
 string WaitingSeed {get{string campaign=session.law?session.law.ids.campaign:"initial";int day=session.business==null?1:session.business.ledger.Day;if(seedCache==null||day!=seedDay||!ReferenceEquals(campaign,seedCampaign)&&campaign!=seedCampaign){seedCampaign=campaign;seedDay=day;seedCache=campaign+":"+day;}return seedCache;}}
 // Test feedback 2026-11-24: the snack and coffee pockets are for the shop only. No passenger waits,
 // boards or gets off there, so buying and passenger stops never share a bay.
 bool[] shopOnly;PassengerStopCatalog shopOnlyCatalog;
 public bool ShopOnly(int index){
  if(!session||!session.services||session.business==null||session.business.ledger==null||Catalog==null)return false;
  if(!ReferenceEquals(shopOnlyCatalog,Catalog)||shopOnly==null||shopOnly.Length!=stops.Length){shopOnlyCatalog=Catalog;shopOnly=new bool[stops.Length];foreach(var shop in session.services.RefreshmentShops)if(shop.StopIndex>=0&&shop.StopIndex<shopOnly.Length)shopOnly[shop.StopIndex]=true;}
  return index>=0&&index<shopOnly.Length&&shopOnly[index];
 }
 public bool HasWaitingPassenger(int index){
  if(index<0||index>=stops.Length||!PickupClaimAvailable(index)||AccidentController.PersonHeld(session,AccidentController.WaitingId(index)))return false;
  if(current!=null&&trip.State==TripState.ToPickup&&current.pickup==index)return true;
  if(ShopOnly(index)||StopOccupied(index))return false;
  if(current!=null&&trip.State==TripState.OnTrip&&current.pickup==index||Time.time<cooldown[index])return false;
  if(trip.State==TripState.Idle)foreach(var o in offers)if(o!=null&&o.pickup==index)return true;
  if(session.simulationMatch)return session.simulationMatch.SharedCalls!=null&&session.simulationMatch.SharedCalls.RoadsideAt(index)!=null;
  return roadsideWaiting!=null&&index<roadsideWaiting.Length&&roadsideWaiting[index];
 }
 public void RefreshWaitingPassengers(){
  if(session.business==null||!session.law)return;
  if(roadsideWaiting==null||roadsideWaiting.Length!=stops.Length)System.Array.Resize(ref roadsideWaiting,stops.Length);
  string seed=WaitingSeed;double now=session.business.ledger.Elapsed;bool reset=seed!=waitingSeed;
  if(reset||now>=nextWaitingRefresh){if(reset){waitingSeed=seed;waitingGeneration=0;}else waitingGeneration++;nextWaitingRefresh=now+PassengerWaitingPolicy.RefreshSeconds;
   for(int i=0;i<stops.Length;i++)if(reset||Vector3.SqrMagnitude(stops[i].Passenger-session.taxi.transform.position)>90*90)roadsideWaiting[i]=RoadsideOverride(i)??PassengerWaitingPolicy.Present(waitingSeed,waitingGeneration,runtimeStopIds[i]);
  }
  var occupancy=session.GetComponent<StopOccupancySystem>();for(int i=0;i<people.Length;i++)if(people[i])people[i].SetActive(!session.IsSimulationBot&&(occupancy&&occupancy.IsWalkingPassenger(i)||HasWaitingPassenger(i)));
 }
 public int SettlementPolicyVersion {get;private set;} public int InitialFare {get;private set;} public bool DrivingFareCaptured {get;private set;} public int BoardingDrivingScore {get;private set;} public int ComfortRecovered {get;private set;}
 public PassengerReward RequestReward {get;private set;}
 public string FareAgreementText(int original,bool boardingPreview=false){int score=boardingPreview?session.law.ledger.TotalScore:BoardingDrivingScore;if(!boardingPreview&&!DrivingFareCaptured)return "기존 약정 "+original.ToString("N0")+"원";int adjusted=PassengerReward.AdjustedFare(original,score);return "원약정 "+original.ToString("N0")+"원 · 운전 점수 "+score+" 보정 "+(adjusted-original).ToString("+0;-0;0")+"원 → "+adjusted.ToString("N0")+"원"+(boardingPreview?" (승차 시 확정)":" (승차 점수 고정)");}
 public int RecoverComfort(int mannerGain){if(trip.State!=TripState.OnTrip||trip.ArrivalLocked)return 0;int gain=PassengerScoreView.ComfortGain(mannerGain,ScoreView.value,current.requiredScore,ComfortRecovered);ComfortRecovered+=gain;return gain;}
 public bool HasPassengerScore {get{return current!=null&&(trip.State==TripState.OnTrip||((trip.State==TripState.Complete||trip.State==TripState.Failed)&&trip.ArrivalLocked&&RequestReward!=null));}}
 public int InteractionSatisfactionDelta {get{return (session.requests?session.requests.TotalSatisfactionDelta:0)+(Behavior==null?0:Behavior.TraitSatisfactionDelta)+(session.business?session.business.StorySatisfaction:0)+(ChoiceEffectsActive?choiceEffects.SatisfactionDelta:Behavior==null?0:Behavior.SatisfactionDelta);}}
 public PassengerScoreView ScoreView {get{return RequestReward!=null&&trip.ArrivalLocked?PassengerScoreView.Settled(RequestReward):PassengerScoreView.Live(StartSatisfaction,CleanBonus,current==null?0:current.requiredScore,session.manners.ledger.Score,InteractionSatisfactionDelta,ComfortRecovered);}}
 public int Cleanliness {get{return session.business.ledger.Care.Cleanliness;}}
 public bool NeedsWash {get{return session.business.ledger.Care.NeedsWash;}}
 public bool AcceptanceLocked {get{return session.business.ledger.Care.AcceptanceLocked;}}
 public string CareStatus {get;private set;}
 public string VisibleCareDialogue {get{if(trip.State==TripState.OnTrip&&DrunkRide!=null){if(DrunkRide.Waiting)return CareStatus??"";return DrunkRide.VisibleDialogue((Behavior!=null&&Behavior.Quiet)||(session.requests&&session.requests.SuppressFollowupDialogue));}return trip.State==TripState.Idle&&resultUntil>Time.time&&NeedsWash?CareStatus??"":"";}}
 public DrunkRideState DrunkRide {get;private set;}
 public PassengerBehaviorState Behavior {get;private set;}
 public PassengerType? ForcedPassengerType;
 public string BehaviorSummary {get{return Behavior==null?"":Behavior.TypeLabel+" · "+Behavior.VariantLabel+" · "+(Behavior.RequestedControl!=PassengerBehaviorState.CabinWish.None?(Behavior.CabinWishMet?"차내 요청 완료 · 만족도 +"+Behavior.TraitSatisfactionDelta:"차내 요청 미완료"):Behavior.CompletionReaction)+" · "+Behavior.TraitStatus;}}
 public bool BehaviorChoicesOpen {get{return Behavior!=null&&Behavior.HasChoice&&(trip.State==TripState.ToPickup||trip.State==TripState.OnTrip&&!trip.ArrivalLocked&&nav.remaining/Mathf.Max(1,boardingDistance)>.15f);}}
 public bool BehaviorAsleep {get{return Behavior!=null&&Behavior.Sleeping&&!Behavior.Arrived;}}
 public DrunkRideCase ForcedRideCase=DrunkRideCase.Random;
 public int StartSatisfaction {get;private set;}public int StartDeficit {get;private set;}public int CleanBonus {get;private set;}
 public float ReferenceSeconds {get;private set;}
 int boardingCollisionEvents,boardingRedEvents;float boardingDistance;
 int previousPickup=-1,previousDrop=-1;
 readonly System.Collections.Generic.List<string> runtimeStopIds=new System.Collections.Generic.List<string>();
 public PassengerStopCatalog Catalog {get;private set;}
 public bool PickupClaimAvailable(int index){return !session||!session.simulationMatch||session.simulationMatch.Ledger.Available(index,session.SimulationDriver);}
 public bool StopOccupied(int index){if(session&&session.simulationMatch&&session.simulationMatch.PassengerWorld)return session.simulationMatch.PassengerWorld.IsOccupied(index);var occupancy=session?session.GetComponent<StopOccupancySystem>():null;return occupancy&&Catalog!=null&&index>=0&&index<stops.Length&&occupancy.IsOccupied(index);}
 public string DemandHint(JobOffer offer){if(session.simulationMatch)return "PVP "+PvpPassengerPolicy.RegionLabel(offer.pickup)+" · 상대 수요 "+PvpPassengerPolicy.Weight(offer.pickup,session.simulationMatch.Elapsed,PvpSimulationMode.DurationSeconds)+"배 (할증 없음)";string region=PassengerDemandPolicy.Region(offer.pickupStopId);return "게임 "+PassengerDemandPolicy.Label(region)+" · 상대 수요 "+PassengerDemandPolicy.Weight(region,session.business.ledger.Elapsed)+"배";}
 public string TimeComparison(JobOffer offer){float pickup=PickupDistance(offer.pickup);if(float.IsInfinity(pickup)||float.IsNaN(pickup))return "현재 위치에서 픽업 경로 없음";float a=pickup/4,b=(offer.timingPolicyVersion>=1?offer.safeRouteSeconds:offer.distance/8)+offer.waitSeconds;return "픽업 "+pickup.ToString("0")+"m / 약 "+RoadNavigation.FormatEta(a)+" · 탑승 "+offer.distance.ToString("0")+"m / 약 "+RoadNavigation.FormatEta(b)+"\n총 예상 "+RoadNavigation.FormatEta(a+b)+" · "+(offer.timingPolicyVersion>=1?"시간 성향 "+OneDayOfferPolicy.UrgencyLabel(offer.urgency):"기존 약정")+" (신호·교통에 따라 변동, 운임은 순이익 아님)"+(session.business.SimulationSession?"\n"+PvpConditionHUD.ForecastText(session.business.ledger.Driver,a+b):"");}
 void Stamp(JobOffer offer){if(string.IsNullOrEmpty(offer.candidateSeed))offer.candidateSeed=(session.law?session.law.ids.campaign:"initial")+":"+(session.business==null?1:session.business.ledger.Day)+":"+generation+":"+offer.pickup+":"+offer.drop+":"+offer.scenarioId;var p=Catalog.Entry(offer.pickup);var d=Catalog.Entry(offer.drop);offer.pickupStopId=p==null?runtimeStopIds[offer.pickup]:p.StopId;offer.dropStopId=d==null?runtimeStopIds[offer.drop]:d.StopId;offer.mapRevision=session.world.map.editorRevision;offer.catalogRevision=Catalog.Revision;offer.stopEvidence=(p==null?"saved-active-stop":p.EvidenceStatus)+" / "+(d==null?"saved-active-stop":d.EvidenceStatus);}
 System.Collections.Generic.Dictionary<int,float> generationPickupDistances;
 int[] generationPreviousPickups;
 float PickupDistance(int pickup){float distance;if(generationPickupDistances!=null&&generationPickupDistances.TryGetValue(pickup,out distance))return distance;distance=nav.DistanceFromVehicle(stops[pickup]);if(generationPickupDistances!=null)generationPickupDistances[pickup]=distance;return distance;}
 int PickupCell(int pickup){return OneDayOfferPolicy.PickupCell(stops[pickup].x,stops[pickup].z,session.world.map.width,session.world.map.depth);}
 static bool Finite(float value){return !float.IsInfinity(value)&&!float.IsNaN(value);}
 public JobOffer[] OrdinaryCandidates(){
  var result=new System.Collections.Generic.List<JobOffer>();
  if(session.business==null||session.business.ledger==null||session.services==null||Catalog==null||nav.hd==null)return result.ToArray();
  var cells=new System.Collections.Generic.List<int>[9];for(int c=0;c<cells.Length;c++)cells[c]=new System.Collections.Generic.List<int>();
  var distances=new float[stops.Length];
  for(int i=0;i<stops.Length;i++)distances[i]=PickupDistance(i);
  for(int i=0;i<stops.Length;i++){
   if(!PickupAvailable(i,distances[i]))continue;
   int opposite=Catalog.OppositeIndex(i);
   if(opposite>=0&&PickupAvailable(opposite,distances[opposite])&&
      (distances[opposite]<distances[i]||distances[opposite]==distances[i]&&opposite<i))continue;
   cells[PickupCell(i)].Add(i);
  }
  foreach(var cell in cells)cell.Sort((a,b)=>{int rank=distances[a].CompareTo(distances[b]);return rank!=0?rank:a.CompareTo(b);});
  var pickups=new System.Collections.Generic.List<int>();
  // One pickup per occupied map cell before adding a second. Rotate within each
  // cell too, so the closest stops cannot monopolize successive generations.
  for(int round=0;round<stops.Length&&pickups.Count<OneDayOfferPolicy.OrdinaryPickupLimit;round++){
   bool added=false;for(int offset=0;offset<9&&pickups.Count<OneDayOfferPolicy.OrdinaryPickupLimit;offset++){
    var cell=cells[(generation+offset)%9];if(round>=cell.Count)continue;
    pickups.Add(cell[(generation+round)%cell.Count]);added=true;
   }if(!added)break;
  }
  foreach(int p in pickups)for(int step=0;step<4;step++){
   int d=(p+3+generation*5+step*7)%stops.Length;
   while(d==p||d==Catalog.OppositeIndex(p)||ShopOnly(d))d=(d+1)%stops.Length;
   d=PreferredDrop(p,d);
   var o=OrdinaryOffer(p,d,distances[p]);if(o!=null)result.Add(o);
  }return result.ToArray();
 }
 JobOffer OrdinaryOffer(int pickup,int drop,float pickupDistance){
  var offer=Make(pickup,drop);
  if(offer==null||!Finite(offer.distance))return null;
  float expected=pickupDistance/4+offer.distance/8+offer.waitSeconds;
  var business=session.business;
  if(business.ledger.Account!=null){
   float fuel=business.ledger.Account.FuelRequired(expected,pickupDistance+offer.distance);
   if(fuel>business.ledger.Account.Fuel)return null;
  }
  offer.pickupSeconds=OneDayOfferPolicy.PickupSeconds(pickupDistance);
  return offer;
 }
 bool FirstHomeDispatchPending {get{return session.services&&session.services.HasHomeBase&&session.business.StoryEnabled&&session.business.ledger.Day==1
  &&!session.business.Story.firstDispatchAccepted&&!session.business.Story.FoundNotebook&&completed==0&&failed==0&&current==null&&!Active;}}
 JobOffer NearestHomeOffer(){
  if(nav.hd==null||!HomeGarage.Available(session.world.map))return null;
  var exit=HomeGarage.ExitRoad(session.world.map);
  float at=exit.laneAt;int lane=exit.laneEdge;
  var search=nav.hd.SearchDistances(lane,at);
  var distances=new float[stops.Length];
  var pickups=new System.Collections.Generic.List<int>();
  for(int i=0;i<stops.Length;i++){
   if(!PickupAvailable(i,PickupDistance(i)))continue;
   var stop=stops[i];
   if(stop.laneEdge!=lane||Mathf.Abs(at-stop.laneAt)>=.25f){
    var route=search.RouteTo(stop.laneEdge,stop.laneAt);if(route==null)continue;
    distances[i]=route.path.length;
   }
   pickups.Add(i);
  }
  pickups.Sort((a,b)=>{int order=distances[a].CompareTo(distances[b]);return order!=0?order:a.CompareTo(b);});
  foreach(int pickup in pickups)for(int offset=0;offset<stops.Length;offset++){
   int drop=(pickup+3+offset)%stops.Length;
   if(drop==pickup||drop==Catalog.OppositeIndex(pickup)||StopOccupied(drop)||ShopOnly(drop))continue;
   var offer=OrdinaryOffer(pickup,PreferredDrop(pickup,drop),PickupDistance(pickup));
   if(offer==null)continue;
   // Use the normal relaxed deadline while the driver learns the first pickup and drop.
   offer.urgency=0;
   offer.seconds=OneDayOfferPolicy.TransportSeconds(offer.safeRouteSeconds,offer.waitSeconds,offer.urgency);
   return offer;
  }
  return null;
 }
 bool PickupAvailable(int index,float distance){return Finite(distance)&&Time.time>=cooldown[index]&&!StopOccupied(index)&&!ShopOnly(index);}
 int PreferredDrop(int pickup,int drop){
  int opposite=Catalog.OppositeIndex(drop);
  if(opposite<0||opposite==pickup||StopOccupied(opposite)||ShopOnly(opposite))return drop;
  float alternate=nav.Distance(stops[pickup],stops[opposite]);
  return Finite(alternate)&&(StopOccupied(drop)||alternate<nav.Distance(stops[pickup],stops[drop]))?opposite:drop;
 }
 bool TryOppositeDrop(){
  int opposite=OppositeDropIndex;
  if(opposite<0||!At(opposite))return false;
  current.drop=opposite;Stamp(current);SetGoal(opposite);
  return true;
 }
 public int OppositeDropIndex {get{
  if(current==null||trip.State!=TripState.OnTrip||trip.ArrivalLocked||PassengerViaPending||
     !string.IsNullOrEmpty(current.scenarioId)||Errand!=null||passengerChangeApplied)return -1;
  int opposite=Catalog.OppositeIndex(current.drop);
  return opposite==current.pickup?-1:opposite;
 }}
 JobOffer SpreadOffer(System.Collections.Generic.List<JobOffer> pool,System.Collections.Generic.List<JobOffer> selected,bool rotate){
  System.Converter<JobOffer,OneDayPickup> point=o=>new OneDayPickup(o.pickup,PickupCell(o.pickup),stops[o.pickup].Kerb.x,stops[o.pickup].Kerb.z);
  int index=OneDayOfferPolicy.SpreadPickup(System.Array.ConvertAll(pool.ToArray(),point),System.Array.ConvertAll(selected.ToArray(),point),generationPreviousPickups,rotate,generation);
  return index<0?null:pool[index];
 }
 void MixOrdinaryOffers(){
  var normal=OrdinaryCandidates();float target=new[]{400f,900f,1600f}[generation%3];
  var ranks=new System.Collections.Generic.Dictionary<JobOffer,float>();foreach(var o in normal)ranks[o]=NormalRank(o,target);
  System.Array.Sort(normal,(a,b)=>{int rank=ranks[a].CompareTo(ranks[b]);return rank!=0?rank:string.CompareOrdinal(a.candidateSeed,b.candidateSeed);});
  var scenarios=new System.Collections.Generic.List<JobOffer>();foreach(var o in offers)if(o!=null&&Finite(o.distance)&&Finite(PickupDistance(o.pickup))&&!StopOccupied(o.pickup)&&Time.time>=cooldown[o.pickup])scenarios.Add(o);
  var selected=new System.Collections.Generic.List<JobOffer>();
  var homeOffer=FirstHomeDispatchPending?NearestHomeOffer():null;
  if(homeOffer!=null)selected.Add(homeOffer);
  lastReunionKind=AvailableReunion;
  if(lastReunionKind!=0){
   var student=ReunionOffer(normal,lastReunionKind);
   if(student!=null)selected.Add(student);
  }
  if(scenarios.Count>0){var scenario=selected.Count==0?scenarios[0]:SpreadOffer(scenarios,selected,false);if(scenario!=null)selected.Add(scenario);}
  var pool=new System.Collections.Generic.List<JobOffer>(normal);pool.AddRange(scenarios);
  while(selected.Count<3){var o=SpreadOffer(pool,selected,selected.Count==0);if(o==null)break;selected.Add(o);}
  // Keep ordinary offers in the familiar first slots, retaining a scenario
  // opportunity without allowing it to duplicate a selected pickup.
  int scenarioSlot=homeOffer==null?0:1;
  if(selected.Count>scenarioSlot+1&&scenarios.Contains(selected[scenarioSlot])){var scenario=selected[scenarioSlot];selected.RemoveAt(scenarioSlot);selected.Add(scenario);}
  for(int i=0;i<offers.Length;i++)offers[i]=i<selected.Count?selected[i]:null;
  if(!ApplyLastCall()){ApplyOfferVariety();ApplyMissions();}
 }
 float NormalRank(JobOffer o,float target){return (float)DemandRank(o,generationDemandPhase)*1000+(PickupDistance(o.pickup)+Mathf.Abs(o.distance-target)*.4f)*.1f+PassengerStopCatalog.RepeatPenalty(o.pickup,o.drop,previousPickup,previousDrop);}
 int PinSavedStop(string id,MapStop saved){int found=runtimeStopIds.IndexOf(id);if(found>=0)return found;if(saved==null)throw new System.ArgumentException("Missing saved stop geometry");var all=new System.Collections.Generic.List<MapStop>(stops);all.Add(saved);stops=all.ToArray();runtimeStopIds.Add(id);System.Array.Resize(ref cooldown,stops.Length);System.Array.Resize(ref people,stops.Length);var person=new GameObject(id+" 진행 중 승객 보존");person.transform.SetParent(transform);person.transform.position=saved.Passenger;WorldBuilder.Box("저장된 승객",Vector3.up*.85f,new Vector3(.48f,1.15f,.3f),WorldBuilder.Mat("Saved passenger",Color.cyan),person.transform,false);people[stops.Length-1]=person;return stops.Length-1;}
 public static void NormalizePresence(PassengerJobsSnapshot s){if(s==null)return;
  if(s.behaviorVersion==0)s.behavior=null;
  else if(s.behaviorVersion!=1)throw new System.ArgumentException("Unknown passenger behavior version");
  else if(!s.behaviorPresent)s.behavior=null;
  else if(s.behavior==null||s.behavior.Version!=1)throw new System.ArgumentException("Missing passenger behavior");
  if(s.behavior!=null){s.behavior.Validate();if(s.trip!=null&&(s.trip.state==TripState.ToPickup&&s.behavior.Boarded||s.trip.state==TripState.OnTrip&&(!s.behavior.Boarded||s.behavior.Arrived!=s.trip.arrivalLocked)))throw new System.ArgumentException("Inconsistent passenger behavior lifecycle");}
  if(!s.presenceCaptured)return;if(!s.hasCurrent)s.current=null;if(!s.hasDrunk)s.drunk=null;if(!s.hasReward)s.reward=null;if(!s.hasChoice)s.choice=null;if(!s.hasServiceZones)s.serviceZones=null;if(s.offers==null||s.offerPresent==null||s.offerPresent.Length!=s.offers.Length)throw new System.ArgumentException("Invalid saved offer presence");for(int i=0;i<s.offers.Length;i++)if(!s.offerPresent[i])s.offers[i]=null;}
 void RestoreScenario(PassengerJobsSnapshot s){if(s.hasServiceZones&&s.serviceZones!=null)GetComponent<ServiceLawZones>().RestoreLive(s.serviceZones);if(s.hasChoice&&s.choice!=null){var choice=GetComponent<ScenarioChoiceSituation>();if(!choice)choice=gameObject.AddComponent<ScenarioChoiceSituation>();choice.session=session;choice.RestoreLive(s.choice);}if(s.navigationCaptured&&Active&&!keepNetworkNavigation){if(s.navAvoidEdge< -1||s.navAvoidEdge>=(nav.hd==null?0:nav.hd.edges.Length))throw new System.ArgumentException("Invalid saved avoided edge");bool changed=nav.AvoidEdge!=s.navAvoidEdge||nav.ObservedEdge!=s.navObservedEdge||nav.PassedObservedEdge!=s.navPassedObservedEdge;nav.AvoidEdge=s.navAvoidEdge;nav.RestoreObservedEdge(s.navObservedEdge,s.navPassedObservedEdge);if(!networkSnapshot||changed)nav.Refresh();}}
 void RemapSavedStops(PassengerJobsSnapshot s){if(s.stopIds==null)return;if(s.cooldown==null||s.cooldown.Length!=s.stopIds.Length||s.stops==null||s.stops.Length!=s.stopIds.Length)throw new System.ArgumentException("Invalid saved catalog");var indices=new int[s.stopIds.Length];for(int i=0;i<indices.Length;i++)indices[i]=runtimeStopIds.IndexOf(s.stopIds[i]);System.Func<int,int> pin=i=>{if(i<0||i>=indices.Length)throw new System.ArgumentException("Invalid saved stop index");if(indices[i]<0)indices[i]=PinSavedStop(s.stopIds[i],s.stops[i]);return indices[i];};if(s.current!=null){s.current.pickup=pin(s.current.pickup);s.current.drop=pin(s.current.drop);}if(s.passengerVia>=0)s.passengerVia=pin(s.passengerVia);if(s.request!=null&&s.request.proposal>=0)s.request.proposal=pin(s.request.proposal);foreach(var o in s.offers??new JobOffer[0])if(o!=null&& !ReferenceEquals(o,s.current)){int p=runtimeStopIds.IndexOf(o.pickupStopId),d=runtimeStopIds.IndexOf(o.dropStopId);o.pickup=p;o.drop=d;}if(s.offers!=null)for(int i=0;i<s.offers.Length;i++)if(s.offers[i]!=null&&(s.offers[i].pickup<0||s.offers[i].drop<0))s.offers[i]=null;var waits=new float[stops.Length];for(int i=0;i<indices.Length;i++)if(indices[i]>=0)waits[indices[i]]=s.cooldown[i];s.cooldown=waits;if(s.waitingCaptured){if(s.roadsideWaiting==null||s.roadsideWaiting.Length!=indices.Length)throw new System.ArgumentException("Invalid saved waiting population");var population=new bool[stops.Length];for(int k=0;k<population.Length;k++)population[k]=PassengerWaitingPolicy.Present(WaitingSeed,s.waitingGeneration,runtimeStopIds[k]);for(int k=0;k<indices.Length;k++)if(indices[k]>=0)population[indices[k]]=s.roadsideWaiting[k];s.roadsideWaiting=population;}s.previousPickup=s.previousPickup>=0&&s.previousPickup<indices.Length?indices[s.previousPickup]:-1;s.previousDrop=s.previousDrop>=0&&s.previousDrop<indices.Length?indices[s.previousDrop]:-1;}
 public string AcceptanceRejection(int index){return index<0||index>=offers.Length?"선택한 호출이 갱신되었습니다":AcceptanceRejection(offers[index]);}
 public string AcceptanceRejection(JobOffer offer){if(offer==null)return "선택한 호출이 갱신되었습니다";if(Active)return "현재 승객 운송을 먼저 마쳐 주세요";string cabinBlock=session.business.CabinCallBlock;if(cabinBlock.Length>0)return cabinBlock;if(Time.time<cooldown[offer.pickup])return "승차지 승객 대기 중 · 다른 호출을 선택하세요";if(!PickupClaimAvailable(offer.pickup))return "상대 택시가 수락한 승객입니다";if(StopOccupied(offer.pickup))return "승차 공간 일시 점유 · 다른 호출 또는 해소 후 선택";if(AcceptanceLocked)return "청결 승차 거부 · 주유소에서 세차 후 다시 수락하세요";if(Time.timeScale==0)return "메뉴를 닫고 수락하세요";if(!session.business.CanAccept)return session.business.ledger.State!=BusinessState.Open?"영업 마감 중 · 신규 수락 불가":"피로 한계 또는 출발 준비 중";if(float.IsInfinity(offer.distance)||float.IsInfinity(PickupBudget(offer)))return "현재 방향에서 픽업 경로가 연결되지 않습니다";return "";}
 public void PrepareForNextCall(){if(trip.State==TripState.Complete||trip.State==TripState.Failed||trip.State==TripState.Idle&&resultUntil>0){if(session&&session.simulationMatch&&current!=null)session.simulationMatch.ReleaseCall(current.pickup,session.SimulationDriver);trip.Clear();OfferId="";resultUntil=0;deadlineNotice=false;}}
 public PassengerJobsSnapshot CaptureLive(){var copy=new float[cooldown.Length];for(int i=0;i<copy.Length;i++)copy[i]=Mathf.Max(0,cooldown[i]-Time.time);var choice=GetComponent<ScenarioChoiceSituation>();var zones=GetComponent<ServiceLawZones>();var choiceState=choice?choice.CaptureLive():null;var snapshot=new PassengerJobsSnapshot{chained=chainedOffer,hasChained=chainedOffer!=null,activityVersion=1,situationPresent=Situation!=null,errandPresent=Errand!=null,situation=Situation==null?null:Situation.Copy(),errand=Errand==null?null:Errand.Copy(),behaviorVersion=1,behaviorPresent=Behavior!=null,behavior=Behavior==null?null:Behavior.Copy(),settlementPolicyVersion=SettlementPolicyVersion,drivingFareCaptured=DrivingFareCaptured,boardingDrivingScore=BoardingDrivingScore,comfortRecovered=ComfortRecovered,initialFare=InitialFare,waitingCaptured=roadsideWaiting!=null&&waitingSeed==WaitingSeed,roadsideWaiting=roadsideWaiting==null?null:(bool[])roadsideWaiting.Clone(),waitingGeneration=waitingGeneration,waitingRefreshSeconds=(float)System.Math.Max(0,nextWaitingRefresh-session.business.ledger.Elapsed),presenceCaptured=true,hasCurrent=current!=null,hasDrunk=DrunkRide!=null,hasReward=RequestReward!=null,hasChoice=choiceState!=null,choice=choiceState,hasServiceZones=zones&&zones.Ready,serviceZones=zones&&zones.Ready?zones.CaptureLive():null,offerPresent=System.Array.ConvertAll(offers,o=>o!=null),navigationCaptured=true,navFastest=nav.PreferFastest,navAvoidEdge=nav.AvoidEdge,navObservedEdge=nav.ObservedEdge,navPassedObservedEdge=nav.PassedObservedEdge,current=current,offers=offers,stopIds=runtimeStopIds.ToArray(),stops=stops,previousPickup=previousPickup,previousDrop=previousDrop,trip=trip.Snapshot(),offerId=OfferId,message=message,careStatus=CareStatus,drunk=DrunkRide==null?null:DrunkRide.Copy(),reward=RequestReward,request=session.requests?session.requests.CaptureLive():null,manners=session.manners.CaptureLive(),startSatisfaction=StartSatisfaction,startDeficit=StartDeficit,cleanBonus=CleanBonus,passengerVia=passengerVia,completed=completed,failed=failed,balance=balance,boardingCollisionEvents=boardingCollisionEvents,boardingRedEvents=boardingRedEvents,generation=generation,referenceSeconds=ReferenceSeconds,boardingDistance=boardingDistance,resultSeconds=resultUntil>0?Mathf.Max(.001f,resultUntil-Time.time):0,changeApplied=passengerChangeApplied,deadlineNotice=deadlineNotice,cooldown=copy};CaptureChoiceEffects(snapshot);return snapshot;}
 bool networkSnapshot,keepNetworkNavigation,networkFreeGuidance;bool networkHasDestination;Vector3 networkDestination;
 public void RestoreNetworkView(PassengerJobsSnapshot s,bool hasDestination,Vector3 destination,bool freeGuidance=false){networkFreeGuidance=freeGuidance;networkSnapshot=!PvpNativePerf.LegacyRouting;networkHasDestination=hasDestination;networkDestination=destination;try{RestoreLive(s);}finally{networkSnapshot=keepNetworkNavigation=networkFreeGuidance=false;}}
 public void RestoreLive(PassengerJobsSnapshot s){chainedOffer=s!=null&&s.hasChained?s.chained:null;if(s!=null){NormalizePresence(s);ValidateSituationSnapshot(s);ValidateChoiceEffectsSnapshot(s);RemapSavedStops(s);}if(s==null||s.trip==null||s.offers==null||(session.business.SimulationSession?s.offers.Length<1||s.offers.Length>8:s.offers.Length!=3)||s.cooldown==null||s.cooldown.Length!=stops.Length||s.completed<0||s.failed<0||s.balance<0)throw new System.ArgumentException("Invalid passenger session");System.Action<JobOffer> validate=o=>{if(o!=null&&(o.pickup<0||o.pickup>=stops.Length||o.drop<0||o.drop>=stops.Length||o.fare<0))throw new System.ArgumentException("Invalid saved stop");};validate(s.current);foreach(var o in s.offers)validate(o);keepNetworkNavigation=networkSnapshot&&networkFreeGuidance&&nav.freeGuidance&&nav.hdRoute!=null&&s.trip.state==trip.State&&(trip.State==TripState.Idle||trip.State==TripState.Complete||trip.State==TripState.Failed)||networkSnapshot&&nav.HasDestination&&networkHasDestination&&(nav.hdRoute!=null||nav.RetainingPreviousRoute)&&(nav.destination-networkDestination).sqrMagnitude<.01f&&s.navigationCaptured&&nav.PreferFastest==s.navFastest&&nav.AvoidEdge==s.navAvoidEdge&&nav.ObservedEdge==s.navObservedEdge&&nav.PassedObservedEdge==s.navPassedObservedEdge&&s.trip.state==trip.State&&s.offerId==OfferId&&((current==null&&s.current==null)||(current!=null&&s.current!=null&&current.pickup==s.current.pickup&&current.drop==s.current.drop&&passengerVia==s.passengerVia));if(networkSnapshot){PvpNativePerf.Count(keepNetworkNavigation?"nav-reused":"nav-rebuilt");if(!keepNetworkNavigation)PvpNativePerf.Count(!nav.HasDestination?"nav-no-destination":nav.hdRoute==null?"nav-no-route":(nav.destination-networkDestination).sqrMagnitude>=.01f?"nav-goal-changed":"nav-state-changed");}trip.Restore(s.trip);if(Active&&s.current==null||trip.State==TripState.OnTrip&&s.drunk==null)throw new System.ArgumentException("Missing active passenger");Behavior=s.behavior==null?null:s.behavior.Copy();RestorePassengerActivities(s);previousPickup=s.previousPickup;previousDrop=s.previousDrop;current=s.current;offers=s.offers;OfferId=s.offerId;message=s.message;CareStatus=s.careStatus;if(s.drunk!=null)s.drunk.Validate();DrunkRide=s.drunk==null?null:s.drunk.Copy();if(trip.State==TripState.OnTrip&&DrunkRide!=null&&DrunkRide.Vomited)session.business.ledger.Care.MarkVomit();RequestReward=s.reward;if(s.boardingDrivingScore<0||s.boardingDrivingScore>100||s.comfortRecovered<0||s.comfortRecovered>ContentTuning.Int("common.comfortCap",4))throw new System.ArgumentException("Invalid saved driving fare/recovery");if(s.settlementPolicyVersion!=0&&s.settlementPolicyVersion!=4)throw new System.ArgumentException("Unsupported saved fare policy");SettlementPolicyVersion=s.settlementPolicyVersion;DrivingFareCaptured=s.drivingFareCaptured;BoardingDrivingScore=s.boardingDrivingScore;ComfortRecovered=s.comfortRecovered;InitialFare=s.initialFare>0?s.initialFare:current==null?0:current.fare;StartSatisfaction=s.startSatisfaction;StartDeficit=s.startDeficit;CleanBonus=s.cleanBonus;ReferenceSeconds=s.referenceSeconds;boardingDistance=s.boardingDistance;boardingCollisionEvents=s.boardingCollisionEvents;boardingRedEvents=s.boardingRedEvents;generation=s.generation;passengerVia=s.passengerVia;passengerChangeApplied=s.changeApplied;completed=s.completed;failed=s.failed;balance=s.balance;deadlineNotice=s.deadlineNotice;resultUntil=s.resultSeconds>0?Time.time+s.resultSeconds:0;for(int i=0;i<cooldown.Length;i++)cooldown[i]=Time.time+s.cooldown[i];if(s.navigationCaptured)nav.PreferFastest=s.navFastest;var restoringZones=GetComponent<ServiceLawZones>();if(restoringZones&&!networkSnapshot)restoringZones.PrepareForRestore();if(Active){if(!keepNetworkNavigation)SetGoal(trip.State==TripState.ToPickup?current.pickup:PassengerViaPending?passengerVia:current.drop);var zones=GetComponent<ServiceLawZones>();if(zones&&!networkSnapshot){if(trip.State==TripState.ToPickup)zones.BeginPickup(current);else if(!trip.ArrivalLocked)zones.BeginTrip(current);}}else{if(!keepNetworkNavigation)nav.Clear();marker.SetActive(false);}if(s.manners!=null)session.manners.RestoreLive(s.manners);if(s.request!=null&&session.requests)session.requests.RestoreLive(s.request);RestoreScenario(s);RestoreChoiceEffects(s);if(s.waitingCaptured){if(s.roadsideWaiting==null||s.roadsideWaiting.Length!=stops.Length||s.waitingGeneration<0||float.IsNaN(s.waitingRefreshSeconds)||s.waitingRefreshSeconds<0||s.waitingRefreshSeconds>PassengerWaitingPolicy.RefreshSeconds)throw new System.ArgumentException("Invalid waiting state");roadsideWaiting=(bool[])s.roadsideWaiting.Clone();waitingSeed=WaitingSeed;waitingGeneration=s.waitingGeneration;nextWaitingRefresh=session.business.ledger.Elapsed+s.waitingRefreshSeconds;}else waitingSeed="";RefreshWaitingPassengers();}
 public bool Active {get{return trip.State==TripState.ToPickup||trip.State==TripState.OnTrip;}}
 public void Initialize(DriveSession owner){foreach(var arg in System.Environment.GetCommandLineArgs())if(arg.EndsWith("Test")&&arg!="-passengerCareTest"&&arg!="-contentTest")ForcedRideCase=DrunkRideCase.Normal;session=owner;Catalog=PassengerStopCatalog.For(session.world.map);stops=Catalog.Stops;runtimeStopIds.Clear();foreach(var entry in Catalog.Entries)runtimeStopIds.Add(entry.StopId);nav=gameObject.AddComponent<RoadNavigation>();nav.Build(session.world.map,session.taxi.transform);cooldown=new float[stops.Length];people=new GameObject[stops.Length];
  var coat=WorldBuilder.Mat("Passenger coat",new Color(.12f,.6f,.72f));var skin=WorldBuilder.Mat("Passenger head",new Color(.86f,.65f,.44f));
  for(int i=0;i<stops.Length;i++){var root=new GameObject(KoreanText.Stop(stops[i].name)+" passenger");root.transform.SetParent(transform);root.transform.position=stops[i].Passenger;people[i]=root;root.SetActive(false);if(session.IsSimulationBot)continue;
   var arrow=new GameObject("승하차 진행 방향");arrow.transform.SetParent(transform);arrow.transform.position=stops[i].Kerb+Vector3.up*.14f;arrow.transform.rotation=Quaternion.LookRotation(stops[i].Direction);
   WorldBuilder.Box("정차 방향",Vector3.zero,new Vector3(.16f,.025f,3),coat,arrow.transform,false);
   foreach(int side in new[]{-1,1}){var tip=WorldBuilder.Box("화살표",new Vector3(side*.38f,0,1.1f),new Vector3(.15f,.025f,1.1f),coat,arrow.transform,false);tip.transform.localRotation=Quaternion.Euler(0,-side*45,0);}

   WorldBuilder.Box("Passenger body",new Vector3(0,.85f,0),new Vector3(.48f,1.15f,.3f),coat,root.transform,false);
   var head=GameObject.CreatePrimitive(PrimitiveType.Sphere);head.transform.SetParent(root.transform,false);head.transform.localPosition=Vector3.up*1.58f;head.transform.localScale=Vector3.one*.35f;head.GetComponent<Renderer>().sharedMaterial=skin;Destroy(head.GetComponent<Collider>());
   var label=new GameObject("Pickup label");label.transform.SetParent(root.transform,false);label.transform.localPosition=Vector3.up*2.3f;var text=label.AddComponent<TextMesh>();text.fontSize=40;text.characterSize=.08f;text.anchor=TextAnchor.MiddleCenter;text.color=Color.cyan;label.AddComponent<FaceCamera>().BindStop(text,stops[i].name,"\nF · 택시 탑승");KoreanText.Apply(text);
  }
  marker=GameObject.CreatePrimitive(PrimitiveType.Cylinder);marker.name="Pickup or destination zone";marker.transform.localScale=new Vector3(3,.03f,9);marker.GetComponent<Renderer>().sharedMaterial=WorldBuilder.Mat("Destination zone",new Color(.2f,.8f,.75f));Destroy(marker.GetComponent<Collider>());marker.SetActive(false);if(session.IsSimulationBot){marker.GetComponent<Renderer>().enabled=false;foreach(var line in GetComponentsInChildren<LineRenderer>())line.enabled=false;}Generate();
 }
 JobOffer Make(int pickup,int drop,PrototypeScenario scenario=null){if(ShopOnly(pickup)||ShopOnly(drop))return null;float distance=nav.Distance(stops[pickup],stops[drop]);var offer=new JobOffer{pickup=pickup,drop=drop,requiredScore=new[]{ContentTuning.Int("common.required.easy",60),ContentTuning.Int("common.required.normal",70),ContentTuning.Int("common.required.hard",85)}[(pickup+drop)%3],distance=distance};var zones=GetComponent<ServiceLawZones>();if(zones){if(scenario!=null){if(!zones.ConfigureScenario(offer,scenario))return null;}else zones.ConfigureOffer(offer);}offer.fare=3000+Mathf.CeilToInt(offer.distance*4/100)*100;Stamp(offer);offer.timingPolicyVersion=1;offer.urgency=OneDayOfferPolicy.Urgency(offer.candidateSeed);var route=scenario==null?nav.hd==null?null:nav.hd.Route(stops[pickup].laneEdge,stops[pickup].laneAt,stops[drop].laneEdge,stops[drop].laneAt):scenario.route;offer.safeRouteSeconds=SafeRouteSeconds(route,offer.distance);offer.seconds=OneDayOfferPolicy.TransportSeconds(offer.safeRouteSeconds,offer.waitSeconds,offer.urgency);return offer;}
 float SafeRouteSeconds(HdRoadGraph.RoutePath route,float fallback){
  if(route==null||nav.hd==null)return fallback/8;float result=0,prior=0;
  for(int k=0;k<route.edges.Count;k++){int edge=route.edges[k];float length=route.ends[k]-prior;prior=route.ends[k];var lane=nav.hd.edges[edge];float cruise=lane.turn!=0||lane.id.StartsWith("join:")?4.5f:8;float seconds=RoadMapRules.TravelSeconds(session.world.map,lane.id,nav.hd.paths[edge].length,cruise);result+=seconds*length/Mathf.Max(.01f,nav.hd.paths[edge].length);}
  return result;
 }
 public void ResetOffers(){generation=0;Generate();}
 public void Generate(){generationDemandPhase=SimulationDemandClock.Phase(session);if(session&&session.simulationMatch&&session.simulationMatch.SharedCalls!=null){session.simulationMatch.SharedCalls.Replenish();offers=session.simulationMatch.SharedCalls.Offers;return;}generationPickupDistances=new System.Collections.Generic.Dictionary<int,float>();var previous=new System.Collections.Generic.List<int>();foreach(var offer in offers)if(offer!=null)previous.Add(offer.pickup);generationPreviousPickups=previous.ToArray();try{BeginHomeReturnRanking();GenerateOffers();}finally{generationPickupDistances=null;generationPreviousPickups=null;homeReturnDistances=null;}}
 void GenerateOffers(){nextOfferRetry=Time.time+DailyConditions.CallRetrySeconds(SimulationDemandClock.Condition(session));if(session.business!=null&&session.business.ledger!=null&&session.business.ledger.OneDay){offerPhase=generationDemandPhase;}if(stops.Length<2)return;var zones=GetComponent<ServiceLawZones>();if(session.business!=null&&session.business.ledger!=null&&session.business.ledger.OneDay&&zones&&zones.Ready){var candidates=new System.Collections.Generic.List<JobOffer>();foreach(var course in zones.scenarios){var offer=Make(course.pickup,course.drop,course);if(offer!=null)candidates.Add(offer);}double elapsed=session.business.ledger.Elapsed;offerPhase=generationDemandPhase;var ranks=new System.Collections.Generic.Dictionary<JobOffer,float>();foreach(var candidate in candidates)ranks[candidate]=OfferRank(candidate,elapsed);candidates.RemoveAll(o=>!Finite(ranks[o]));candidates.Sort((a,b)=>{int rank=ranks[a].CompareTo(ranks[b]);return rank!=0?rank:string.CompareOrdinal(a.candidateSeed,b.candidateSeed);});var selected=new System.Collections.Generic.List<JobOffer>();for(int i=0;i<3;i++){offers[i]=SpreadOffer(candidates,selected,i==0);if(offers[i]!=null)selected.Add(offers[i]);}MixOrdinaryOffers();generation++;return;}for(int i=0;i<3;i++){offers[i]=null;
  if(zones&&zones.Ready&&zones.scenarios.Count>0)for(int k=0;k<zones.scenarios.Count;k++){var scenario=zones.scenarios[(generation+i+k)%zones.scenarios.Count];bool duplicate=false;for(int j=0;j<i;j++)if(offers[j]!=null&&offers[j].scenarioId==scenario.id)duplicate=true;if(duplicate)continue;var candidate=Make(scenario.pickup,scenario.drop,scenario);if(candidate!=null){offers[i]=candidate;break;}}
  if(offers[i]==null){int p=(generation+i*2)%stops.Length,d=(p+3+i)%stops.Length;if(p==d)d=(d+1)%stops.Length;offers[i]=Make(p,d);}
 }MixOrdinaryOffers();generation++;} public bool Accept(int index){
  if(PvpNativeLan.Route(session,"accept",index,index>=0&&index<offers.Length&&offers[index]!=null?offers[index].candidateSeed:""))return true;
  if(session.business&&session.business.EveningDrive){message="퇴근 후 드라이브 중에는 호출을 받지 않습니다";return false;}PrepareForNextCall();string rejection=AcceptanceRejection(index);if(rejection!=""){message=rejection;return false;}
  if(trip.State!=TripState.Idle)return false;
  // A shared claim replaces its array slot immediately. Capture the selected
  // native job once and never read the replacement into the accepted trip.
  return AcceptSharedOrNative(offers[index]);
 }
 public bool AcceptRoadside(int pickup){if(PvpNativeLan.Route(session,"roadside",pickup))return true;if(pickup<0||pickup>=stops.Length||!At(pickup)){message="길가 승객은 같은 방향 연석에 정차 후 F로 승차합니다";return false;}PrepareForNextCall();var board=session.simulationMatch?session.simulationMatch.SharedCalls:null;var selected=board==null?null:board.RoadsideAt(pickup);string rejection=AcceptanceRejection(selected);if(rejection!=""){message=rejection;return false;}return AcceptSharedOrNative(selected);}
 bool AcceptSharedOrNative(JobOffer selected){
  if(session.simulationMatch&&session.simulationMatch.SharedCalls!=null&&!session.simulationMatch.SharedCalls.Contains(selected)){message="다른 택시가 수락한 호출입니다";return false;}
  float pickup=PickupBudget(selected);
  if(!Finite(selected.distance)||!Finite(pickup))return false;
  if(session.simulationMatch){
   bool claimed=session.simulationMatch.SharedCalls!=null?session.simulationMatch.SharedCalls.TryClaim(selected,session.SimulationDriver):session.simulationMatch.Ledger.TryClaim(selected.pickup,session.SimulationDriver);
   if(!claimed)return false;
  }
  if(!trip.Accept(selected.fare,selected.seconds,pickup)){if(session.simulationMatch)session.simulationMatch.ReleaseCall(selected.pickup,session.SimulationDriver);return false;}
  if(session.business.CabinEnabled&&session.business.ledger.Day==1)session.business.Story.firstDispatchAccepted=true;
  ClearPassengerActivities();ResetChoiceEffectsForCall();Behavior=null;current=selected;InitialFare=current.fare;Stamp(current);
  OfferId=session.law?session.law.ids.Next("offer"):"offer";if(session.law)session.law.tripId=OfferId;
  message="호출 수락 · 픽업 장소: "+KoreanText.Stop(stops[current.pickup].name);SetGoal(current.pickup);RefreshWaitingPassengers();
  var zones=GetComponent<ServiceLawZones>();if(zones)zones.BeginPickup(current);session.business.SaveCheckpoint();return true;
 }
 public JobOffer CreateSharedCandidate(int serial){
  if(stops.Length<2)return null;
  int pickup,drop;SharedDemandEndpoints(serial,out pickup,out drop);
  if(pickup<0||drop<0)return null;
  if(session.simulationMatch&&PvpSimulationMode.DurationSeconds<=600)drop=ShortSharedDrop(pickup,serial,drop);
  return Make(pickup,drop);
 }
 static int Gcd(int a,int b){while(b!=0){int c=a%b;a=b;b=c;}return a;}
 public bool CancelUnboardedCall(string reason){
  if(trip.State!=TripState.ToPickup||session.taxi.ObservedVelocity.magnitude>=.56f)return false;
  trip.Clear();Finish();if(session.law)session.law.tripId="";message=reason;session.business.SaveCheckpoint();Generate();return true;
 }

 public static float DirectedDistance(HdRoadGraph graph,Vector3 position,Vector3 direction,MapStop goal){
  if(graph==null)return Vector3.Distance(position,goal.Kerb);
  float at;int start=graph.Nearest(position,direction,out at);
  if(start==goal.laneEdge&&Mathf.Abs(at-goal.laneAt)<.25f)return 0;
  var route=graph.Route(start,at,goal.laneEdge,goal.laneAt);return route==null?float.PositiveInfinity:route.path.length;
 }
 float OfferRank(JobOffer o,double elapsed){if(Time.time<cooldown[o.pickup]||StopOccupied(o.pickup)||!Finite(o.distance))return float.PositiveInfinity;float pickup=PickupDistance(o.pickup);if(!Finite(pickup))return float.PositiveInfinity;float meal=0;if(elapsed>=300&&elapsed<900&&session.services){var drop=stops[o.drop];meal=DirectedDistance(nav.hd,drop.Kerb,drop.Direction,session.services.MealStop);}int id=0;int.TryParse(o.scenarioId.Replace("PS",""),out id);return OneDayOfferPolicy.Rank(o.distance,pickup,meal,elapsed,id,generation)+(float)DemandRank(o,generationDemandPhase)*1000+PassengerStopCatalog.RepeatPenalty(o.pickup,o.drop,previousPickup,previousDrop);}
 public void ResumePickupNavigation(){if(trip.State==TripState.ToPickup&&current!=null)SetGoal(current.pickup);}
 public void AdvancePickupWait(float seconds){if(trip.State!=TripState.ToPickup)return;trip.Tick(seconds);if(trip.PickupExpired){message="승객 대기 시간 초과 · 호출 취소 / 요금 없음";Finish();if(session.law)session.law.tripId="";}}
 public MapStop EffectiveStop(int index){var occupancy=session?session.GetComponent<StopOccupancySystem>():null;MapStop alternative;var entry=Catalog==null?null:Catalog.Entry(index);return occupancy&&entry!=null&&occupancy.TryGetAlternative(entry.StopId,out alternative)?alternative:stops[index];}
 public void RefreshActiveGoal(){if(Active&&current!=null)SetGoal(trip.State==TripState.ToPickup?current.pickup:PassengerViaPending?passengerVia:current.drop);}
 void SetGoal(int index){var occupancy=session?session.GetComponent<StopOccupancySystem>():null;if(occupancy)occupancy.NotifyGoalChanged();var goal=EffectiveStop(index);nav.SetDestination(goal);marker.transform.rotation=Quaternion.LookRotation(goal.Direction);marker.SetActive(true);marker.transform.position=goal.Kerb+Vector3.up*.085f;}
 public bool At(int index){var occupancy=session?session.GetComponent<StopOccupancySystem>():null;var goal=EffectiveStop(index);bool alternate=!ReferenceEquals(goal,stops[index]);return (!StopOccupied(index)||alternate)&&(!occupancy||occupancy.AlternativeReadyFor(index)&&occupancy.AlternativeBayClearFor(index))&&goal.CanStop(session.taxi.transform.position,session.taxi.transform.forward,PvpNativeLan.IsReplica(session)?Mathf.Abs(session.taxi.Speed):session.taxi.ObservedVelocity.magnitude);}
 float PickupBudget(JobOffer offer){
  return OneDayOfferPolicy.PickupSeconds(PickupDistance(offer.pickup));
 }
 public bool PreviewPassengerChange(int stop,bool via,out float extraDistance,out int newFare,out float newRemaining){
  extraDistance=0;newFare=trip.Fare;newRemaining=trip.Remaining;
  if(trip.State!=TripState.OnTrip||trip.ArrivalLocked||current==null||passengerChangeApplied||PassengerViaPending||trip.Remaining<=0||stop<0||stop>=stops.Length||stop==current.drop||stop==current.pickup||nav.hd==null||StopOccupied(stop)||ShopOnly(stop))return false;
  var zones=GetComponent<ServiceLawZones>();var course=GetComponent<ScenarioChoiceSituation>();if(zones&&zones.Live&&zones.Live.Active||course&&(course.Open||course.ActiveObservation))return false;
  float at;int start=nav.hd.Nearest(session.taxi.transform.position,session.taxi.transform.forward,out at);var goal=stops[current.drop];var target=stops[stop];
  var old=nav.hd.Route(start,at,goal.laneEdge,goal.laneAt);var changed=nav.hd.Route(start,at,target.laneEdge,target.laneAt);if(old==null||changed==null)return false;
  var onward=via?nav.hd.Route(target.laneEdge,target.laneAt,goal.laneEdge,goal.laneAt):null;
  if(via&&onward==null)return false;
  float distance=changed.path.length+(via?onward.path.length:0);
  extraDistance=Mathf.Max(0,distance-old.path.length);newFare=trip.Fare+Mathf.CeilToInt(extraDistance*4/100)*100;
  float extraSeconds=extraDistance/4;
  if(current.timingPolicyVersion>=1){float changedEta=SafeRouteSeconds(changed,changed.path.length);if(via)changedEta+=SafeRouteSeconds(onward,onward.path.length);extraSeconds=Mathf.Max(0,OneDayOfferPolicy.TransportSeconds(changedEta,0,current.urgency)-OneDayOfferPolicy.TransportSeconds(SafeRouteSeconds(old,old.path.length),0,current.urgency));}
  newRemaining=trip.Remaining+extraSeconds+30+(via?(float)PassengerContent.Number("effect.errand.seconds",20):0);return true;
 }
 public bool TryChangeDestination(int stop){return ApplyPassengerChange(stop,false);}
 public bool TrySetPassengerVia(int stop){return ApplyPassengerChange(stop,true);}
 bool ApplyPassengerChange(int stop,bool via){float extra,remaining;int fare;float priorRemaining=trip.Remaining;if(!PreviewPassengerChange(stop,via,out extra,out fare,out remaining)||!trip.Revise(fare,remaining))return false;passengerChangeApplied=true;if(via){passengerVia=stop;Errand=PassengerErrandState.Agree(session.law.tripId,runtimeStopIds[stop],runtimeStopIds[current.drop],PassengerContent);}else current.drop=stop;Stamp(current);current.fare=fare;current.seconds+=remaining-priorRemaining;current.distance+=extra;SetGoal(stop);message=via?"승객 경유 수락 · 무료 용무 대기"+PassengerContent.Number("effect.errand.seconds",20)+"초 · 영업시간·연료 소모 · 경유 장소에 안전 정차 후 F":"승객 목적지 변경 수락 · 새 목적지로 안내합니다";return true;}
 System.Collections.Generic.Dictionary<JobOffer,float> fuelCache=new System.Collections.Generic.Dictionary<JobOffer,float>();float fuelCacheUntil;
 public float EstimatedFuel(JobOffer offer){if(offer==null)return float.PositiveInfinity;if(Time.unscaledTime>=fuelCacheUntil){fuelCache.Clear();fuelCacheUntil=Time.unscaledTime+1;}float pickup;
  if(!fuelCache.TryGetValue(offer,out pickup)){pickup=PickupDistance(offer.pickup);fuelCache[offer]=pickup;}
  return session.business.ledger.Account.FuelRequired(pickup/4+offer.seconds,pickup+offer.distance);
 }
 public string FuelHint(JobOffer offer){float need=EstimatedFuel(offer);if(float.IsInfinity(need))return "연료 예측: 픽업 경로 확인 필요";float fuel=session.business.ledger.Account.Fuel;if(session.business.ledger.OneDay){var predicted=session.business.ledger.Driver.Copy();float seconds=(offer.distance+Vector3.Distance(session.taxi.transform.position,stops[offer.pickup].Kerb))/8+offer.waitSeconds;predicted.Advance(seconds);return "예상 연료 "+need.ToString("0.0")+"% · "+(fuel<need?"주유 권장 · ":"")+"운송 후 피로 약 "+predicted.fatigue.ToString("0")+" (교통에 따라 변동)"+(seconds>session.business.ledger.SecondsLeft?" · 마감 넘길 수 있음":"");}return "예상 연료 "+need.ToString("0.0")+"% · "+(fuel<need?"부족 예상 · 먼저 주유 권장":fuel<need+5?"도착 후 잔량 적음":"현재 잔량으로 운행 예상")+" (대기·우회에 따라 변동)";}
 public bool Interact(){if(session.SettingsOpen||PvpNativeLan.UiBlocked(session))return false;if(session.accident&&session.accident.Locked)return false;if(PvpNativeLan.Route(session,"interact"))return true;if(session.simulationMatch&&session.simulationMatch.ServiceLocked(session))return false;if(Time.timeScale==0)return false;if(Active&&session.business.ledger.Driver!=null&&session.business.ledger.Driver.drowsiness.PassengerMustLeave)return CancelForFatigue();PrepareForNextCall();
  if(trip.State==TripState.Idle){
   if(session.services.HasHomeBase&&session.services.AtEndDayHub())return session.business.RequestEndDay();
   if(session.services.TryUseFacility())return true;
   string cabinBlock=session.business.CabinCallBlock;if(cabinBlock.Length>0){message=cabinBlock;return false;}
   if(!session.business.CanAccept){message="지금은 새 승객을 태울 수 없습니다";return false;}int closest=-1;float best=8;for(int i=0;i<stops.Length;i++)if(HasWaitingPassenger(i)&&At(i)){float d=Vector3.Distance(session.taxi.transform.position,stops[i].Kerb);if(d<best){best=d;closest=i;}}
   if(closest<0){message="손님이 있는 오른쪽 연석에 같은 방향으로 정차하세요 (시속 2km 미만)";return false;}
   if(session.simulationMatch){for(int i=0;i<offers.Length;i++)if(offers[i]!=null&&offers[i].pickup==closest)return Accept(i)&&Board();return AcceptRoadside(closest)&&Board();}

   ClearPassengerActivities();ResetChoiceEffectsForCall();Behavior=null;current=null;var roadsideZones=GetComponent<ServiceLawZones>();if(roadsideZones&&roadsideZones.Ready)foreach(var course in roadsideZones.scenarios)if(!course.beforePickup&&course.pickup==closest){current=Make(course.pickup,course.drop,course);if(current!=null)break;}if(current==null){int drop=(closest+3+completed*7)%stops.Length;for(int guard=0;guard<stops.Length&&(drop==closest||drop==Catalog.OppositeIndex(closest)||ShopOnly(drop));guard++)drop=(drop+1)%stops.Length;int forced=TakeForcedRoadsideDrop(closest);current=Make(closest,forced>=0?forced:PreferredDrop(closest,drop));}if(current==null||float.IsInfinity(current.distance)){current=null;message="이 손님의 목적지로 가는 길을 찾지 못했어요";return false;}trip.Accept(current.fare,current.seconds);InitialFare=current.fare;OfferId="";if(session.law)session.law.tripId=session.law.ids.Next("trip");return Board();
  }
  if(trip.State==TripState.ToPickup){if(!session.business.CanAccept)return false;if(!At(current.pickup)){if(session.services.TryUseFacility())return true;message="승차 지점 오른쪽 연석에 화살표 방향으로 정차 후 F";return false;}return Board();}
  if(trip.State==TripState.OnTrip){if(SituationWorkActive){message=Situation.Dialogue;return false;}if(PassengerViaPending)return InteractPassengerVia();if(!At(current.drop)&&!TryOppositeDrop()){message=StopArrivalGuidance.For(session).Detail;return false;}
   if(!trip.ArrivalLocked){TickChoiceEffects();if(DrunkRide.Vomited)session.business.ledger.Care.MarkVomit();trip.LockArrival();if(Behavior!=null){Behavior.Arrive();ApplyBehaviorDirt();if(Behavior.HasSleep){DrunkRide.NonDrunkSleep=true;DrunkRide.SleepPlanned=Behavior.Sleeping;}}DrunkRide.Arrive(trip.ArrivedOnTime);var zones=GetComponent<ServiceLawZones>();if(zones)zones.RecordSkippedDelivery();session.signals.BeginPassengerStop();if(session.requests)session.requests.Finish();CompleteOtherChoiceEffects();bool unsafeDriving=session.manners.collisionEvents>boardingCollisionEvents||session.manners.redEvents>boardingRedEvents||session.requests&&!session.requests.LawClear;
    RequestReward=DrivingFareCaptured&&SettlementPolicyVersion>=4?PassengerReward.CalculateCurrentFare(session.manners.ledger.Score,current.requiredScore,SettlementFare(),InteractionSatisfactionDelta,trip.ArrivedOnTime,StartSatisfaction,CleanBonus,ReferenceSeconds,DrunkRide.ArrivalElapsed,unsafeDriving,BoardingDrivingScore,ComfortRecovered):DrivingFareCaptured?PassengerReward.CalculateWithDrivingScore(session.manners.ledger.Score,current.requiredScore,trip.Fare,InteractionSatisfactionDelta,trip.ArrivedOnTime,StartSatisfaction,CleanBonus,ReferenceSeconds,DrunkRide.ArrivalElapsed,unsafeDriving,BoardingDrivingScore,ComfortRecovered):PassengerReward.CalculateDetailed(session.manners.ledger.Score,current.requiredScore,trip.Fare,0,InteractionSatisfactionDelta,trip.ArrivedOnTime,StartSatisfaction,CleanBonus,ReferenceSeconds,DrunkRide.ArrivalElapsed,unsafeDriving,ComfortRecovered);RequestReward.startDeficit=StartDeficit;
    SettleGoodDriving();
    if(DrunkRide.Waiting){ShowWakeWait();session.business.SaveCheckpoint();return true;}}
   if(Behavior!=null&&!Behavior.UnloadReady){message=StopArrivalGuidance.For(session).Detail;session.business.SaveCheckpoint();return true;}if(!DrunkRide.CanDisembark(true,true)){ShowWakeWait();return true;}return CompleteDelivery(true);}
  return false;
 }
 bool Board(){if(session.simulationMatch&&!session.simulationMatch.Ledger.TryClaim(current.pickup,session.SimulationDriver))return false;if(!session.business.CanAccept){message="영업 마감·피로 상태로 승차 준비를 보류합니다";return false;}Stamp(current);var care=session.business.ledger.Care;if(care.NeedsWash){string refusal=string.IsNullOrEmpty(OfferId)?session.law.ids.Next("roadside-refusal"):OfferId;care.Refuse(refusal);cooldown[current.pickup]=Time.time+60;trip.Clear();if(session.law)session.law.tripId="";message="손님  “차가 너무 더러워서 못 타겠어요.” · F7 주유소에서 세차해 주세요";CareStatus=message;Finish();session.business.SaveCheckpoint();return false;}if(current.reunionKind==0&&ForcedRideCase==DrunkRideCase.Random){
   if(Behavior==null){Behavior=(current.variety==CallBoardRules.Luggage?null:PrepareStoryPassenger(care))??PrepareOrdinaryPassenger(care);session.requests.BlockResponseThisFrame();session.business.SaveCheckpoint();}
   if(!Behavior.BoardingReady){message=Behavior.TypeLabel+" · "+Behavior.Dialogue+" · 안전 정차 후 준비 선택";return true;}
  }
  if(!trip.Board())return false;
  if(session.business.CabinEnabled&&session.business.ledger.Day==1)session.business.Story.firstDispatchAccepted=true;
  if(session.business.CabinEnabled&&session.business.CabinAutomatic)session.business.Cabin.ToggleMeter(true);
  if(Behavior!=null)Behavior.Board();SettlementPolicyVersion=4;DrivingFareCaptured=true;BoardingDrivingScore=session.law.ledger.TotalScore;ComfortRecovered=0;session.signals.BeginPassengerStop();RequestReward=null;passengerChangeApplied=false;string candidate=current.candidateSeed;if(session.law){if(!string.IsNullOrEmpty(OfferId)||string.IsNullOrEmpty(session.law.tripId))session.law.tripId=session.law.ids.Next("trip");if(!string.IsNullOrEmpty(OfferId)){var link=new LawEvent{recoveryPolicyVersion=1,id=session.law.ids.Next("boarding"),tripId=session.law.tripId,day=session.law.Day,family="호출 연결",scenario=current.scenarioId,occupied=true,reason="수락 호출 "+OfferId+" → 탑승 운송 "+session.law.tripId};link.Add("호출 연결",LawVerdict.NoOpportunity,0);session.law.ledger.Record(link);}}if(Behavior!=null)Behavior.BindEffectTrip(session.law.tripId);DrunkRide=Behavior==null?DrunkRideState.Create(candidate,current.reunionKind==0&&care.DrunksBoarded<1,current.reunionKind!=0?DrunkRideCase.Normal:ForcedRideCase):Behavior.IsDrunk?DrunkRideState.CreateAssignedDrunk(candidate,PassengerContent):DrunkRideState.Create(candidate,false,DrunkRideCase.Normal);
  var story=CurrentStory;
  if(current.reunionKind!=0){current.reunionBoardTime=session.business.ledger.Elapsed;if(session.radio)session.radio.PlayStudentDoor();}
  if(story?.id=="last-train")current.studentBoardMinute=StudentMinute;
  session.business.ObserveStoryBoarding(Behavior,story==null);BeginPassengerActivities();if(Behavior!=null)care.CommitPassenger(session.law.tripId,Behavior.Pool);else if(DrunkRide.IsDrunk)care.BoardDrunk();RecordStoryPassenger();
  StartDeficit=PassengerReward.Deficit(candidate);CleanBonus=care.BoardingBonus;int rainDirt=RainPolicy.BoardingDirt;bool rainSoiled=care.Soil(session.law.tripId+":rain-boarding",rainDirt);if(rainSoiled)DirtCard(":rain-boarding",rainDirt);StartSatisfaction=current.requiredScore-StartDeficit+CleanBonus;session.manners.BeginRide();session.manners.AwardStop();session.manners.EnsureStreakDay(session.business.ledger.Day);boardingCollisionEvents=session.manners.collisionEvents;boardingRedEvents=session.manners.redEvents;cooldown[current.pickup]=Time.time+60;people[current.pickup].SetActive(false);SetGoal(current.drop);ReferenceSeconds=nav.estimatedSeconds;boardingDistance=Mathf.Max(1,nav.remaining);message="승객 탑승 · 시작 만족도 "+StartSatisfaction+" / 요구 "+current.requiredScore+" (청결 +"+CleanBonus+") · 목적지: "+KoreanText.Stop(stops[current.drop].name)+"\n"+FareAgreementText(current.fare);session.manners.lastEvent="운전 만족도 M 100 · 시작 승객 만족도 "+StartSatisfaction+" / 요구 "+current.requiredScore;CareStatus=DrunkRide.IsDrunk?"취객 탑승 · 조금 취했네요. 목적지까지 부탁해요.":"";if(DrunkRide.IsDrunk)message+="\n"+CareStatus;if(Behavior!=null)message+="\n"+Behavior.TypeLabel+" · "+Behavior.VariantLabel;if(story!=null)message+="\n"+story.intro;var zones=GetComponent<ServiceLawZones>();if(zones)zones.BeginTrip(current);if(session.requests)session.requests.Begin();BeginChoiceEffectsForTrip();ApplyBehaviorDirt();if(rainSoiled)message+="\n젖은 신발 · 청결도 -"+rainDirt;RefreshWaitingPassengers();session.business.SaveCheckpoint();return true;}
 PassengerBehaviorState PrepareOrdinaryPassenger(VehicleCare care){
  var eligible=session.requests.EligiblePassengerModules();var pools=session.requests.EligiblePassengerTypes();var business=session.business;
  bool conditions=business.DailyConditionsEnabled&&business.DayCondition!=DailyConditionKind.Weekday;
  var selected=ForcedPassengerType??VarietyPassengerType()??care.ReservePassenger(current.candidateSeed,pools,conditions?(System.Func<PassengerType,double>)business.DayPoolMultiplier:null);
  if(!ForcedPassengerType.HasValue&&VarietyPassengerType()==null&&selected!=PassengerType.General&&selected!=PassengerType.Drunk&&System.Array.IndexOf(pools,selected)<0)selected=PassengerType.General;
  if(business.CabinEnabled&&!ForcedPassengerType.HasValue&&selected==PassengerType.General){
   uint draw=DrunkRideState.Hash(current.candidateSeed+":cabin-request");
   bool window=ContentTuning.Flag("cabin.wish.window",true);
   bool temperature=ContentTuning.Flag("cabin.wish.temperature",true);
   if((window||temperature)&&draw%(uint)ContentTuning.Int("cabin.wish.oneIn",3)==0){
    var passenger=PassengerBehaviorState.Create(current.candidateSeed,PassengerType.General);
    if(window&&(!temperature||(draw&1)==0))passenger.RequestWindow(business.Cabin.WindowOpen);
    else passenger.RequestSetpoint(business.Cabin.Target>=22?20:24);
    return passenger;
   }
  }
  // A big-luggage call keeps its luggage passenger: use the plain factory like a forced type.
  return ForcedPassengerType.HasValue||VarietyPassengerType()!=null?PassengerBehaviorState.Create(current.candidateSeed,selected)
   :PassengerBehaviorState.CreateConfigured(current.candidateSeed,selected,eligible,care.PassengerSelectionSeed,business.DayCondition==DailyConditionKind.Rain?(System.Func<PassengerPresetDefinition,double>)business.DayPresetMultiplier:null);
 }
 void ShowWakeWait(){CareStatus="도착 완료 · 손님이 일어나지 않습니다 · "+Mathf.FloorToInt(DrunkRide.WaitElapsed)+"초 대기 · "+(DrunkRide.WaitElapsed<15?Mathf.CeilToInt(DrunkRide.WaitUntilWake)+"초 뒤 F 다시 깨우기":"F 다시 깨우기")+" / 30초 자동 하차 · 안전 정차 유지";message=CareStatus;}
 bool CompleteDelivery(bool wake,bool emergency=false){if(session.simulationMatch&&session.simulationMatch.Finished)return false;if(!emergency&&Behavior!=null&&!Behavior.UnloadReady)return false;if(DrunkRide==null||!DrunkRide.Disembark(emergency||At(current.drop),wake))return false;if(Behavior!=null){Behavior.Finish(true);ApplyBehaviorDirt();}if(!HasWaitingPassenger(current.drop))cooldown[current.drop]=Mathf.Max(cooldown[current.drop],Time.time+90);previousPickup=current.pickup;previousDrop=current.drop;int pay=trip.Complete();session.business.ledger.Care.Finish(session.law.tripId,DrunkRide.Vomited);pay=RequestReward.Total;
  if(!session.business.CabinAutomatic&&trip.State!=TripState.Failed){
   RequestReward.meterDeduction=pay-session.business.Cabin.Payable(pay);pay=RequestReward.Total;
  }
  if(session.business.CabinAutomatic&&session.business.CabinEnabled)session.business.Cabin.ToggleMeter(false);
  if(trip.State==TripState.Failed){failed++;session.business.RecordPassenger(0,"시간 초과 후 목적지 도착");session.business.RecordFailure();message="늦은 도착 · 승객 하차 완료 / 요금 0원\n"+RequestReward.Summary;}else{balance+=pay;completed++;if(session.simulationMatch)session.simulationMatch.Ledger.Settle(session.law.tripId,session.SimulationDriver,pay);session.business.RecordFare(pay);SettleTip();PayMission();session.business.RecordPassenger(pay,"운송 완료");session.business.ObserveStoryDelivery();message=RequestReward.Summary;if(RequestReward.missionKind>0)message+=RequestReward.missionBonus>0?"\n미션 "+MissionRules.Label(RequestReward.missionKind)+" 성공 · 추가금 +"+RequestReward.missionBonus.ToString("N0")+"원":"\n미션 "+MissionRules.Label(RequestReward.missionKind)+" 실패 · 기본 운임은 그대로";if(RequestReward.tip>0)message+="\n팁 +"+RequestReward.tip.ToString("N0")+"원 · “"+RequestReward.tipLine+"”";if(RequestReward.meterDeduction>0)message+="\n미터기를 안 켜셨네요";}CareStatus=(DrunkRide.Vomited?"구토 후 청결 저하 · ":"")+"하차 후 청결 "+Cleanliness+"/100";message+="\n"+CareStatus;if(Behavior!=null)message+="\n"+Behavior.CompletionReaction;Finish();session.business.SaveCheckpoint();return true;}
 // 08 chapter 2: smooth and precise drop-off praise, then the trip's tip. Decided once per trip at
 // arrival (stable roll from the trip id), saved with RequestReward and paid as "tip:<trip>".
 void SettleGoodDriving(){
  var m=session.manners;var r=RequestReward;if(!m||r==null||PvpNativeLan.IsReplica(session))return;
  m.AwardStop();
  var stop=StopArrivalGuidance.For(session).Stop;
  if(stop!=null&&m.goodPrecise==0){var direction=stop.Direction.normalized;var delta=session.taxi.transform.position-stop.Kerb;delta.y=0;
   float along=Mathf.Abs(Vector3.Dot(delta,direction)),side=Mathf.Abs(Vector3.Dot(delta,TrafficSystem.Right(direction)));
   if(along<=GoodDrivingRules.PreciseDistance&&side<=GoodDrivingRules.PreciseDistance&&Vector3.Angle(session.taxi.transform.forward,direction)<=GoodDrivingRules.PreciseHeading)m.Praise(GoodDrivingRules.Precise);}
  m.EnsureStreakDay(session.business.ledger.Day);
  bool request=session.requests&&session.requests.request.Trip==session.law.tripId&&session.requests.request.GoalOutcome==1;
  bool eligible=r.Total>0&&trip.ArrivedOnTime&&r.satisfaction>=current.requiredScore&&m.tripSerious==0;
  r.tipPrecise=m.goodPrecise>0;r.tipPoints=GoodDrivingRules.Points(m.goodSmooth,m.goodLane,r.tipPrecise,request);r.cleanRun=eligible&&m.TripHarsh==0;r.tipStreak=m.cleanStreak;
  r.tip=GoodDrivingRules.Tip(session.law.tripId,eligible,r.tipPoints,r.tipPrecise,m.cleanStreak,out r.tipChance);SettleMission(r);r.tipLine=r.tip>0?GoodDrivingRules.TipLine(session.law.tripId):"";
 }
 void SettleTip(){var m=session.manners;var r=RequestReward;if(!m||r==null)return;m.FinishTrip(r.cleanRun,session.business.ledger.Day);if(r.tip<=0)return;string id=session.law.tripId;
  if(session.simulationMatch)session.simulationMatch.Ledger.Settle("tip:"+id,session.SimulationDriver,r.tip);session.business.RecordTip(id,r.tip);m.AnnounceTip(r.tip,r.tipLine);}
 public void ClearForDay(){chainedOffer=null;ClearPassengerActivities();ResetChoiceEffectsForCall();if(session.simulationMatch&&current!=null)session.simulationMatch.ReleaseCall(current.pickup,session.SimulationDriver);Behavior=null;SettlementPolicyVersion=0;DrivingFareCaptured=false;BoardingDrivingScore=ComfortRecovered=0;RequestReward=null;InitialFare=0;waitingSeed="";var zones=GetComponent<ServiceLawZones>();if(zones)zones.EndTrip();if(session.law)session.law.tripId="";trip.Clear();DrunkRide=null;CareStatus="";current=null;passengerVia=-1;passengerChangeApplied=false;OfferId="";resultUntil=0;deadlineNotice=false;nav.Clear();marker.SetActive(false);for(int i=0;i<cooldown.Length;i++)cooldown[i]=0;Generate();message="1·2·3으로 호출 선택 / 길가 손님 옆에 정차 후 F";}
 public bool ResolveVehicleFailure(){
  if(!session.business.ledger.Care.Damage.Disabled||!Active||session.taxi.ObservedVelocity.magnitude>=.56f)return false;
  bool occupied=trip.State==TripState.OnTrip;
  if(occupied&&trip.ArrivalLocked&&RequestReward!=null){if(Behavior!=null&&!Behavior.UnloadReady)return false;if(DrunkRide!=null)DrunkRide.WaitElapsed=Mathf.Max(30,DrunkRide.WaitElapsed);return CompleteDelivery(true,true);}
  if(occupied){if(Behavior!=null){Behavior.ExitCancelled();ApplyBehaviorDirt();}if(session.requests)session.requests.CancelForFatigue();session.business.ledger.Care.Finish(session.law.tripId,DrunkRide!=null&&DrunkRide.Vomited);failed++;session.business.RecordDamageCancellation();session.business.RecordFailure();}
  cooldown[current.pickup]=Mathf.Max(cooldown[current.pickup],Time.time+60);trip.Clear();DrunkRide=null;Behavior=null;RequestReward=null;if(session.law)session.law.tripId="";
  message=occupied?"손님  “차가 고장 났네요. 안전하게 내릴게요.” · 내구도 0 / 운송 취소 · 요금 0원":"차량 내구도 0 · 미탑승 호출 취소 / 요금 없음";CareStatus=message;Finish();session.business.SaveCheckpoint();return true;
 }
 public bool CancelForFatigue(){
  if(session.business.ledger.Care.Damage.Disabled)return ResolveVehicleFailure();
  if(!Active||session.business.ledger.Driver==null||!session.business.ledger.Driver.drowsiness.PassengerMustLeave||session.taxi.ObservedVelocity.magnitude>=.56f)return false;
  bool occupied=trip.State==TripState.OnTrip;
  if(occupied){if(Behavior!=null){Behavior.ExitCancelled();ApplyBehaviorDirt();}if(session.requests)session.requests.CancelForFatigue();session.business.ledger.Care.Finish(session.law.tripId,DrunkRide!=null&&DrunkRide.Vomited);failed++;session.business.RecordFatigueCancellation();session.business.RecordFailure();}
  cooldown[current.pickup]=Mathf.Max(cooldown[current.pickup],Time.time+60);trip.Clear();DrunkRide=null;Behavior=null;RequestReward=null;if(session.law)session.law.tripId="";
  message=occupied?"손님  “졸음 운전이 위험해요. 여기서 내릴게요.” · 정차 후 중도 하차 / 운송 취소 · 요금 0원":"졸음 위험 · 미탑승 호출 취소 / 요금 없음";CareStatus=message;Finish();session.business.SaveCheckpoint();return true;
 }
 void Finish(){ReleaseStoryReservation();ClearPassengerActivities();if(session.simulationMatch&&current!=null)session.simulationMatch.ReleaseCall(current.pickup,session.SimulationDriver);var zones=GetComponent<ServiceLawZones>();if(zones)zones.EndTrip();passengerVia=-1;nav.Clear();marker.SetActive(false);resultUntil=Time.time+4;}
 public bool BehaviorWorkProtected {get{return Behavior!=null&&Behavior.WorkRemaining>0&&session.requests&&session.requests.SafeToRespond()&&(trip.State==TripState.OnTrip||trip.State==TripState.ToPickup&&At(current.pickup));}}
 // Play feedback 2026-11-26: a passenger event that lowers cleanliness is told in the ride feed.
 public void ApplyBehaviorDirt(){if(Behavior==null)return;foreach(var dirt in Behavior.DirtEvents)if(session.business.ledger.Care.Soil(dirt.Id,dirt.Amount))DirtCard(dirt.Id,dirt.Amount);}
 public void DirtCard(string id,int amount){var feed=session.GetComponent<DriveNotifications>();if(!feed)return;string why=id.EndsWith(":nausea")?"멀미":id.EndsWith(":umbrella")?"젖은 우산":id.EndsWith(":crumbs")?"음식 부스러기":id.EndsWith(":spill")?"음료를 쏟음":id.EndsWith(":food-spill")?"음식 흘림":id.EndsWith(":mud")?"신발 흙":id.EndsWith(":rain-boarding")?"비 오는 날 승차":"손님";feed.Card("청결도 −"+amount+" · "+why+" · 지금 "+session.business.ledger.Care.Cleanliness);}
 public bool RespondBehavior(int choice){if(PvpNativeLan.Route(session,"behavior",choice))return true;var ui=GetComponent<PassengerBehaviorUI>();if(!ui||!ui.CanRespond)return false;if(choice<0||choice>=Behavior.ChoiceLabels.Length)return false;string reaction=Behavior.ReactionForChoice(choice);int before=ScoreView.value;bool trait=Behavior.TraitAction.Length>0;bool followup=Behavior.FollowupPending;bool temperature=Behavior.TraitAction=="temperature";
  if(!Behavior.Respond(choice,true))return false;
  if(temperature&&session.business.CabinEnabled){
   Behavior.ApplyCabinTemperature(session.business.Cabin.Comfort);
   if(choice!=2)reaction="맞춰 드릴게요. · [ / ]로 설정 온도를 조절하세요.";
  }
  if(!trait)RecordBehaviorChoice(choice,followup);ui.NotifyResponse(before,ScoreView.value,reaction);session.requests.BlockResponseThisFrame();ApplyBehaviorDirt();session.business.SaveCheckpoint();return true;}
 public void AdvanceBehavior(float seconds){
  if(PvpNativeLan.IsReplica(session)||Behavior==null||!Active||session.paused||Time.timeScale==0)return;
  bool safe=session.requests&&session.requests.SafeToRespond()&&(trip.State!=TripState.ToPickup||At(current.pickup));
  bool changed=Behavior.Advance(seconds,safe,session.taxi.ObservedVelocity.magnitude>.1f,trip.State==TripState.OnTrip?Mathf.Clamp01(1-nav.remaining/Mathf.Max(1,boardingDistance)):0,session.manners.ledger.Score,false,SituationPending||BehaviorChoicesOpen||Behavior.FollowupPending||session.requests&&session.requests.HasPendingChoice);
  if(Behavior.FollowupPending&&session.requests.ScheduledChoiceCount+(Situation==null?0:Situation.Reactions)>=2){Behavior.SuppressFollowup();changed=true;}
  ApplyBehaviorDirt();if(BehaviorAsleep&&session.requests)session.requests.SuspendUnansweredForSleep();
  if(changed){var behaviorUI=GetComponent<PassengerBehaviorUI>();if(behaviorUI)behaviorUI.NotifyStateChanged();session.business.SaveCheckpoint();}
  if(trip.State==TripState.ToPickup&&Behavior.BoardingReady&&safe&&(Behavior.Choice>=0||Behavior.UmbrellaChoice>=0))Board();
  else if(trip.State==TripState.OnTrip&&trip.ArrivalLocked&&Behavior.UnloadReady&&At(current.drop)&&DrunkRide!=null&&!DrunkRide.Waiting)CompleteDelivery(false);
 }
 void UpdateCare(){if(session.business.ledger.Driver!=null&&session.business.ledger.Driver.drowsiness.PassengerMustLeave)return;if(trip.State!=TripState.OnTrip||DrunkRide==null||Time.deltaTime<=0)return;float progress=Mathf.Clamp01(1-nav.remaining/boardingDistance);bool warned=DrunkRide.Warned;bool vomited=DrunkRide.Advance(DrunkRide.Waiting&&!At(current.drop)?0:Time.deltaTime,progress);int cleanlinessLost=DrunkRide.Vomited?session.business.ledger.Care.MarkVomit():0;if(vomited||cleanlinessLost>0)DrunkRide.Dialogue+=cleanlinessLost>0?" · 청결도 −"+cleanlinessLost:" · 청결도 "+Cleanliness+"/100";bool dialogue=DrunkRide.UpdateDialogue((Behavior!=null&&Behavior.Quiet)||(session.requests&&session.requests.SuppressFollowupDialogue));if(vomited||cleanlinessLost>0||warned!=DrunkRide.Warned||dialogue){CareStatus=DrunkRide.VisibleDialogue((Behavior!=null&&Behavior.Quiet)||(session.requests&&session.requests.SuppressFollowupDialogue));if(CareStatus.Length>0)message=CareStatus;session.business.SaveCheckpoint();}if(!DrunkRide.Waiting)return;if(DrunkRide.WaitElapsed>=30&&At(current.drop)){CompleteDelivery(false);return;}ShowWakeWait();if(!At(current.drop)){CareStatus="도착 기록 유지 · 안전한 목적지 정차 구역으로 돌아오세요 · 자동 하차 대기";message=CareStatus;}}
 public void RecordExpiredTrip(){if(trip.State==TripState.OnTrip&&!trip.ArrivalLocked&&trip.Remaining<=0&&!deadlineNotice){deadlineNotice=true;message="제한 시간 초과 · 목적지까지 운송을 계속하세요 / 도착 후 요금 0원";}}
 void Update(){if(session.accident&&session.accident.Locked)return;if(session.business&&session.business.EveningDrive){if(nav&&nav.GuidanceHidden){nav.GuidanceHidden=false;nav.Refresh();}return;}if(PvpNativeLan.IsReplica(session)){if(!session.IsSimulationBot&&!PvpNativeLan.UiBlocked(session)&&Time.timeScale>0&&(Input.GetKeyDown(KeyCode.F)||Input.GetKeyDown(KeyCode.JoystickButton8)))Interact();return;}if(session.simulationMatch&&session.simulationMatch.ServiceLocked(session))return;TickChoiceEffects();bool protectWork=BehaviorWorkProtected;AdvanceBehavior(Time.deltaTime);AdvancePassengerActivities(Time.deltaTime);UpdateCare();TickMission(Time.deltaTime);TickMeter(Time.deltaTime);TickKnowRoad();if(!session.simulationMatch&&session.business.ledger.OneDay&&trip.State==TripState.Idle){int phase=SimulationDemandClock.Phase(session);if(phase!=offerPhase||LastCallDue()||AvailableReunion!=lastReunionKind||(offers[0]==null||AvailableReunion!=0&&!System.Array.Exists(offers,o=>o!=null&&o.reunionKind!=0))&&Time.time>=nextOfferRetry)Generate();}if(!protectWork)trip.Tick(Time.deltaTime);if(trip.PickupExpired&&resultUntil==0){message="승객 대기 시간 초과 · 호출 취소 / 요금 없음";Finish();if(session.law)session.law.tripId="";}RecordExpiredTrip();
  if(resultUntil>0&&Time.time>=resultUntil){trip.Clear();OfferId="";resultUntil=0;deadlineNotice=false;Generate();StartChained();}
  var choice=GetComponent<ScenarioChoiceSituation>();if(!session.IsSimulationBot&&!PvpNativeLan.IsRemoteHuman(session)&&Time.timeScale>0&&!(choice&&(choice.Open||choice.ClosedThisFrame))){if(Input.GetKeyDown(KeyCode.F)||Input.GetKeyDown(KeyCode.JoystickButton8))Interact();}
  RefreshWaitingPassengers();
 }
}
