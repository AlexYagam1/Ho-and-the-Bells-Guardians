using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
namespace HoAndTheBells.World
{
    public static class GemProgress
    {
        [Serializable] private sealed class Data {public int version=1;public List<string> gems=new List<string>();}
        private static Data data;
        public static bool PersistenceEnabled=true;
        public static string PathOverride;
        public static string LastError {get;private set;}
        public static event Action<string> Acquired;
        private static string PathName=>string.IsNullOrEmpty(PathOverride)?Path.Combine(Application.persistentDataPath,"gem-progress.json"):PathOverride;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset(){data=null;PersistenceEnabled=true;PathOverride=null;Acquired=null;LastError=null;}
        private static bool Valid(string id)=>id=="ruby" || id=="sapphire" || id=="emerald";
        private static Data Read(string path)
        {
            try{if(!File.Exists(path))return null;var value=JsonUtility.FromJson<Data>(File.ReadAllText(path));return value!=null && value.version==1?value:null;}
            catch(IOException){return null;}catch(ArgumentException){return null;}
        }
        private static void Load()
        {
            if(data!=null)return;data=Read(PathName)??Read(PathName+".bak")??new Data();
            data.gems=(data.gems??new List<string>()).Where(Valid).Distinct().ToList();
        }
        public static bool Has(string id){if(CampaignStore.Active)return CampaignStore.Data.gems.Contains(id);Load();return data.gems.Contains(id);}
        public static bool Grant(string id)
        {
            if(CampaignStore.Active)
            {
                if(!Valid(id) || Has(id))return false;
                CampaignStore.Data.gems.Add(id);Acquired?.Invoke(id);CampaignStore.Save(false);return true;
            }
            Load();if(!Valid(id) || data.gems.Contains(id))return false;
            data.gems.Add(id);Save();Acquired?.Invoke(id);return true;
        }
        public static void Save()
        {
            if(!PersistenceEnabled || data==null)return;
            try
            {
                string path=PathName;Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
                using(var stream=new FileStream(path+".tmp",FileMode.Create,FileAccess.Write))
                using(var writer=new StreamWriter(stream)){writer.Write(JsonUtility.ToJson(data,true));writer.Flush();stream.Flush(true);}
                if(File.Exists(path))File.Replace(path+".tmp",path,path+".bak");else File.Move(path+".tmp",path);LastError=null;
            }
            catch(IOException e){LastError=e.Message;Debug.LogWarning("Não foi possível salvar as joias: "+e.Message);}
        }
        public static void ConfigureForTests(string path,bool persist=false){data=null;PathOverride=path;PersistenceEnabled=persist;LastError=null;}
    }
}
