using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using HoAndTheBells.World;
using HoAndTheBells.Combat;
public static class ValidateCampaignBarrels
{
 public static object Run()
 {
  var ids=new HashSet<string>();var report=new List<string>();int total=0;
  foreach(var path in new[]{IslandTravel.LevelOneScene,IslandTravel.LevelTwoScene,IslandTravel.TempleScene})
  {
   EditorSceneManager.OpenScene(path);var barrels=UnityEngine.Object.FindObjectsByType<BreakableBarrel>();int expected=path==IslandTravel.TempleScene?8:16;if(barrels.Length!=expected)throw new Exception(path+" count "+barrels.Length);
   foreach(var b in barrels){if(!ids.Add(b.persistentId) || !b.settings || !b.coinPrefab || !b.heartPrefab)throw new Exception("barrel config");if(UnityEngine.Object.FindObjectsByType<HoAndTheBells.Party.SafeRecruitmentZone>().Any(z=>z.Contains(b.transform.position)))throw new Exception("safe area barrel");}
   total+=barrels.Length;report.Add("PASS "+path+": "+barrels.Length+" barris, IDs únicos, loot configurado e fora das áreas seguras");
  }
  EditorSceneManager.OpenScene(IslandTravel.BaseScene);File.WriteAllText("Temp/EconomyValidation/barrels.txt",string.Join("\n",report)+"\nPASSED");return new {total,ids=ids.Count};
 }
}
