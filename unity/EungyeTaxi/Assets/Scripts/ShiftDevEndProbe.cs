using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

// Player check for the single shift-length selector and the developer end-day button.
// Uses a private temp campaign, never the player's save.
public sealed class ShiftDevEndProbe : MonoBehaviour {
 static readonly string PartsReport=ContentTuningRuntime.Argument("-workshopPartsReport");
 public static readonly bool FacilityArtCheck=Array.IndexOf(Environment.GetCommandLineArgs(),"-facilityArtCheck")>=0;
 public static bool HomeCheck {get{return Array.IndexOf(Environment.GetCommandLineArgs(),"-homeBaseCheck")>=0;}}
 public static bool CabinCheck {get{return Array.IndexOf(Environment.GetCommandLineArgs(),"-cabinControlsCheck")>=0;}}
 public static bool CareerCheck {get{return Array.IndexOf(Environment.GetCommandLineArgs(),"-careerCheck")>=0;}}
 public static bool CareerReload {get{return Array.IndexOf(Environment.GetCommandLineArgs(),"-careerReload")>=0;}}
 public static bool FatherStoryCheck {get{return Array.IndexOf(Environment.GetCommandLineArgs(),"-fatherStoryCheck")>=0;}}
 public static bool FatherStoryReload {get{return Array.IndexOf(Environment.GetCommandLineArgs(),"-fatherStoryReloadCheck")>=0;}}
 public static string FatherStorySavePath {get{var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-shiftCaptureOutput");return Path.GetFullPath(Path.Combine(index>=0&&index+1<args.Length?args[index+1]:"artifacts/father-story-player","campaign.json"));}}
 // -constructionDayDrive: same isolated daily-condition career, but plays the first construction-card day physically (2026-11-28)
 public static readonly bool ConstructionDrive=Array.IndexOf(Environment.GetCommandLineArgs(),"-constructionDayDrive")>=0;
 public static readonly bool DailyCheck=Array.IndexOf(Environment.GetCommandLineArgs(),"-dailyConditionCheck")>=0||ConstructionDrive;
 public static readonly bool DailyReload=Array.IndexOf(Environment.GetCommandLineArgs(),"-dailyConditionReloadCheck")>=0;
 public static string DailySavePath {get{var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-shiftCaptureOutput");return Path.GetFullPath(Path.Combine(index>=0&&index+1<args.Length?args[index+1]:"artifacts/daily-condition-player","campaign.json"));}}
 public static bool Enabled {get{return PartsReport!=null||FacilityArtCheck||DailyCheck||DailyReload||FatherStoryCheck||FatherStoryReload||CabinCheck||CareerCheck||CareerReload||HomeCheck||Array.IndexOf(Environment.GetCommandLineArgs(),"-shiftDevEndCheck")>=0;}}
 public static readonly string CampaignPath=Path.Combine(Path.GetTempPath(),"taxi-shift-"+Guid.NewGuid().ToString("N"),"campaign.json");
 static bool attached;DriveSession s;int checks;bool done;float start;string output;
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Attach(){if(Enabled&&!attached){attached=true;new GameObject("Shift/dev end acceptance").AddComponent<ShiftDevEndProbe>();}}
 void Awake(){DontDestroyOnLoad(gameObject);start=Time.realtimeSinceStartup;var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-shiftCaptureOutput");output=i>=0&&i+1<args.Length?Path.GetFullPath(args[i+1]):Path.GetFullPath("artifacts/shift-dev-end-captures");Directory.CreateDirectory(output);}
 void Update(){if(!done&&Time.realtimeSinceStartup-start>(ConstructionDrive?2400:240)){done=true;Debug.LogError("SHIFT_PLAYER_TIMEOUT");Application.Quit(2);}}
 void Check(bool value,string message){checks++;Debug.Log("SHIFT_PLAYER_"+(value?"PASS ":"FAIL ")+message);if(!value)throw new Exception(message);}
 IEnumerator Start(){var run=Run();while(!done){object next;try{if(!run.MoveNext())yield break;next=run.Current;}catch(Exception e){done=true;Debug.LogException(e);Application.Quit(1);yield break;}yield return next;}}
 IEnumerator Ready(){while(!(s=FindObjectsOfType<DriveSession>().FirstOrDefault(x=>!x.IsSimulationBot))||!s.StartupReady||s.business.IsRestoring)yield return null;yield return null;yield return null;}
 IEnumerator Capture(string name){yield return null;yield return null;yield return new WaitForEndOfFrame();var texture=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Path.Combine(output,name+".png"),texture.EncodeToPNG());Destroy(texture);Debug.Log("SHIFT_PLAYER_CAPTURE "+name);}
 bool measureScore,scoreFits;
 void OnGUI(){
  if(!measureScore||Event.current.type!=EventType.Repaint)return;
  KoreanText.PrepareSkin();
  float w=Screen.width/CockpitUI.Scale,h=Screen.height/CockpitUI.Scale;
  Rect label=CockpitUI.ScoreLabelBounds(w,h,true),button=CockpitUI.NotebookBounds(w,h);
  var text=DrivingHudArt.Text(18,null,true).CalcSize(new GUIContent("운전 점수  100"));
  var caption=KoreanText.Button(UiReadability.Font(14)).CalcSize(new GUIContent("기사 수첩"));
  scoreFits=text.x<=label.width&&text.y<=label.height&&!label.Overlaps(button)&&caption.x<=button.width&&caption.y<=button.height;
  if(s.drivingCamera.FirstPerson){
   scoreFits&=s.mirrors&&s.mirrors.Frame(0).yMax+4<label.yMin*CockpitUI.Scale;
  }
  measureScore=false;
 }
 IEnumerator CaptureScoreCard(){
  bool firstPerson=s.drivingCamera.FirstPerson;
  foreach(int width in new[]{1280,1600,1920}){
   Screen.SetResolution(width,width*9/16,FullScreenMode.Windowed);
   yield return new WaitForSecondsRealtime(.6f);
   foreach(bool cockpit in new[]{false,true}){
    s.drivingCamera.SetFirstPerson(cockpit);
    measureScore=true;
    yield return null;yield return null;yield return new WaitForEndOfFrame();
    Check(!measureScore&&scoreFits&&s.law.ledger.TotalScore==100,"full score and notebook fit "+Screen.width+" cockpit="+cockpit);
    ScreenCapture.CaptureScreenshot(Path.Combine(output,"driver-notebook-"+Screen.width+(cockpit?"-first":"-third")+".png"));
    yield return new WaitForSecondsRealtime(.4f);
   }
  }
  s.drivingCamera.SetFirstPerson(firstPerson);
 }
 IEnumerator Frames(int n){for(int i=0;i<n;i++)yield return null;}
 IEnumerator Run(){
  yield return null;yield return null;
  FindObjectOfType<UnifiedModeBootstrap>().StartSingle();yield return Ready();
  var b=s.business;
  if(PartsReport!=null){var runParts=RunWorkshopParts(b);while(runParts.MoveNext())yield return runParts.Current;yield break;}
  if(FacilityArtCheck){yield return RunFacilityArt(b);yield break;}
  if(ConstructionDrive){var drive=RunConstructionDay(b);while(drive.MoveNext())yield return drive.Current;yield break;}
  if(DailyCheck||DailyReload){yield return RunDailyConditions(b);yield break;}
  if(FatherStoryCheck||FatherStoryReload){yield return RunFatherStory(b);yield break;}
  if(CabinCheck){
   Check(b.CabinEnabled&&b.SavePath==CampaignPath,"isolated single-player cabin fixture");
   DrivingSettings.Current.cabinAssist=true;
   Check(b.CabinAutomatic,"first shift starts with automatic support");
   DrivingSettings.Current.cabinAssist=false;
   s.taxi.body.detectCollisions=false;s.taxi.body.useGravity=false;s.taxi.enabled=false;
   foreach(var car in s.traffic.cars)if(car)car.gameObject.SetActive(false);
   b.ContinueFromMenu();yield return Frames(3);
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-taxiAudioCheck")>=0)yield return CheckTaxiAudio();
   var jobs=s.jobs;jobs.ForcedRideCase=DrunkRideCase.Normal;
   var offer=jobs.offers[0];
   Check(offer!=null&&b.CabinInput(CabinAction.Window)&&b.Cabin.WindowOpen&&jobs.offers[0]==offer,"opening window preserves first offer");
   Check(b.CabinInput(CabinAction.Window)&&!b.Cabin.WindowOpen,"window closes");
   var legacy=BusinessProgress.ParseCheckpoint(File.ReadAllText(b.SavePath)).live;
   legacy.cabin=JsonUtility.FromJson<CabinControlsState>("{\"Vacancy\":2,\"Temperature\":1}");
   Array.Clear(legacy.jobs.offers,0,legacy.jobs.offers.Length);
   Array.Clear(legacy.jobs.offerPresent,0,legacy.jobs.offerPresent.Length);
   var restore=typeof(BusinessProgress).GetMethod("RestoreLive",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
   restore.Invoke(b,new object[]{legacy});
   Check(!b.ResumeBlocked&&b.Cabin.Target==20&&jobs.offers[0]!=null,"old off-duty cooling save restores temperature and repopulates empty calls");
   b.ContinueFromMenu();
   Check(b.CabinInput(CabinAction.Warmer)&&b.CabinInput(CabinAction.Warmer),"neutralize migrated cooling setpoint");
   yield return new WaitForSeconds(4);
   for(int i=0;i<2;i++){
    jobs.ClearForDay();s.GetComponent<RideCompletionPanel>().Close();
    var pick=jobs.stops[0];var drop=jobs.stops[3];Pose(pick.Kerb,pick.Direction);
    jobs.offers[0]=new JobOffer{pickup=0,drop=3,fare=6000,seconds=300,requiredScore=60,
      distance=jobs.nav.Distance(pick,drop),candidateSeed="meter-check-"+i};
    if(i==0){
     // Reserve the general pool in this fixture, then exercise its production selection path.
     string seed="cabin-window-7";
     jobs.offers[0].candidateSeed=seed;
     Check(jobs.Accept(0),"accepts window passenger fixture");
     var fixtureCare=new VehicleCare();
     fixtureCare.ReserveStoryPassenger(seed,PassengerType.General);
     var prepare=typeof(PassengerJobs).GetMethod("PrepareOrdinaryPassenger",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
     var rider=(PassengerBehaviorState)prepare.Invoke(jobs,new object[]{fixtureCare});
     typeof(PassengerJobs).GetProperty("Behavior").SetValue(jobs,rider);
     Check(jobs.Interact()&&rider.Boarded&&rider.RequestedControl==PassengerBehaviorState.CabinWish.OpenWindow,"boards a passenger who asks for the closed window to open");
     Check(b.CabinInput(CabinAction.Window)&&rider.CabinWishMet&&rider.TraitSatisfactionDelta==2,"K fulfills actual passenger request");
     var stored=BusinessProgress.ParseCheckpoint(File.ReadAllText(b.SavePath));
     Check(stored.live.jobs.behavior.CabinWishMet,"checkpoint retains fulfilled request");
     Check(s.GetComponent<VehicleAudio>()&&s.GetComponents<AudioSource>().Length>=4,"local vehicle audio attached in player");
    }else Check(jobs.Accept(0)&&jobs.Interact()&&jobs.trip.State==TripState.OnTrip,"boards trip "+i);
    if(i==1){
     Check(b.CabinInput(CabinAction.Meter)&&b.Cabin.MeterOn,"J enables meter on board");
     PassengerBehaviorState behavior=null;
     for(int n=0;n<200;n++){
      var choice=PassengerBehaviorState.CreateConfigured("cabin-probe",PassengerType.Comfort,null,"cabin-"+n);
      if(choice.HasTrait("body.temperatureSensitive")){behavior=choice;break;}
     }
     Check(behavior!=null&&behavior.Board(),"config contains boarded comfort trait");
     if(behavior.Type!=PassengerType.General&&behavior.Choice<0)behavior.Respond(0,true);
     typeof(PassengerJobs).GetProperty("Behavior").SetValue(jobs,behavior,null);
     yield return Frames(2);
     s.requests.AdvanceSafeStop(2.1f);
     if(s.requests.HasPendingChoice){s.requests.Choose(PassengerReply.Defer);yield return Frames(2);}
     Check(jobs.RespondBehavior(behavior.TemperaturePreference)&&behavior.TemperatureSetting==CabinControlsState.Off,"answer does not switch manual air conditioning");
     jobs.AdvanceBehavior((float)behavior.Content.Number("effect.temperature.discomfortSeconds",20));
     Check(behavior.TraitSatisfactionDelta==behavior.Content.Int("effect.temperature.mismatchSatisfaction",-2),"mismatched actual temperature penalizes the request");
     Check(b.CabinInput(behavior.TemperaturePreference==CabinControlsState.Warm?CabinAction.Warmer:CabinAction.Cooler),"set requested temperature");
     yield return new WaitForSeconds(2);
     Check(b.Cabin.Comfort==behavior.TemperaturePreference,"cabin reaches requested temperature");
     jobs.AdvanceBehavior((float)behavior.Content.Number("effect.temperature.comfortSeconds",15));
     Check(behavior.TraitSatisfactionDelta==behavior.Content.Int("effect.temperature.matchSatisfaction",3),"maintained matching air conditioning satisfies the request");
     var checkpoint=BusinessProgress.ParseCheckpoint(File.ReadAllText(b.SavePath));
     Check(checkpoint.version==CampaignCheckpoint.CurrentVersion&&checkpoint.live.cabinCaptured&&checkpoint.live.cabin.MeterOn&&checkpoint.live.cabin.Target==b.Cabin.Target,"active controls captured in the checkpoint");
    }
    Pose(drop.Kerb,drop.Direction);
    Check(jobs.Interact()&&!jobs.Active,"successful alighting "+i);
    var result=b.passengers.Last();
    Check(i==0?result.meterDeduction>0&&result.paid>0:result.meterDeduction==0&&result.paid>0,"correct payment for meter state "+i);
   }
   Check(jobs.AcceptanceRejection(new JobOffer{pickup=0,drop=3}).Contains("미터기"),"stale meter blocks accepting another call");
   s.GetComponent<RideCompletionPanel>().Close();
   Check(b.CabinInput(CabinAction.Meter)&&!b.Cabin.MeterOn&&b.CabinCallBlock=="","J clears stale meter");
   var cockpit=CockpitUI.CabinBounds(1600,900,true);
   Check(cockpit.xMin>CockpitUI.FirstPersonSpeedRect(1600,900).xMax&&cockpit.xMax<1112,"cabin panel fits between speedometer and passenger");
   done=true;Debug.Log("CABIN_PLAYER_OK checks="+checks);Application.Quit(0);yield break;
  }
  if(CareerReload){
   Check(b.ledger.Day==5&&b.ledger.IsContinuousCareer&&b.preparing&&!b.ResumeBlocked,"same slot restores day 5");
   Check(b.ledger.Account.Room.lampOwned&&b.ledger.Account.Vehicle.modelId=="lpg"&&b.ledger.Account.Vehicle.altColorOwned&&b.ledger.Account.Vehicle.ornamentOwned,"career owns lamp and customized vehicle after process restart");
   Check(b.ledger.Account.CareerGoal=="home","selected goal survives reload");
   string previous=b.SavePath;string bytes=File.ReadAllText(previous);
   Check(b.RequestRestart()&&b.ConfirmRestart(true)&&b.SavePath!=previous&&b.ledger.Day==1,"new career opens a separate slot");
   Check(File.ReadAllText(previous)==bytes&&File.Exists(b.SavePath)&&CampaignSaveLocation.SelectedCareer(previous)==b.SavePath,"old career and fresh active slot both preserved");
   done=true;Debug.Log("CAREER_RELOAD_PLAYER_OK checks="+checks);Application.Quit(0);yield break;
  }
  if(CareerCheck){
   Check(b.SupportsCareer&&b.preparing&&b.ledger.Day==1&&b.SavePath.Contains("career-player"),"isolated three-day introduction");
   Check(b.ChooseCareerGoal("car","hybrid"),"preparation can pin a vehicle goal");
   for(int day=1;day<=3;day++){
    b.ContinueFromMenu();yield return Frames(3);
    b.ledger.RecordFare("career-fixture-"+day,16000);
    var home=s.services.ParkingStop;Pose(home.Kerb,home.Direction);
    Check(b.RequestEndDay(),"clock off day "+day);
    while(!b.ShowingSummary)yield return null;
    if(day==1)Check(b.ChangeRoom("buy","lamp",1),"fixture purchases lamp");
    if(day==2)Check(b.ChangeVehicle("buy","lpg")&&b.ChangeVehicle("color-buy")&&b.ChangeVehicle("ornament-buy"),"fixture purchases and customizes car");
    if(day<3){Check(b.BeginNextCampaignDay(),"intro advances day "+day);yield return Frames(3);}
   }
   Check(b.CanContinueCareer&&b.ChangeRoom("finish"),"completed 3-day archive is available");
   int cash=b.ledger.Account.Cash;string slot=b.SavePath;
   Check(b.BeginContinuousCareer()&&b.ledger.Day==4&&b.preparing&&b.SavePath==slot,"completed save continues at day 4 in same slot");
   Check(b.ledger.Account.Cash==cash&&b.ledger.Account.Room.lampOwned&&!b.ledger.Account.Room.finalized&&b.ledger.Account.Vehicle.modelId=="lpg","day 4 carries possessions and balance");
   Check(b.ChooseCareerGoal("home"),"goal can be changed after continuing");
   yield return Frames(3);b.ContinueFromMenu();yield return Frames(3);
   b.ledger.RecordFare("career-fixture-4",12000);var bay=s.services.ParkingStop;Pose(bay.Kerb,bay.Direction);
   Check(b.RequestEndDay(),"career day 4 settles");while(!b.ShowingSummary)yield return null;
   Check(b.RoomAvailable&&b.BeginNextCampaignDay()&&b.ledger.Day==5,"room accessible and day 5 prepares");
   Check(BusinessProgress.ParseCheckpoint(File.ReadAllText(slot)).version==CampaignCheckpoint.CurrentVersion,"current checkpoint format written");
   done=true;Debug.Log("CAREER_PLAYER_OK checks="+checks);Application.Quit(0);yield break;
  }
  if(HomeCheck){
   Check(b.SavePath==CampaignPath&&s.services.HasHomeBase,"isolated Eungye single home");
   var home=s.services.ParkingStop;
   var map=s.world.map;
   Check(home.name==HomeBasePresentation.ParkingName&&HomeGarage.Contains(map,home.Kerb),"designated bay is inside home building");
   var door=HomeGarage.Door(map);
   var outside=home.Direction;
   CaptureGarageView("home-garage-exterior",door+outside*19+TrafficSystem.Right(outside)*6+Vector3.up*5,door+Vector3.up*2);
   CaptureGarageView("home-garage-interior",home.Kerb-outside*8+Vector3.up*2.8f,door+Vector3.up*1.4f);
   var places=s.GetComponent<FullMapOverlay>().Places();
   Check(places[0].home&&places[0].glyph==0&&places[0].name==HomeBasePresentation.Name&&places.Count(p=>p.home)==1,"home is first map facility");
   b.ContinueFromMenu();yield return Frames(3);
   Check(s.services.AtEndDayHub()&&Vector3.Distance(places[0].position,s.taxi.transform.position)<2,"shift starts at the mapped Deokseong Plaza bay");
   var feed=s.GetComponent<DriveNotifications>();
   var account=b.ledger.Account;account.Consume(0,12500);
   feed.ObserveFeed();feed.ObserveFeed();
   Check(feed.FuelActionVisible&&feed.Feed.Count(line=>line.StartsWith("연료 부족"))==1,"fuel threshold posts once");
   Check(s.services.GuideToFuel()&&s.jobs.nav.HasDestination,"feed action guides to reachable station");
   yield return Frames(2);
   Check(feed.Items.Any(i=>i.kind==FeedKind.Fuel)&&feed.Items.Any(i=>i.kind==FeedKind.Destination)&&feed.Items.Count(i=>i.kind==FeedKind.Tip)<=1,"feed keeps typed fuel, destination and a single TIP card");
   yield return Capture("chat-notices-fuel");
   if(Array.IndexOf(Environment.GetCommandLineArgs(),"-chatNoticeCapture")>=0){
    var signal=new LawEvent{id=s.law.ids.Next("chat-notice"),day=s.law.Day,action="정지선 침범"};signal.Add("stop-line",LawVerdict.Violation,1);s.law.ledger.Record(signal);
    var kept=new LawEvent{recoveryPolicyVersion=1,id=s.law.ids.Next("chat-notice"),day=s.law.Day,action="양보 준수"};kept.Add("yield",LawVerdict.Compliant,0);s.law.ledger.Record(kept);
    feed.RefreshScores();s.business.notice="오늘도 안전 운행 · 첫 손님을 찾아보세요";feed.ObserveFeed();yield return Frames(3);
    Check(feed.Items.Any(i=>i.kind==FeedKind.Law),"law score posts a typed law card");
    yield return Capture("chat-notices-chase");
    s.drivingCamera.SetFirstPerson(true);yield return Frames(4);yield return Capture("chat-notices-first-person");
    var zones=s.GetComponent<ServiceLawZones>();zones.ToggleTip();s.business.notice="숨긴 동안 온 알림";feed.ObserveFeed();yield return new WaitForSecondsRealtime(.4f);
    Check(feed.Unseen>0,"hidden panel counts unseen notices");yield return Capture("chat-notices-hidden");zones.ToggleTip();
    done=true;Debug.Log("CHAT_NOTICE_CAPTURE_OK checks="+checks);Application.Quit(0);yield break;
   }
   var station=s.services.Stations[0];Pose(station.pump,station.direction);
   Check(s.jobs.Interact()&&s.services.open&&s.services.LocalActions.Contains(0),"F opens fuel pump");
   s.services.Close();
   int previousTips=feed.TipsPosted;
   Time.timeScale=10;yield return new WaitForSeconds(22);Time.timeScale=1;feed.ObserveFeed();
   Check(!feed.FuelActionVisible&&!feed.Feed.Any(line=>line.StartsWith("연료 부족")),"low fuel alert expires while fuel stays low");
   Check(feed.TipsPosted>previousTips&&feed.Feed.Count(line=>line.StartsWith("TIP ·"))==1,"tips continue between notices and only the newest TIP stays");
   var dining=s.services.Restaurant;Pose(dining.parking,dining.direction);
   Check(s.jobs.Interact()&&s.services.open&&s.services.LocalActions.Contains(1),"F opens restaurant");s.services.Close();
   var shop=s.services.Workshops[0];Pose(shop.repair,shop.direction);
   Check(s.jobs.Interact()&&s.services.open&&s.services.LocalActions.Contains(5),"F opens workshop");s.services.Close();
   var approach=s.services.StopFor(2);
   Pose(approach.V(),approach.Direction);
   Check(!s.services.AtEndDayHub()&&!b.RequestEndDay(),"road at garage approach cannot close shift");
   var rest=s.services.RestArea;
   Pose(rest.pump,rest.direction);
   Check(s.services.AtRestArea()&&s.services.CanUse(3)&&!s.services.CanUse(2),"east rest is rest only");
   Check(s.jobs.Interact()&&s.services.open&&b.ledger.Operating,"F at rest opens local service without ending shift");
   s.services.Close();Check(s.services.ToggleLifeHub(),"life facilities can still open separately");
   Check(s.services.GuideAfterTrip(2)&&s.jobs.nav.HasDestination&&s.services.destination.Contains(HomeBasePresentation.ParkingName),"F7 home guidance targets designated bay");
   Pose(home.Kerb,home.Direction);
   Check(s.jobs.Interact()&&b.ledger.State==BusinessState.Closing,"F interaction at home requests settlement");
   while(!b.ShowingSummary)yield return null;
   int rent=ContentTuning.Int("home.rent.daily",-1);
   Check(rent>0&&b.ledger.Account.Expense(1,"home-rent")==rent&&b.ledger.Account.Entries.Count(e=>e.kind=="home-rent")==1,"rent is posted exactly once");
   yield return Capture("home-settlement");
   Check(b.BeginNextCampaignDay(),"next day begins");
   yield return Frames(3);
   Check(DayPreparationPresentation.Create(b.ledger).expenses.Any(e=>e.kind=="home-rent"&&e.amount==rent),"preparation lists settled rent");
   yield return Capture("home-preparation");
   b.ContinueFromMenu();yield return Frames(3);
   Check(s.services.AtEndDayHub(),"next shift also departs from Plaza");
   Pose(rest.pump,rest.direction);
   b.ledger.Driver.fatigue=100;
   b.ledger.Driver.drowsiness.Advance(180,true,100);
   Check(b.RequestEmergencyHome()&&s.services.AtEndDayHub(),"drowsiness closure places taxi in home bay");
   while(!b.ShowingSummary)yield return null;
   var restored=BusinessProgress.ParseCheckpoint(File.ReadAllText(b.SavePath));
   Check(restored.account.version==b.ledger.Account.Snapshot().version&&EconomyLedger.RestoreCampaign(restored.days,restored.account).Account.Expense(2,"home-rent")==rent,"home rent survives checkpoint roundtrip");
   done=true;Debug.Log("HOME_BASE_PLAYER_OK checks="+checks);Application.Quit(0);yield break;
  }
  Check(b.SavePath==CampaignPath&&b.preparing&&b.ledger.Day==1,"single uses isolated campaign and day-1 preparation");
  Check(b.CanChangeShiftLength&&b.ShiftMinutes==20,"day-1 preparation offers shift length, default 20 minutes");
  Check(!b.DevEndDayNow(),"dev end refused while preparing");
  yield return Capture("01-day1-prep-20min");
  Check(!b.SetShiftLength(15),"non-choice rejected");
  Check(b.SetShiftLength(10)&&b.ledger.Settings.daySeconds==600&&b.settings.daySeconds==600,"10 minutes applied");
  yield return Capture("02-day1-prep-10min");
  b.ContinueFromMenu();yield return Frames(10);
  Check(!b.preparing&&!b.CanChangeShiftLength&&b.ledger.SecondsLeft<=600,"locked once operating; remaining time within 10 minutes");
  yield return Capture("03-operating-10min");
  s.paused=true;Time.timeScale=0;var panel=DrivingSettingsPanel.For(s);panel.Open();panel.DevTab=true;
  yield return Capture("04-settings-dev-tab");
  Check(b.CanDevChangeShiftLength&&b.DevSetShiftLength(20)&&b.ShiftMinutes==20&&b.ledger.SecondsLeft>600,"dev tab changes shift length mid-shift");
  yield return Capture("04b-settings-dev-tab-20min");
  Check(b.DevEndDayNow(),"dev end accepted while operating");panel.Cancel();
  float wait=Time.realtimeSinceStartup;while(!b.ShowingSummary&&Time.realtimeSinceStartup-wait<20)yield return null;
  Check(b.ShowingSummary&&b.ledger.Last!=null&&b.ledger.Last.endReason=="개발용 바로 퇴근"&&b.ledger.Last.day==1,"day 1 settles with dev end reason");
  yield return Capture("05-summary-after-dev-end");
  Check(b.BeginNextCampaignDay(),"day 2 preparation opens");yield return Frames(10);
  Check(b.preparing&&b.ledger.Day==2&&b.ShiftMinutes==20&&b.CanChangeShiftLength,"day 2 keeps the dev-changed 20 minutes and remains changeable");
  yield return Capture("06-day2-prep-20min");
  Check(b.SetShiftLength(30)&&b.ShiftMinutes==30,"day 2 changed to 30 minutes");
  yield return Capture("07-day2-prep-30min");
  var saved=BusinessProgress.ParseCheckpoint(File.ReadAllText(b.SavePath));
  Check(EconomyLedger.RestoreCampaign(saved.days,saved.account).Settings.daySeconds==1800,"saved campaign restores 30 minutes");
  done=true;Debug.Log("SHIFT_PLAYER_OK checks="+checks);Application.Quit(0);
 }
 IEnumerator RunDailyConditions(BusinessProgress b){
  Check(b.DailyConditionsEnabled&&b.SavePath==DailySavePath&&!b.ResumeBlocked,"isolated daily conditions career");
  if(DailyReload){
   Check(b.ledger.Day==6&&b.preparing,"sixth day restores in preparation");
   var saved=BusinessProgress.ParseCheckpoint(File.ReadAllText(b.SavePath));
   Check((int)b.DayCondition==saved.conditionKind&&saved.conditionFirstDay==1,"reload preserves the sixth-day card and seed");
   Check(saved.days.records.Length==5&&saved.days.records.All(day=>day.conditionRecorded)&&saved.days.records.Select(day=>day.conditionKind).Distinct().Count()==5,"one recorded occurrence of every card restored");
   Check(b.Story.HasPage(1)&&b.Story.HasPage(2),"rain and Friday notebook pages persist");
   done=true;Debug.Log("DAILY_CONDITION_PLAYER_OK checks="+checks);Application.Quit(0);yield break;
  }
  s.taxi.body.detectCollisions=false;s.taxi.body.useGravity=false;s.taxi.enabled=false;
  var seen=new System.Collections.Generic.HashSet<DailyConditionKind>();
  for(int day=1;day<=5;day++){
   var condition=b.DayCondition;
   Check(b.ledger.Day==day&&b.preparing&&seen.Add(condition)&&condition==DailyConditions.ForDay(s.law.ids.campaign,day),"different seeded condition on day "+day+" · "+condition);
   b.ContinueFromMenu();yield return Frames(3);
   Check(!b.preparing&&!RainPolicy.Enabled,"day starts in dry morning");
   if(condition==DailyConditionKind.Rain){
    b.ledger.Advance(b.ledger.Settings.daySeconds*.45,0);yield return Frames(3);
    Check(RainPolicy.Enabled&&RainPolicy.BoardingDirt==2,"rain starts after noon with existing boarding dirt");
    var jobs=s.jobs;var pick=jobs.stops[0];var drop=jobs.stops[3];
    jobs.ForcedRideCase=DrunkRideCase.Normal;Pose(pick.Kerb,pick.Direction);
    jobs.offers[0]=new JobOffer{pickup=0,drop=3,fare=6000,seconds=300,requiredScore=60,distance=jobs.nav.Distance(pick,drop),candidateSeed="rain-daily"};
    int dirt=b.ledger.Care.Cleanliness;
    Check(jobs.Accept(0)&&jobs.Interact()&&jobs.trip.State==TripState.OnTrip&&b.ledger.Care.Cleanliness==dirt-2,"actual rain boarding deducts two cleanliness");
    Pose(drop.Kerb,drop.Direction);Check(jobs.Interact()&&!jobs.Active,"rain ride completes");
    yield return Frames(2);s.GetComponent<RideCompletionPanel>().Close();
    if(!b.CabinAutomatic)b.CabinInput(CabinAction.Meter);
   }
   if(condition==DailyConditionKind.Friday)Check(b.Story.HasPage(2),"first Friday unlocks father notebook page three");
   Pose(s.services.ParkingStop.Kerb,s.services.ParkingStop.Direction);
   Check(b.RequestEndDay(),"clocks off with active condition "+condition);
   while(!b.ShowingSummary)yield return null;
   Check(b.ledger.Last.conditionRecorded&&b.ledger.Last.conditionKind==(int)condition,"settlement records condition "+condition);
   if(condition==DailyConditionKind.Rain)Check(!RainPolicy.Enabled&&b.Story.HasPage(1),"settled rain closes weather and opens notebook page two");
   Check(day==3?b.BeginContinuousCareer():b.NextDay(),"condition rotates through day "+(day+1));yield return Frames(3);
  }
  Check(b.SaveCheckpoint(),"sixth preparation saves for fresh process");
  done=true;Debug.Log("DAILY_CONDITION_PLAYER_OK checks="+checks);Application.Quit(0);
 }
 // Construction card day, start to finish. Earlier days are skipped by position control (they are
 // not the subject). The construction day itself is physical: garage exit, a drive past the closed
 // lane in the open lane beside it, one passenger fare, return into the garage, F clock-off and
 // settlement; the next day must reopen the lane and remove the props.
 IEnumerator RunConstructionDay(BusinessProgress b){
  Check(b.DailyConditionsEnabled&&b.SavePath==DailySavePath&&!b.ResumeBlocked,"isolated daily conditions career");
  var map=s.world.map;int day=1;
  s.taxi.body.detectCollisions=false;s.taxi.body.useGravity=false;s.taxi.enabled=false;
  while(b.DayCondition!=DailyConditionKind.Construction){
   Check(day<=5&&b.preparing,"construction card within the five-day rotation (day "+day+" "+b.DayCondition+")");
   b.ContinueFromMenu();yield return Frames(3);
   Pose(s.services.ParkingStop.Kerb,s.services.ParkingStop.Direction);
   Check(b.RequestEndDay(),"skip day "+day+" "+b.DayCondition+" by position control");
   while(!b.ShowingSummary)yield return null;
   Check(day==3?b.BeginContinuousCareer():b.NextDay(),"rotate to day "+(day+1));yield return Frames(3);day++;
  }
  s.taxi.body.detectCollisions=true;s.taxi.body.useGravity=true;s.taxi.enabled=true;
  int site=DailyRoadConstruction.ActiveSite;
  Check(site==DailyRoadConstruction.SiteFor(s.law.ids.campaign,day),"day "+day+" site "+site+" follows the campaign seed");
  // -constructionSite N: play the same day at another site (switched before departure, position control)
  var siteArg=ContentTuningRuntime.Argument("-constructionSite");int forced;
  if(siteArg!=null&&int.TryParse(siteArg,out forced)&&forced!=site){Check(DailyRoadConstruction.Apply(s,true,forced),"switch to site "+forced);yield return Frames(2);site=forced;}
  int lane=DailyRoadConstruction.EdgeIndex(map,site);var info=DailyRoadConstruction.Sites[site];
  Debug.Log("CONSTRUCTION_DAY site "+site+" "+info.road+"/"+info.place+" crossing changes closed="+DailyRoadConstruction.ExtraEdges(map,site).Length);
  Check(lane>=0&&map.hdEdges[lane].ClosedForConstruction&&ConstructionZoneProps.Count(s.world.transform)>8,"preparation closes the lane and builds props="+ConstructionZoneProps.Count(s.world.transform));
  Debug.Log("CONSTRUCTION_DAY card clue=\""+DailyConditions.Clue(DailyConditionKind.Construction)+"\" description=\""+DailyConditions.Description(DailyConditionKind.Construction)+"\"");
  Check(DailyConditions.Description(DailyConditionKind.Construction).Contains(info.place),"card names the site");
  yield return Capture("construction-day-card");
  // depart as the player does, then everything below is physical
  yield return b.PlaceAtParking();
  b.Depart();while(b.IntroInputBlocked||b.preparing)yield return null;yield return Frames(3);
  Check(s.services.AtEndDayHub(),"day starts at the home garage");
  s.taxi.automated=true;s.taxi.autoBrake=true;s.assisted.allowAutomated=true;
  var driver=gameObject.AddComponent<LiveTrafficValidationTest>();driver.externallyDriven=true;driver.session=s;driver.cruise=8;driver.legTimeout=900;
  Time.timeScale=4;
  // The lane-following test driver cannot squeeze past the staged alley parking (players steer round
  // it), and the usual route from the garage passes it: take the staged cars away for this check.
  int removedParked=0;foreach(var x in FindObjectsOfType<Transform>().Where(x=>x.name.StartsWith("골목 주차 차량")).ToArray()){Destroy(x.gameObject);removedParked++;}
  Debug.Log("CONSTRUCTION_DAY removed staged alley parking="+removedParked+" (test driver limitation)");
  // road surprises (opening doors, cut-ins, scooters, ambulances) ask the player to react; the test driver cannot
  if(s.surprises){s.surprises.enabled=false;Debug.Log("CONSTRUCTION_DAY road surprises off (test driver limitation)");}
  yield return Garage(true);
  // past the work zone: aim at the lane after the closure, so the route uses the open lane beside it
  var path=s.jobs.nav.hd.paths[lane];HdRoadGraph.RoutePath route=null;
  // The fare carries the taxi past the work zone: a stop pair whose route runs in the open lane
  // beside the closure (pair routes are the ones the editor check proves). If the pickup is out of
  // the route search's reach from the garage road, drive to a staging stop first.
  var hd=s.jobs.nav.hd;var mid=path.Position(path.length*.5f);var jobs=s.jobs;
  Func<HdRoadGraph.RoutePath,bool> beside=r=>r!=null&&!r.edges.Contains(lane)&&r.edges.Exists(e=>{float er;hd.paths[e].Project(mid,out er);return er<5f;});
  // the lane-following test driver cannot squeeze past the staged alley parking (a player steers around it)
  var parked=FindObjectsOfType<Transform>().Where(x=>x.name.StartsWith("골목 주차 차량")).Select(x=>x.position).ToArray();
  Debug.Log("CONSTRUCTION_DAY staged parked cars="+parked.Length);
  Func<HdRoadGraph.RoutePath,bool> alley=r=>r!=null&&parked.Any(p=>{float er;r.path.Project(p,out er);return er<3.5f;});
  float cat;int cur=hd.Nearest(s.taxi.transform.position,s.taxi.transform.forward,out cat);
  var pairs=new System.Collections.Generic.List<(float total,int a,int b,int stage,bool beside)>();
  var fromCur=new float[jobs.stops.Length];for(int i=0;i<jobs.stops.Length;i++){var r=cur>=0?hd.Route(cur,cat,jobs.stops[i].laneEdge,jobs.stops[i].laneAt):null;fromCur[i]=r==null||alley(r)?float.MaxValue:r.path.length;}
  for(int a=0;a<jobs.stops.Length;a++)for(int bb=0;bb<jobs.stops.Length;bb++){
   if(a==bb||jobs.Catalog.IsAdditional(a)||jobs.Catalog.IsAdditional(bb))continue;
   var r=hd.Route(jobs.stops[a].laneEdge,jobs.stops[a].laneAt,jobs.stops[bb].laneEdge,jobs.stops[bb].laneAt);if(r==null||r.edges.Contains(lane)||alley(r))continue;bool near=beside(r);
   float pre=fromCur[a];int st=-1;
   if(pre==float.MaxValue)for(int c=0;c<jobs.stops.Length;c++){if(fromCur[c]==float.MaxValue)continue;var rc=hd.Route(jobs.stops[c].laneEdge,jobs.stops[c].laneAt,jobs.stops[a].laneEdge,jobs.stops[a].laneAt);if(rc!=null&&fromCur[c]+rc.path.length<pre){pre=fromCur[c]+rc.path.length;st=c;}}
   if(pre==float.MaxValue)continue;pairs.Add((pre+r.path.length,a,bb,st,near));
  }
  // fares past the work zone first, shortest first; stops with a waiting passenger are skipped at accept
  pairs.Sort((x,y)=>x.beside!=y.beside?(x.beside?-1:1):x.total.CompareTo(y.total));
  int besidePairs=pairs.FindAll(x=>x.beside).Count;Debug.Log("CONSTRUCTION_DAY fare pairs beside the zone="+besidePairs+" reachable="+pairs.Count);
  int pickA=-1,dropB=-1,stage=-1;bool plannedBeside=false;
  foreach(var cand in pairs){if(s.jobs.StopOccupied(cand.a)||s.jobs.StopOccupied(cand.b)||Time.time<s.jobs.cooldown[cand.a])continue;pickA=cand.a;dropB=cand.b;stage=cand.stage;plannedBeside=cand.beside;break;}
  Check(pickA>=0,"a reachable fare for the day (pickup "+pickA+" drop "+dropB+" stage "+stage+" past the zone="+plannedBeside+")");
  if(stage>=0){jobs.nav.SetHdDestination(jobs.stops[stage].laneEdge,jobs.stops[stage].laneAt);for(int frame=0;frame<30&&jobs.nav.hdRoute==null;frame++)yield return null;
   yield return Leg(driver,"to staging stop "+stage);Check(driver.Arrived,"arrived at staging stop "+stage);}
  var pick=jobs.stops[pickA];var dropStop=jobs.stops[dropB];
  jobs.offers[0]=new JobOffer{pickup=pickA,drop=dropB,fare=6000,seconds=1500,requiredScore=0,distance=jobs.nav.Distance(pick,dropStop),candidateSeed="construction-day"};
  Check(jobs.Accept(0),"accept the fare "+pickA+" -> "+dropB+": "+jobs.message);
  if(!jobs.At(pickA)){for(int frame=0;frame<30&&jobs.nav.hdRoute==null;frame++)yield return null;yield return Leg(driver,"pickup");}
  Check(driver.Arrived||jobs.At(pickA),"arrived at pickup "+pickA);
  bool board=jobs.Interact();
  for(int i=0;i<45&&board&&jobs.trip.State==TripState.ToPickup&&jobs.Behavior!=null;i++){if(jobs.BehaviorChoicesOpen)jobs.RespondBehavior(0);yield return new WaitForSeconds(1);if(jobs.trip.State==TripState.ToPickup&&jobs.Behavior.BoardingReady)jobs.Interact();}
  Check(jobs.trip.State==TripState.OnTrip,"passenger boarded at the curb");
  if(s.business.CabinEnabled&&!s.business.Cabin.MeterOn)s.business.CabinInput(CabinAction.Meter);
  for(int frame=0;frame<30&&jobs.nav.hdRoute==null;frame++)yield return null;
  route=jobs.nav.hdRoute;
  Check(route!=null&&!route.edges.Contains(lane),"delivery route avoids the closed lane ("+(route==null?"none":route.path.length.ToString("F0")+" m")+")");
  Debug.Log("CONSTRUCTION_DAY delivery route beside the zone="+beside(route)+" (planned "+plannedBeside+")");
  bool inLane=false,shot=false;float closest=float.MaxValue;
  var watch=StartCoroutine(WatchSite(path,v=>inLane|=v,d=>closest=Mathf.Min(closest,d),()=>{if(!shot){shot=true;StartCoroutine(Capture("construction-day-pass"));}}));
  var contact=StartCoroutine(ContactWatch());
  var safety=Counters();
  yield return Leg(driver,"delivery past the work zone");
  StopCoroutine(watch);
  Check(driver.Arrived&&Safe(safety),"physical delivery drive (arrived="+driver.Arrived+" safe="+Safe(safety)+")");
  Debug.Log("CONSTRUCTION_DAY passed beside the closed lane="+(closest<6f)+" closest="+(closest==float.MaxValue?"never near":closest.ToString("F1")+" m"));
  Check(!inLane,"taxi never drove inside the closed lane");
  int income=s.business.ledger.Income;
  for(int attempt=0;attempt<40&&jobs.trip.State==TripState.OnTrip;attempt++){jobs.Interact();yield return new WaitForSecondsRealtime(.5f);}
  Check(jobs.trip.State==TripState.Complete&&s.business.ledger.Income>income,"fare paid "+(s.business.ledger.Income-income)+" at drop "+dropB+(jobs.trip.State==TripState.Complete?"":" (state="+jobs.trip.State+" at="+jobs.At(dropB)+" message="+jobs.message+")"));
  yield return new WaitForSecondsRealtime(1.1f);var receipt=s.GetComponent<RideCompletionPanel>();if(receipt&&receipt.Open)receipt.Close();
  if(Time.timeScale==0)Time.timeScale=4;
  // a fare that never ran beside the closure: drive past the work zone in the open lane before heading home
  if(closest>=6f){
   bool reached=false;yield return DriveBy(lane,path,driver,v=>inLane|=v,d=>closest=Mathf.Min(closest,d),()=>{if(!shot){shot=true;StartCoroutine(Capture("construction-day-pass"));}},v=>reached=v);
   Check(reached,"drive past the work zone in the open lane");
   Check(!inLane,"taxi never drove inside the closed lane on the drive past");
   Debug.Log("CONSTRUCTION_DAY drive past closest="+closest.ToString("F1")+" m");
  }
  Check(closest<6f,"taxi drove beside the closed lane during the day");
  // home: guidance to the garage road, then the driveway into the bay
  var approach=HomeGarage.Approach(map);
  Check(s.services.GuideAfterTrip(2),"guidance to the garage");
  for(int frame=0;frame<30&&s.jobs.nav.hdRoute==null;frame++)yield return null;
  if(s.jobs.nav.hdRoute==null){
   // home is out of the route search reach from here: stage via the stop that reaches both
   float hat;int here=hd.Nearest(s.taxi.transform.position,s.taxi.transform.forward,out hat);int homeStage=-1;float homeBest=float.MaxValue;
   for(int c=0;c<jobs.stops.Length;c++){var r1=hd.Route(here,hat,jobs.stops[c].laneEdge,jobs.stops[c].laneAt);if(r1==null)continue;var r2=hd.Route(jobs.stops[c].laneEdge,jobs.stops[c].laneAt,approach.laneEdge,approach.laneAt);if(r2==null)continue;if(r1.path.length+r2.path.length<homeBest){homeBest=r1.path.length+r2.path.length;homeStage=c;}}
   Check(homeStage>=0,"a staged way home exists");
   jobs.nav.SetHdDestination(jobs.stops[homeStage].laneEdge,jobs.stops[homeStage].laneAt);for(int frame=0;frame<30&&jobs.nav.hdRoute==null;frame++)yield return null;
   yield return Leg(driver,"home staging stop "+homeStage);Check(driver.Arrived,"arrived at home staging stop");
   Check(s.services.GuideAfterTrip(2),"guidance to the garage after staging");for(int frame=0;frame<30&&s.jobs.nav.hdRoute==null;frame++)yield return null;
  }
  float err,progress=s.jobs.nav.ProjectVehicle(out err);float roadDistance=s.jobs.nav.hdRoute.path.length-progress-6;
  if(roadDistance>1){yield return Leg(driver,"home approach",()=>{float e2;return s.jobs.nav.hdRoute==null?1:s.jobs.nav.hdRoute.path.length-s.jobs.nav.ProjectVehicle(out e2)-6;});Check(driver.Arrived,"home approach arrived");}
  Check(Vector3.Distance(s.taxi.body.position,approach.Kerb)<10,"at the driveway handoff");
  yield return Garage(false);
  StopCoroutine(contact);
  Check(s.services.AtEndDayHub(),"taxi in the home bay");
  Check(s.jobs.Interact(),"F clocks off at home: "+b.notice);
  for(int frame=0;frame<600&&!b.ShowingSummary;frame++)yield return null;
  Check(b.ShowingSummary&&b.ledger.Last.conditionRecorded&&b.ledger.Last.conditionKind==(int)DailyConditionKind.Construction,"settlement records the construction day");
  Debug.Log("CONSTRUCTION_DAY settled rides="+b.ledger.Last.rides+" income="+b.ledger.Income);
  yield return Capture("construction-day-settlement");
  Time.timeScale=1;
  Check(day==3?b.BeginContinuousCareer():b.NextDay(),"next day");yield return Frames(3);
  if(b.DayCondition!=DailyConditionKind.Construction)Check(!map.hdEdges[lane].ClosedForConstruction&&ConstructionZoneProps.Count(s.world.transform)==0,"next day ("+b.DayCondition+") reopens the lane and removes the props");
  Debug.Log("CONSTRUCTION_DAY staged alley parking at end="+FindObjectsOfType<Transform>().Count(x=>x.name.StartsWith("골목 주차 차량")));
  done=true;Debug.Log("CONSTRUCTION_DAY_DRIVE_OK checks="+checks+" site="+site+" "+info.road+"/"+info.place+" day="+day);Application.Quit(0);
 }
 (int col,int red,int brake,int law) Counters(){return (s.manners.collisionEvents,s.manners.redEvents,s.manners.brakeEvents,s.law.ledger.Events.Length);}
 bool Safe((int col,int red,int brake,int law) c){var ev=s.law.ledger.Events;int d=0;for(int i=c.law;i<ev.Length;i++)d+=ev[i].Deduction;return s.manners.collisionEvents==c.col&&s.manners.redEvents==c.red&&s.manners.brakeEvents==c.brake&&d==0;}
 // The lane-following test driver stops for any car ahead; a traffic car waiting in the junction for
 // the taxi is a standoff a player resolves by driving round it. Take the stopped cars near the taxi
 // away (logged) so the drive can go on.
 // a leg with the standoff handling; the yield override ends with the leg
 IEnumerator Leg(LiveTrafficValidationTest d,string name,Func<float> limit=null){
  yield return d.Drive(name,limit==null?0:limit());
  for(int retry=1;retry<=3&&!d.Arrived&&ClearDeadlock()>0;retry++)yield return d.Drive(name+" resume "+retry,limit==null?0:limit());
  d.yieldOverride=null;
 }
 int ClearDeadlock(){
  var taxi=s.taxi.transform.position;int removed=0;{var dd=GetComponent<LiveTrafficValidationTest>();Debug.Log("CONSTRUCTION_DAY standoff: taxi at="+taxi.ToString("F1")+" fwd="+s.taxi.transform.forward.ToString("F2")+" hold="+(dd?dd.lastHold:"?"));}
  foreach(var car in s.traffic.cars.ToArray()){if(!car||!car.isActiveAndEnabled||car.speed>.1f||car.waitingForSignal||Vector3.Distance(car.transform.position,taxi)>30)continue;Debug.Log("CONSTRUCTION_DAY standoff: recycled "+car.name+" junction="+car.waitingForJunction+" obstacle="+car.blockedName+" at="+car.transform.position.ToString("F1"));car.Recycle();removed++;}
  var driver=GetComponent<LiveTrafficValidationTest>();
  if(removed>0&&driver){var j=s.traffic.junctions.OrderBy(x=>Vector3.Distance(x.center,taxi)).FirstOrDefault();if(j!=null&&Vector3.Distance(j.center,taxi)<40){driver.yieldOverride=j.name;Debug.Log("CONSTRUCTION_DAY standoff: taxi stops yielding at "+j.name+" (signal still applies)");}}
  return removed;
 }
 IEnumerator ContactWatch(){
  int seen=s.manners.collisionEvents;
  while(true){if(s.manners.collisionEvents!=seen){seen=s.manners.collisionEvents;Debug.Log("CONSTRUCTION_DAY contact at="+s.taxi.body.position.ToString("F1")+" "+s.manners.collisionDiagnostic+" event="+s.manners.lastEvent);}yield return new WaitForFixedUpdate();}
 }
 // Navigation to the open lane beside the closure (its end, or just into the lane after it), staged
 // via a stop when the route search does not reach it from here.
 IEnumerator DriveBy(int lane,AssistedRoadNetwork.Path path,LiveTrafficValidationTest driver,Action<bool> inside,Action<float> distance,Action near,Action<bool> reached){
  reached(false);var hd=s.jobs.nav.hd;var map=s.world.map;var jobs=s.jobs;
  var mid=path.Position(path.length*.5f);var t=path.Tangent(path.length*.5f);t.y=0;t.Normalize();
  // open lanes beside the closure (a plain lane or the lane change that carries traffic round it)
  var opens=new System.Collections.Generic.List<(int e,float d)>();
  for(int e=0;e<hd.edges.Length;e++){if(e==lane||hd.edges[e].disabled||hd.paths[e]==null||map.hdEdges[e].ClosedForConstruction)continue;float er;float a=hd.paths[e].Project(mid,out er);if(er<1.5f||er>6f)continue;var te=hd.paths[e].Tangent(a);te.y=0;if(Vector3.Dot(te.normalized,t)>.9f)opens.Add((e,Mathf.Abs(er-3.3f)));}
  opens.Sort((x,y)=>x.d.CompareTo(y.d));
  Check(opens.Count>0,"open lane beside the closure");
  float cat;int cur=hd.Nearest(s.taxi.transform.position,s.taxi.transform.forward,out cat);
  int open=-1,pick=-1,stage=-1;var targets=new System.Collections.Generic.List<(int e,float at)>();
  foreach(var o in opens){
   open=o.e;targets.Clear();targets.Add((open,hd.paths[open].length-2));targets.Add((open,hd.paths[open].length*.8f));
   if(hd.edges[open].next!=null)foreach(int n in hd.edges[open].next)if(n>=0&&hd.paths[n]!=null&&!map.hdEdges[n].ClosedForConstruction)targets.Add((n,Mathf.Min(10,hd.paths[n].length-1)));
   int o2=open;Func<HdRoadGraph.RoutePath,bool> good=r=>r!=null&&r.edges.Contains(o2)&&!r.edges.Contains(lane);
   for(int k=0;k<targets.Count&&pick<0;k++){var r=hd.Route(cur,cat,targets[k].e,targets[k].at);if(good(r))pick=k;}
   for(int k=0;k<targets.Count&&pick<0;k++){
    float best=float.MaxValue;
    for(int c=0;c<jobs.stops.Length;c++){var r1=hd.Route(cur,cat,jobs.stops[c].laneEdge,jobs.stops[c].laneAt);if(r1==null||r1.edges.Contains(lane))continue;var r2=hd.Route(jobs.stops[c].laneEdge,jobs.stops[c].laneAt,targets[k].e,targets[k].at);if(!good(r2))continue;if(r1.path.length+r2.path.length<best){best=r1.path.length+r2.path.length;stage=c;}}
    if(stage>=0)pick=k;
   }
   if(pick>=0)break;
  }
  Debug.Log("CONSTRUCTION_DAY drive past open="+hd.edges[open].id+" target="+(pick<0?"none":hd.edges[targets[pick].e].id+"@"+targets[pick].at.ToString("F0"))+" stage="+stage);
  if(pick<0)yield break;
  var watch=StartCoroutine(WatchSite(path,inside,distance,near));
  if(stage>=0){jobs.nav.SetHdDestination(jobs.stops[stage].laneEdge,jobs.stops[stage].laneAt);for(int f=0;f<30&&jobs.nav.hdRoute==null;f++)yield return null;
   var c0=Counters();yield return Leg(driver,"drive-by staging stop "+stage);
   Check(driver.Arrived&&Safe(c0),"arrived at drive-by staging stop "+stage);}
  jobs.nav.SetHdDestination(targets[pick].e,targets[pick].at);for(int f=0;f<30&&jobs.nav.hdRoute==null;f++)yield return null;
  Check(jobs.nav.hdRoute!=null&&!jobs.nav.hdRoute.edges.Contains(lane),"drive-past route avoids the closed lane");
  var c1=Counters();yield return Leg(driver,"drive past the work zone");
  StopCoroutine(watch);
  Check(Safe(c1),"drive past the work zone without contact or penalty");
  reached(driver.Arrived);
 }
 static string HierarchyPath(Transform t){var p=t.name;for(var x=t.parent;x!=null;x=x.parent)p=x.name+"/"+p;return p;}
 IEnumerator WatchSite(AssistedRoadNetwork.Path lane,Action<bool> inside,Action<float> distance,Action near){
  while(true){
   var p=s.taxi.body.position;float e;float at=lane.Project(p,out e);
   // fully coned stretch only: the 15 m entry taper and 6 m end taper are where the merge out happens
   if(at>15&&at<lane.length-6){inside(e<1.2f);distance(e);if(e<6)near();}
   yield return new WaitForFixedUpdate();
  }
 }
 IEnumerator Garage(bool leave){
  var map=s.world.map;var route=leave?HomeGarage.ExitPath(map):HomeGarage.EntryPath(map);
  var points=new System.Collections.Generic.List<Vector3>{s.taxi.body.position};points.AddRange(route);
  var helper=gameObject.AddComponent<FuelStationProbe>();helper.externallyDriven=true;helper.session=s;
  int collisions=s.manners.collisionEvents;
  yield return helper.Drive(points,leave?"garage exit":"garage entry");
  Check(helper.Passed&&s.manners.collisionEvents==collisions,(leave?"garage exit":"garage entry")+" physical drive without contact");
  Destroy(helper);
 }
 IEnumerator RunFatherStory(BusinessProgress b){
  if(FatherStoryReload){
   Check(!b.ResumeBlocked&&b.ledger.Day==2&&b.ShowingSummary,"second day restores from the saved slot");
   Check(b.Story.introSeen&&b.Story.FoundNotebook&&b.Story.HasPage(3),"intro and notebook flags restored");
   Check(b.WallMemoChoice=="none"&&b.Story.answers.Count==1&&b.Story.answers[0].choice==1,"wall memo and passenger answer persist");
   Check(b.BeginNextCampaignDay()&&b.preparing,"third shift prepares from the existing slot");
   b.ContinueFromMenu();Check(!b.preparing&&!b.Intro,"continuing existing career does not play intro");
   Pose(s.services.ParkingStop.Kerb,s.services.ParkingStop.Direction);
   Check(b.RequestEndDay(),"third shift can end from home");
   while(!b.ShowingSummary)yield return null;
   Check(b.WallMemoPrompt&&b.ChooseCareerGoal("home")&&!b.WallMemoPrompt,"day three prompts again and accepts a different wall memo");
   done=true;Debug.Log("FATHER_STORY_PLAYER_OK checks="+checks);Application.Quit(0);yield break;
  }
  Check(b.StoryEnabled&&b.preparing&&!b.Story.introSeen&&b.SavePath==FatherStorySavePath,"fresh isolated Eungye career awaits intro");
  Check(Mathf.Approximately(IntroCutscene.DurationSeconds,25)&&IntroCutscene.CutCount==4,"intro has four cuts in 25 seconds");
  // Recreate the backbuffer before capturing the initially hidden test window.
  Screen.SetResolution(1280,720,FullScreenMode.Windowed);
  yield return new WaitForSecondsRealtime(.6f);
  DrivingSettings.Current.cabinAssist=false;
  s.taxi.body.detectCollisions=false;s.taxi.body.useGravity=false;s.taxi.enabled=false;
  foreach(var car in s.traffic.cars)if(car)car.gameObject.SetActive(false);
  PersonalRoomHUD.OpenPreparationMemo(b);
  Check(b.RoomOpen&&b.preparing&&b.WallMemoChoice=="","goal card opens the unselected morning memo");
  b.RoomOpen=false;
  b.ContinueFromMenu();
  var tyres=s.taxi.transform.Cast<Transform>().Where(t=>t.name=="Tyre visual").ToArray();
  bool parkedWheels=tyres.Length==4&&s.taxi.wheels.All(w=>tyres.Any(t=>Vector3.Distance(t.position,w.transform.position)<.01f));
  Debug.Log("FIRST_DEPARTURE memo="+b.RoomOpen+" parkedWheels="+parkedWheels);
  Check(b.RoomOpen&&b.preparing&&!b.Intro&&Time.timeScale==0,"start opens the morning memo before the first intro");
  Check(parkedWheels,"four visible tyres occupy their parked axles before physics starts");
  yield return Capture("preparation-wall-memo");
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"-wallMemoPointerCheck")>=0){
   foreach(var goal in new[]{"car","none","home"}){
    PersonalRoomHUD.OpenPreparationMemo(b);
    yield return Frames(2);
    Debug.Log("WALL_MEMO_AWAIT "+goal);
    float deadline=Time.realtimeSinceStartup+30;
    while(b.RoomOpen&&Time.realtimeSinceStartup<deadline)yield return null;
    Check(!b.RoomOpen&&b.WallMemoChoice==goal&&b.ledger.Account.CareerGoal==goal,"wall pointer selects "+goal);
   }
   foreach(int width in new[]{1280,1600,1920}){
    float h=width*9f/16;
    Rect chase=DriveNotifications.NoticeBounds(width,h,false),cockpit=DriveNotifications.NoticeBounds(width,h,true);
    Check(Mathf.Approximately(chase.x,cockpit.x)&&cockpit.x<width*.05f&&cockpit.yMax<h-282*UiReadability.HudScale(width,h),"camera switch keeps feed left and clear of mirror "+width);
   }
   done=true;Debug.Log("WALL_MEMO_POINTER_OK");Application.Quit(0);yield break;
  }
  Check(b.ChooseCareerGoal("home")&&b.WallMemoChoice=="home"&&!b.RoomOpen&&b.preparing,"morning memo saves the home goal and returns to preparation");
  yield return Capture("preparation-selected-goal");
  float startIntro=Time.realtimeSinceStartup;
  b.ContinueFromMenu();Check(b.Intro&&b.Intro.IsPlaying&&!b.Intro.IsReplay&&b.Intro.CurrentCut==0,"first career opens first intro cut");
  float floorY=s.services.ParkingStop.Kerb.y+HomeGarage.FloorTop;
  Check(tyres.All(t=>Mathf.Abs(t.position.y-s.taxi.wheels[0].radius-floorY)<.01f),"garage intro tyres rest on the visible floor");
  int cuts=0;
  int shotMask=0;
  while(b.Intro.IsPlaying){int c=b.Intro.CurrentCut;cuts|=1<<c;if((shotMask&(1<<c))==0&&b.Intro.CutElapsed>4.4f){shotMask|=1<<c;yield return Capture("intro-cut-"+(c+1));continue;}yield return null;}
  Check(cuts==15&&Time.realtimeSinceStartup-startIntro<=30,"uncut intro plays all four cuts within 30 seconds");
  Check(!b.preparing&&b.Story.introSeen&&s.drivingCamera.FirstPerson&&s.services.AtEndDayHub(),"intro ends in home cockpit ready for the first call");
  Check(b.FirstDriveFrame!=null,"first-day cockpit photo saved for the goal comparison");
  yield return null;
  Check(b.Story.firstVacancy&&s.jobs.offers[0]!=null,"first call automatically available");
  var roof=s.taxi.transform.Find("Taxi exterior").GetComponentsInChildren<TextMesh>().Where(t=>t.name.StartsWith("TAXI ")).ToArray();
  Check(roof.Length==2&&roof.All(t=>t.text=="TAXI"),"vacant taxi keeps TAXI on both faces of the roof sign");
  s.drivingCamera.SetFirstPerson(false);
  yield return Capture("vacant-taxi-roof");
  s.drivingCamera.SetFirstPerson(true);
  var jobs=s.jobs;var pick=jobs.stops[0];var drop=jobs.stops[3];
  jobs.ForcedPassengerType=PassengerType.General;jobs.ForcedRideCase=DrunkRideCase.Normal;
  Pose(pick.Kerb,pick.Direction);
  jobs.offers[0]=new JobOffer{pickup=0,drop=3,fare=6000,seconds=300,requiredScore=60,distance=jobs.nav.Distance(pick,drop),candidateSeed="father-first"};
  Check(jobs.Accept(0)&&jobs.Interact()&&jobs.trip.State==TripState.OnTrip,"first passenger boards");
  yield return null;
  Check(roof.All(t=>t.text=="TAXI"),"occupied taxi keeps TAXI on both faces of the roof sign");
  Check(b.notice.Contains("미터기")&&b.CabinInput(CabinAction.Meter)&&b.Cabin.MeterOn,"first passenger prompts J and meter starts");
  Pose(drop.Kerb,drop.Direction);Check(jobs.Interact()&&!jobs.Active,"first passenger alights");
  Check(b.Story.FoundNotebook&&b.notice.Contains("수첩")&&!b.Story.HasPage(1)&&!b.Story.HasPage(2),"first ride discovers notebook with later condition pages locked");
  yield return Frames(2);s.GetComponent<RideCompletionPanel>().Close();b.CabinInput(CabinAction.Meter);
  Pose(s.services.ParkingStop.Kerb,s.services.ParkingStop.Direction);
  yield return CaptureScoreCard();
  Check(b.OpenDrivingLogbook()&&b.LogbookOpen&&s.paused&&Time.timeScale==0,"HUD opens discovered notebook and pauses driving");
  yield return Capture("driver-notebook-open");
  b.LogbookOpen=false;
  Check(!s.paused&&Time.timeScale==1,"closing HUD notebook resumes driving");
  Check(b.RequestEndDay(),"first shift ends from home");
  while(!b.ShowingSummary)yield return null;
  Check(b.Story.HasPage(3)&&b.ledger.Account.Expense(1,"home-rent")>0&&b.StoryMonologue.Contains("월세"),"lawful first day opens page four and records rent");
  Check(!b.WallMemoPrompt&&b.ChooseCareerGoal("none")&&!b.WallMemoPrompt,"first night can replace the morning memo");
  Check(b.PlayIntroAgain()&&b.Intro.IsReplay,"menu can replay the opening");
  b.Intro.Skip();yield return null;
  Check(b.ShowingSummary&&b.Story.introSeen&&!b.Intro.IsPlaying,"skip returns to the same career state");
  Check(b.BeginNextCampaignDay(),"day two preparation opens · state="+b.ledger.State+", fullMap="+s.FullMapOpen+", save="+b.saveStatus);yield return Frames(3);
  b.ContinueFromMenu();Check(!b.preparing&&!b.Intro.IsPlaying,"first intro does not repeat on the next day");
  jobs.ForcedRideCase=DrunkRideCase.Random;jobs.ForcedPassengerType=PassengerType.Talkative;
  Pose(pick.Kerb,pick.Direction);
  jobs.offers[0]=new JobOffer{pickup=0,drop=3,fare=6000,seconds=300,requiredScore=60,distance=jobs.nav.Distance(pick,drop),candidateSeed="father-talk"};
  Check(jobs.Accept(0)&&jobs.Interact()&&jobs.trip.State==TripState.OnTrip,"talkative passenger boards on day two");
  Check(b.Story.Pending(s.law.tripId)&&!string.IsNullOrEmpty(b.Story.Question()),"day-two question is authored and bound to trip");
  yield return Frames(2);s.requests.AdvanceSafeStop(2.1f);
  if(s.requests.HasPendingChoice){s.requests.Choose(PassengerReply.Defer);yield return Frames(2);}
  if(jobs.BehaviorChoicesOpen){jobs.RespondBehavior(0);yield return Frames(2);}
  Check(b.AnswerStory(1)&&b.StorySatisfaction==1&&!b.AnswerStory(0),"one optional answer grants S+1");
  b.CabinInput(CabinAction.Meter);Pose(drop.Kerb,drop.Direction);Check(jobs.Interact()&&!jobs.Active,"talkative ride completes");
  yield return Frames(2);s.GetComponent<RideCompletionPanel>().Close();b.CabinInput(CabinAction.Meter);
  Pose(s.services.ParkingStop.Kerb,s.services.ParkingStop.Direction);
  Check(b.RequestEndDay(),"day two ends from home");
  while(!b.ShowingSummary)yield return null;
  var saved=BusinessProgress.ParseCheckpoint(File.ReadAllText(b.SavePath));
  Check(saved.version==CampaignCheckpoint.CurrentVersion&&saved.story.answers.Count==1&&saved.story.FoundNotebook,"current checkpoint has narrative progress");
  done=true;Debug.Log("FATHER_STORY_PLAYER_OK checks="+checks);Application.Quit(0);
 }
 void CaptureGarageView(string name,Vector3 position,Vector3 lookAt){
  var camera=new GameObject("Home garage inspection camera").AddComponent<Camera>();
  var texture=new RenderTexture(960,540,24);
  var pixels=new Texture2D(960,540,TextureFormat.RGB24,false);
  var previous=RenderTexture.active;
  try{
   camera.enabled=false;
   camera.transform.position=position;
   camera.transform.LookAt(lookAt);
   camera.nearClipPlane=.15f;
   camera.targetTexture=texture;
   camera.Render();
   RenderTexture.active=texture;
   pixels.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0);
   pixels.Apply();
   File.WriteAllBytes(Path.Combine(output,name+".png"),pixels.EncodeToPNG());
  }finally{
   camera.targetTexture=null;
   RenderTexture.active=previous;
   texture.Release();
   Destroy(texture);
   Destroy(pixels);
   Destroy(camera.gameObject);
  }
 }
 IEnumerator CheckTaxiAudio(){
  var settings=DrivingSettings.Current;
  bool oldIndicator=settings.indicatorSound,oldEngine=settings.engineSound;
  var body=s.taxi.body;var position=body.position;var velocity=body.velocity;var constraints=body.constraints;
  var sources=s.GetComponents<AudioSource>();
  var engine=sources.Single(a=>a.clip&&a.clip.name=="Engine");
  var road=sources.Single(a=>a.clip&&a.clip.name=="Road");
  var relay=sources.Single(a=>a.clip&&a.clip.name.StartsWith("Indicator"));
  Check(!sources.Any(a=>a.clip&&a.clip.name=="Brake"),"no separate brake source");
  try{
   settings.engineSound=settings.indicatorSound=true;
   body.velocity=s.taxi.transform.forward*12.5f;
   yield return new WaitForSecondsRealtime(.6f);
   float fastPitch=engine.pitch,fastLevel=engine.volume,rollingLevel=road.volume;
   body.velocity=Vector3.zero;
   body.constraints=RigidbodyConstraints.FreezeAll;
   float settleDeadline=Time.realtimeSinceStartup+3;
   do{yield return new WaitForEndOfFrame();}while(road.isPlaying&&Time.realtimeSinceStartup<settleDeadline);
   Debug.Log("TAXI_ENGINE_MIX fastPitch="+fastPitch+" fastLevel="+fastLevel+" restPitch="+engine.pitch+" restLevel="+engine.volume);
   // Geared, quiet sedan: 45 km/h holds ~1,900 rpm against an 800 rpm idle (pitch about +.15, level +.05).
   Check(fastPitch>engine.pitch+.08f&&fastLevel>engine.volume+.025f,"45 km/h to standstill lowers engine pitch and level");
   Debug.Log("TAXI_ROAD_MIX cruise="+rollingLevel+" rest="+road.volume+" pitch="+road.pitch+" speed="+s.taxi.Speed);
   Check(rollingLevel>.12f&&road.volume==0&&!road.isPlaying&&Mathf.Approximately(road.pitch,1),"rolling sound fades at rest without changing pitch");
   settings.engineSound=false;
   yield return new WaitForEndOfFrame();
   Check(!engine.isPlaying&&!road.isPlaying,"drive switch mutes both recorded layers");
   settings.engineSound=true;
   foreach(int mode in new[]{-1,1,0}){
    s.signals.Clear();
    if(mode==0)s.signals.ToggleHazards();else s.signals.Toggle(mode);
    bool on=false,off=false;
    float deadline=Time.realtimeSinceStartup+3;
    while(!off&&Time.realtimeSinceStartup<deadline){
     yield return new WaitForEndOfFrame();
     if(s.signals.Lit&&relay.clip.name=="IndicatorOn")on=true;
     if(on&&!s.signals.Lit&&relay.clip.name=="IndicatorOff")off=true;
    }
    Check(on&&off,"relay follows illuminated and dark lamp phases mode="+mode);
   }
   settings.indicatorSound=false;
   yield return new WaitForSecondsRealtime(.9f);
   Check(!relay.isPlaying,"muted indicator stops");
  }finally{
   settings.engineSound=oldEngine;settings.indicatorSound=oldIndicator;
   s.signals.Clear();body.constraints=constraints;body.position=position;body.velocity=velocity;Physics.SyncTransforms();
  }
 }
 IEnumerator RunWorkshopParts(BusinessProgress business){
  var services=s.services;
  Check(business.SavePath==CampaignPath&&business.SupportsCareer,"isolated single workshop fixture");
  business.ContinueFromMenu();yield return Frames(3);
  s.taxi.body.useGravity=false;s.taxi.body.detectCollisions=false;s.taxi.enabled=false;
  Check(!services.OpenWorkshopShop(),"remote workshop browsing rejected");
  Check(s.GetComponent<FullMapOverlay>().Places().Any(p=>p.capabilityLabel!=null&&p.capabilityLabel.Contains("부품")),"parts counter visible on map");
  var shop=services.Workshops[0];Pose(shop.repair,shop.direction);
  Check(s.jobs.Interact()&&services.OpenWorkshopShop(),"F opens physical workshop and catalog");
  foreach(var part in WorkshopPart.All)Check(Resources.Load<Texture2D>("WorkshopParts/"+part.id),"packaged icon "+part.id);
  int startCash=business.ledger.Account.Cash;
  Check(business.ChangeWorkshopPart("eco-filter",WorkshopPartAction.Buy)
   &&!business.ChangeWorkshopPart("eco-filter",WorkshopPartAction.Buy)
   &&business.ledger.Account.Cash==startCash-6000,"purchase and duplicate debit protection");
  Check(!business.ChangeWorkshopPart("comfort-damper",WorkshopPartAction.Buy),"insufficient balance blocks extra part");
  Check(business.ledger.RecordFare("workshop-probe-fare",30000),"funds available from fixture fare");
  float fuel=business.ledger.Account.Fuel;
  business.ledger.Account.Consume(0,1000);float normal=fuel-business.ledger.Account.Fuel;
  Check(business.ChangeWorkshopPart("eco-filter",WorkshopPartAction.Equip),"filter installed");
  fuel=business.ledger.Account.Fuel;business.ledger.Account.Consume(0,1000);
  Check(Mathf.Abs(fuel-business.ledger.Account.Fuel-.9f*normal)<.0001f,"active car consumes calibrated distance fuel");
  foreach(var part in new[]{WorkshopPart.Stripe,WorkshopPart.Spoiler,WorkshopPart.Damper})
   Check(business.ChangeWorkshopPart(part.id,WorkshopPartAction.Buy)&&business.ChangeWorkshopPart(part.id,WorkshopPartAction.Equip),"purchase and equip "+part.id);
  Check(!VehicleCatalog.HarshMotion(business.ActiveRideComfort,4.8f,8,false),"installed damper changes motion threshold");
  var visual=s.taxi.transform.Find("Taxi exterior");
  Check(visual.Find("Cream double stripe").gameObject.activeSelf&&visual.Find("Touring spoiler").gameObject.activeSelf,"both accessories on the player taxi");
  var saved=BusinessProgress.ParseCheckpoint(File.ReadAllText(business.SavePath));
  var restored=EconomyLedger.RestoreCampaign(saved.days,saved.account);
  Check(WorkshopPart.All.All(p=>restored.Account.OwnsPart(p)&&p.Fitted(restored.Account.ActiveVehicle)),"saved inventory and equipped parts restore");
  if(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null){
   yield return Capture("workshop-parts-equipped");
   var taxi=s.taxi.transform;
   CaptureGarageView("workshop-parts-exterior",taxi.TransformPoint(new Vector3(4.3f,2.5f,-4.1f)),taxi.TransformPoint(new Vector3(0,.65f,0)));
  }
  Check(business.ChangeWorkshopPart("touring-spoiler",WorkshopPartAction.Remove)&&!visual.Find("Touring spoiler").gameObject.activeSelf
   &&business.ledger.Account.OwnsPart(WorkshopPart.Spoiler),"storing hides the accessory without removing ownership");
  services.Close();
  Check(!business.ChangeWorkshopPart("touring-spoiler",WorkshopPartAction.Equip),"closed shop blocks fitting");
  string report=Path.GetFullPath(PartsReport);Directory.CreateDirectory(Path.GetDirectoryName(report));
  File.WriteAllText(report,"{\"passed\":true,\"checks\":"+checks+"}");
  done=true;Debug.Log("WORKSHOP_PARTS_PLAYER_OK checks="+checks);Application.Quit(0);
 }
 IEnumerator RunFacilityArt(BusinessProgress business){
  var services=s.services;
  Check(business.SavePath==CampaignPath&&services.HasHomeBase,"isolated single career for facility art");
  foreach(var key in new[]{"diner","fuel","wash","workshop","rest","parking","garage","room","pork","stew","soup"})
   Check(FacilityArt.Texture(key)!=null,"packaged texture "+key);
  business.ContinueFromMenu();yield return Frames(3);
  s.taxi.body.useGravity=false;s.taxi.body.detectCollisions=false;s.taxi.enabled=false;
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"-refreshmentCheck")>=0){
   CheckRefreshmentShops(business);
   yield return CaptureStorefronts();
   done=true;Debug.Log("REFRESHMENT_PLAYER_OK checks="+checks);Application.Quit(0);yield break;
  }
  var profilePath=ContentTuningRuntime.Argument("-facilityProfile");
  if(!string.IsNullOrEmpty(profilePath)){
   ContentTuningRuntime.LoadActivePath(profilePath);
   Check(ContentTuningRuntime.HasOverride,"editor profile loaded");
   Check(KoreanText.Stop("국도42 승하차 1 반대편")=="시험도로 반대편","edited stop name and direction");
   Check(!ContentTuning.Flag("display.sound.horn",true)&&ContentTuning.Flag("display.sound.rain",false),"independent profile sound flags");
   Check(FacilityArt.Texture("diner").name=="rest"&&FacilityArt.Texture("pork").name=="soup","editor background and menu images");
   var rider=PassengerBehaviorState.Create("editor-test",PassengerType.General);
   rider.RequestSetpoint(20);rider.Board();
   Check(rider.CabinRequestLine.Contains("시험 20도")&&rider.ObserveCabin(false,20)&&rider.TraitSatisfactionDelta==7,"edited passenger line and reward");
   Check(services.MealName=="시험 정식","edited menu caption");
  }
  var meal=services.MealParkingStop;
  Pose(meal.Kerb,meal.Direction);services.Toggle();
  Check(services.open,"restaurant popup opens");yield return Capture("diner-popup");
  Check(services.open&&services.RequestAction(1)&&services.InteriorFor(services.LocalActions[0],services.pending)=="diner","restaurant opens at parking bay");
  int cash=business.ledger.Account.Cash;
  for(int i=0;i<3;i++)Check(services.SelectMeal(i)&&services.SelectedMeal==i&&business.ledger.Account.Cash==cash,"meal card selection "+i);
  yield return Capture("meal-selected");
  services.ConfirmAction(false);
  Check(services.pending<0&&business.ledger.Account.Cash==cash,"cancel meal quote without charge");
  Check(services.RequestAction(1)&&services.ConfirmAction(true)&&business.ledger.Account.Cash==cash-3000,"meal charges exactly once");
  {var overlay=s.GetComponent<FullMapOverlay>();var cafe=overlay.Places().FirstOrDefault(p=>p.capabilityLabel==Refreshment.For(Refreshment.Coffee).Shop);
   Check(cafe!=null&&cafe.glyph==20,"americano cafe uses the cafe map icon");
   if(overlay.Open()){yield return Frames(3);yield return Capture("map-cafe-icon");overlay.Close();}}
  var pump=services.Stations[0];Pose(pump.pump,pump.direction);services.Toggle();
  Check(services.open&&services.InteriorFor(services.LocalActions[0],-1)=="fuel","fuel bay interior");
  Check(services.RequestAction(4)&&services.InteriorFor(services.LocalActions[0],services.pending)=="wash","wash quote changes interior");
  yield return Capture("wash");services.ConfirmAction(false);services.Close();
  var shop=services.Workshops[0];Pose(shop.repair,shop.direction);services.Toggle();
  Check(services.open&&services.InteriorFor(services.LocalActions[0],-1)=="workshop","repair bay interior");
  services.Close();
  var rest=services.RestArea;Pose(rest.pump,rest.direction);services.Toggle();
  Check(services.open&&services.InteriorFor(services.LocalActions[0],-1)=="rest","rest area interior");
  services.Close();
  var home=services.ParkingStop;Pose(home.Kerb,home.Direction);services.Toggle();
  Check(services.open&&services.InteriorFor(services.LocalActions[0],-1)=="garage","home garage interior");
  services.Close();
  Check(business.ledger.RecordFare("facility-art-fixture",20000),"fixture funds for room layers");
  Check(business.RequestEndDay(),"home reaches settlement");
  while(!business.ShowingSummary)yield return null;
  business.RoomOpen=true;
  Check(business.ChangeRoom("buy","lamp",0)&&business.ChangeRoom("buy","rug",0),"place purchased lamp and rug on approved room");
  yield return Capture("room-furnished");
  done=true;Debug.Log("FACILITY_ART_PLAYER_OK checks="+checks);Application.Quit(0);
 }
 void CheckRefreshmentShops(BusinessProgress business){
  var services=s.services;var shops=services.RefreshmentShops;
  Check(shops.Count==2&&Vector3.Distance(shops[0].Stop.Kerb,shops[1].Stop.Kerb)>100,"two distinct campaign shop locations");
  Check(business.ledger.RecordFare("shop-fixture",10000),"fund isolated shop test");
  business.ledger.Driver.satiety=35;business.ledger.Driver.fatigue=55;
  var map=s.GetComponent<FullMapOverlay>();
  // 2026-11-24: shop pockets are shop-only. No passenger waits there and no call starts or ends there.
  foreach(var shop in shops)Check(s.jobs.ShopOnly(shop.StopIndex)&&!s.jobs.HasWaitingPassenger(shop.StopIndex),"no passenger waits at the shop pocket "+shop.Item.Shop);
  Check(s.jobs.offers.Any(o=>o!=null)&&!s.jobs.offers.Any(o=>o!=null&&(s.jobs.ShopOnly(o.pickup)||s.jobs.ShopOnly(o.drop))),"calls avoid the shop pockets");
  Check(Enumerable.Range(0,s.jobs.stops.Length).Count(i=>s.jobs.ShopOnly(i))==2,"exactly two shop-only pockets");
  foreach(var shop in shops){
   var item=shop.Item;var stop=shop.Stop;
   Check(map.Open(),"open map");
   var place=map.Places().Single(p=>p.name==item.Shop);
   Check(map.SelectPlace(place)&&map.PreviewPointCount>1,"preview shop "+item.Shop);
   Check(map.ShowFacilityPlanner(Refreshment.Snack),"open snack and coffee planner");
   var option=services.FacilityOptions(Refreshment.Snack).Single(o=>o.Kind==item.Kind);
   Check(option.Reachable&&map.GuidePlannerFacility(option)&&services.destination.Contains(item.Shop),"guide to shop "+item.Shop);
   Pose(stop.Kerb,-stop.Direction);Check(services.LocalRefreshment()!=null,"shop serves in its pocket whatever the heading (round 7)");
   Pose(stop.Kerb,stop.Direction);
   s.jobs.cooldown[shop.StopIndex]=Time.time+60;
   Check(s.jobs.Interact()&&services.open&&services.LocalActions.SequenceEqual(new[]{item.Kind}),"F opens only the local shop product");
   var ledger=business.ledger;int cash=ledger.Account.Cash;double elapsed=ledger.Elapsed;
   Check(services.RequestAction(item.Kind)&&!services.ConfirmAction(false)&&ledger.Elapsed==elapsed&&ledger.Account.Cash==cash,"cancel preserves time and cash");
   var localQuote=OperationServiceQuote.Calculate(ledger,item.Kind,0,0);
   Check(services.RequestAction(item.Kind)&&services.ConfirmAction(true)&&!services.open,"confirm purchase "+item.Menu);
   Check(ledger.Account.Cash==cash-item.Price&&ledger.Elapsed==elapsed+item.Seconds&&
    Math.Abs(localQuote.EndSatiety-ledger.Driver.satiety)<.001&&Math.Abs(localQuote.EndFatigue-ledger.Driver.fatigue)<.001,"native payment and effect match shop quote");
   Check(!services.ConfirmAction(true)&&ledger.Account.Cash==cash-item.Price,"closed confirmation cannot charge twice");
   var save=BusinessProgress.ParseCheckpoint(File.ReadAllText(business.SavePath));
   var restored=EconomyLedger.RestoreCampaign(save.days,save.account);
   // The save writes doubles with 16 digits, so the shift clock is compared within a microsecond (2026-11-24).
   Check(restored.Account.Cash==ledger.Account.Cash&&Math.Abs(restored.Elapsed-ledger.Elapsed)<1e-6,"saved shop payment and time "+restored.Elapsed.ToString("R")+"/"+ledger.Elapsed.ToString("R"));
  }
 }
 // Each shop is a building front with a door and a paved path from the pocket, not a street stall.
 IEnumerator CaptureStorefronts(){
  var map=s.world.map;var camera=s.drivingCamera;
  foreach(var shop in s.services.RefreshmentShops){
   var p=RefreshmentStorefronts.For(map,shop.Stop,shop.Item.Shop);
   Check(p!=null&&GameObject.Find(shop.Item.Shop+" 상가")&&!GameObject.Find("포장 매대"),"storefront replaces stall "+shop.Item.Shop);
   float path=Vector3.Distance(p.waiting,p.Door);
   Check(path>1&&path<20&&Vector3.Dot(p.outward,TrafficSystem.Right(shop.Stop.Direction))<-.7f,"door faces the pocket "+shop.Item.Shop+" path="+path.ToString("F1"));
   string slug=shop.Item.Kind==Refreshment.Snack?"snack":"coffee";
   camera.enabled=false;
   var view=p.P(-4.5f,2.4f,13);
   camera.transform.SetPositionAndRotation(view,Quaternion.LookRotation(p.P(0,2.2f,0)-view));
   yield return new WaitForSecondsRealtime(.5f);yield return Capture("storefront-"+slug+"-front");
   camera.enabled=true;
   // 2026-11-24 round 4: the shop popup shows a picture card like the diner.
   Pose(shop.Stop.Kerb,shop.Stop.Direction);s.jobs.cooldown[shop.StopIndex]=Time.time+60;
   if(s.jobs.Interact()&&s.services.open){yield return new WaitForSecondsRealtime(.4f);yield return Capture("menu-"+slug);s.services.Close();}
   else Check(false,"F opens the "+slug+" menu for the capture");
  }
  // 2026-11-24: the driver restaurant uses the same shop-front design, beside its parking lot.
  {var lot=ProjectMapScene.Services(map,"restaurant").FirstOrDefault();var p=lot==null?null:RefreshmentStorefronts.ForLot(map,lot,"은계 기사식당");
   Check(p!=null&&GameObject.Find("은계 기사식당 상가"),"driver restaurant has a shop front");
   if(p!=null){
    float gap=Vector3.Distance(p.waiting,p.Door);Check(gap>3&&gap<30,"restaurant door near its parking bay gap="+gap.ToString("F1"));
    camera.enabled=false;var view=p.P(-5.5f,3.2f,16);
    camera.transform.SetPositionAndRotation(view,Quaternion.LookRotation(p.P(0,1.6f,0)-view));
    yield return new WaitForSecondsRealtime(.5f);yield return Capture("storefront-diner-front");
    view=lot.Position+Vector3.up*14-p.outward*2;camera.transform.SetPositionAndRotation(view,Quaternion.LookRotation((p.Door+lot.Position)*.5f-view));
    yield return new WaitForSecondsRealtime(.3f);yield return Capture("storefront-diner-above");
    camera.enabled=true;
   }}
  // Rear views of the taxi and the nearest traffic car, for the night tail lamps (run with -dayLightNightProbe).
  {camera.enabled=false;var taxi=s.taxi.transform;var view=taxi.position-taxi.forward*7+Vector3.up*1.7f+taxi.right*1.2f;
   camera.transform.SetPositionAndRotation(view,Quaternion.LookRotation(taxi.position+Vector3.up*.8f-view));
   yield return new WaitForSecondsRealtime(.6f);yield return Capture("rear-taxi");
   var car=s.traffic.cars.Where(c=>c&&c.Visible).OrderBy(c=>(c.transform.position-taxi.position).sqrMagnitude).FirstOrDefault();
   Check(car,"a traffic car exists for the rear view");
   if(car){var t=car.transform;view=t.position-t.forward*8+Vector3.up*1.7f+t.right*1.2f;
    camera.transform.SetPositionAndRotation(view,Quaternion.LookRotation(t.position+Vector3.up*.8f-view));
    yield return new WaitForSecondsRealtime(.6f);yield return Capture("rear-traffic");
    view=t.position+t.forward*9+Vector3.up*1.7f+t.right*1.2f;
    camera.transform.SetPositionAndRotation(view,Quaternion.LookRotation(t.position+Vector3.up*.8f-view));
    yield return new WaitForSecondsRealtime(.3f);yield return Capture("front-traffic");}
   camera.enabled=true;}
 }
 void Pose(Vector3 kerb,Vector3 direction){
  var position=kerb+Vector3.up*.65f;
  var rotation=Quaternion.LookRotation(direction);
  s.taxi.body.position=position;s.taxi.body.rotation=rotation;
  s.taxi.transform.SetPositionAndRotation(position,rotation);
  s.taxi.body.velocity=Vector3.zero;s.taxi.body.angularVelocity=Vector3.zero;
  Physics.SyncTransforms();
 }
}
