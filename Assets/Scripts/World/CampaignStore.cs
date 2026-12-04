using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
namespace HoAndTheBells.World
{
    public static class CampaignStore
    {
        [Serializable] public sealed class SaveData
        {
            public int version=1,coins,bells,tutorial;
            public long savedAt;
            public string scene=IslandTravel.BaseScene,checkpoint="arrival";
            public string[] team={"grao","ho"};
            public List<string> gems=new List<string>(),events=new List<string>();
            public bool finished;
        }
        [Serializable] private sealed class LegacyParty {public int version,coins;public string[] team;}
        [Serializable] private sealed class LegacyGems {public int version;public string[] gems;}
        public static SaveData Data {get;private set;}
        public static bool Active {get;private set;}
        public static string RootOverride,LastError;
        public static bool RestorePending;
        public static string Root=>string.IsNullOrEmpty(RootOverride)?Application.persistentDataPath:RootOverride;
        public static event Action Changed;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Data=null;Active=false;RestorePending=false;Changed=null;LastError=null;RootOverride=null;
            #if UNITY_EDITOR
            RootOverride=UnityEditor.SessionState.GetString("Campaign.TestRoot","");
            #endif
        }
        private static SaveData Read(string path)
        {
            try
            {
                if(!File.Exists(path))return null;
                var d=JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                if(d==null || d.version!=1 || d.events==null || d.gems==null || d.tutorial<0 || d.tutorial>10)return null;
                if(d.scene!=IslandTravel.BaseScene && d.scene!=IslandTravel.LevelOneScene && d.scene!=IslandTravel.LevelTwoScene && d.scene!=IslandTravel.TempleScene)return null;
                d.team=NormalizeTeam(d.team);d.coins=Math.Max(0,d.coins);d.bells=Mathf.Clamp(d.bells,0,3);return d;
            }
            catch(Exception e) when(e is IOException || e is ArgumentException || e is UnauthorizedAccessException){return null;}
        }
        public static string[] NormalizeTeam(IEnumerable<string> ids)
        {var source=(ids??Array.Empty<string>()).Where(id=>!string.IsNullOrEmpty(id)).Distinct().ToList();var extras=source.Where(id=>id!="grao" && id!="ho").Take(2).ToArray();var result=source.Where(id=>id=="grao" || id=="ho" || extras.Contains(id)).ToList();if(!result.Contains("grao"))result.Insert(0,"grao");if(!result.Contains("ho"))result.Insert(Mathf.Min(1,result.Count),"ho");return result.ToArray();}
        public static bool CanContinue=>Latest()!=null || LegacyAvailable();
        private static bool LegacyAvailable()
        {
            try
            {
                string p=Path.Combine(Root,"party-profile.json");if(File.Exists(p) && JsonUtility.FromJson<LegacyParty>(File.ReadAllText(p))?.version==1)return true;
                p=Path.Combine(Root,"gem-progress.json");return File.Exists(p) && JsonUtility.FromJson<LegacyGems>(File.ReadAllText(p))?.version==1;
            }
            catch(Exception e) when(e is IOException || e is ArgumentException || e is UnauthorizedAccessException){return false;}
        }
        private static SaveData Latest()=>new[]{"campaign-manual.json","campaign-auto.json"}.SelectMany(p=>new[]{Read(Path.Combine(Root,p)),Read(Path.Combine(Root,p+".bak"))}).Where(d=>d!=null).OrderByDescending(d=>d.savedAt).FirstOrDefault();
        public static void EnsureSession()
        {
            if(Active)return;Data=Latest()??ImportLegacy();HoAndTheBells.Party.RecruitmentContracts.Migrate(Data);Active=true;
        }
        private static SaveData ImportLegacy()
        {
            var d=new SaveData();
            try
            {
                string p=Path.Combine(Root,"party-profile.json");
                if(File.Exists(p)){var old=JsonUtility.FromJson<LegacyParty>(File.ReadAllText(p));if(old!=null){d.coins=Math.Max(0,old.coins);d.team=NormalizeTeam(old.team);}}
                p=Path.Combine(Root,"gem-progress.json");
                if(File.Exists(p)){var old=JsonUtility.FromJson<LegacyGems>(File.ReadAllText(p));if(old?.gems!=null)d.gems=old.gems.Where(x=>x=="ruby" || x=="sapphire" || x=="emerald").Distinct().ToList();}
            }
            catch(Exception e) when(e is IOException || e is ArgumentException || e is UnauthorizedAccessException){LastError=e.Message;}
            return d;
        }
        public static void NewGame(){Data=new SaveData();HoAndTheBells.Party.RecruitmentContracts.Migrate(Data);Active=true;RestorePending=true;Save(false);Save(true);}
        public static bool Continue(){var d=Latest();if(d==null && LegacyAvailable())d=ImportLegacy();if(d==null)return false;Data=d;HoAndTheBells.Party.RecruitmentContracts.Migrate(Data);Active=true;RestorePending=true;return true;}
        public static bool HasEvent(string id)=>Active && Data.events.Contains(id);
        public static bool Mark(string id){if(!Active || Data.events.Contains(id))return false;Data.events.Add(id);Changed?.Invoke();return true;}
        public static void Notify()=>Changed?.Invoke();
        public static string Objective=>!Active?"Abra o livro para começar":Data.finished?"O cachecol perfeito · Explore as ilhas":Data.tutorial<10?"Aprenda com Mestre Linho na parte baixa da ilha":!Data.gems.Contains("ruby")?"Converse com Seu Bento sobre o rubi":!Data.gems.Contains("sapphire")?"Encontre a safira na Ilha dos mecanismos":!Data.gems.Contains("emerald")?"Recupere a esmeralda nas Ruínas dos fios":"Entre no templo e enfrente O Desfiador";
        public static bool Save(bool manual)
        {
            if(!Active)return false;
            try
            {
                Directory.CreateDirectory(Root);Data.savedAt=DateTime.UtcNow.Ticks;
                string path=Path.Combine(Root,manual?"campaign-manual.json":"campaign-auto.json");
                using(var s=new FileStream(path+".tmp",FileMode.Create,FileAccess.Write))using(var w=new StreamWriter(s)){w.Write(JsonUtility.ToJson(Data,true));w.Flush();s.Flush(true);}
                // Preserve a recovered backup when a damaged primary exists.
                if(File.Exists(path))File.Replace(path+".tmp",path,Read(path)!=null?path+".bak":null);else File.Move(path+".tmp",path);
                LastError=null;Changed?.Invoke();return true;
            }
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException){LastError=e.Message;return false;}
        }
        public static void Checkpoint(string scene,string id="arrival")
        {if(!Active)return;Data.scene=scene;Data.checkpoint=id;Save(false);}
    }
}
