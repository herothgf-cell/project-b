using System.IO;
using System.Linq;
using UnityEngine;

// Lists the game passenger stops that the current map admits and the ones it rejects, with the reason.
// Map edits can drop stops silently (2026-12-02: 39 -> 29, two taxi-rank stops among them).
// Unity.exe -batchmode -quit -nographics -projectPath unity/EungyeTaxi -executeMethod PassengerStopCatalogReport.Run
public static class PassengerStopCatalogReport {
 public static void Run(){
  var map=ProjectMapStore.Load(ProjectMapBuild.Root).Compose();
  var catalog=PassengerStopCatalog.For(map);
  var text="admitted="+catalog.Stops.Length+"\n"+string.Join("\n",catalog.Entries.Select(e=>"OK "+e.StopId+" "+e.Stop.name))+"\nrejected="+catalog.Rejected.Count+"\n"+string.Join("\n",catalog.Rejected.Select(r=>"REJECTED "+r));
  var folder=Path.GetFullPath(Path.Combine("..","..","artifacts","passenger-stops"));Directory.CreateDirectory(folder);File.WriteAllText(Path.Combine(folder,"catalog.txt"),text);
  Debug.Log("PASSENGER_STOP_CATALOG\n"+text);
 }
}
