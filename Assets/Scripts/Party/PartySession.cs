using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace HoAndTheBells.Party
{
    public static class PartySession
    {
        [Serializable] public sealed class MemberState
        {
            public int lives=7,bankedHearts;
            public float unavailable;
            public bool Available=>lives>0 && unavailable<=0;
        }
        [Serializable] private sealed class Profile
        {
            public int version=1,coins;
            public string[] team={"nimbo","mare","brasa","orion"};
        }
        private static Profile profile;
        private static readonly Dictionary<string,MemberState> members=new Dictionary<string,MemberState>();
        private static HashSet<string> roster=new HashSet<string>();
        public static readonly HashSet<string> BrokenBarrels=new HashSet<string>();
        public static bool PersistenceEnabled=true;
        public static string ProfilePathOverride;
        public static string ActiveId {get;set;}
        public static event Action Changed;
        public static string[] Team=>profile?.team??Array.Empty<string>();
        public static int Coins=>profile?.coins??0;
        private static string ProfilePath=>string.IsNullOrEmpty(ProfilePathOverride)?Path.Combine(Application.persistentDataPath,"party-profile.json"):ProfilePathOverride;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {profile=null;members.Clear();roster.Clear();BrokenBarrels.Clear();ActiveId=null;Changed=null;PersistenceEnabled=true;ProfilePathOverride=null;}
        public static void Initialize(PartyCharacter[] characters)
        {
            roster=new HashSet<string>(characters.Where(c=>c && !string.IsNullOrEmpty(c.id)).Select(c=>c.id));
            if(profile==null)
            {
                profile=HoAndTheBells.World.CampaignStore.Active?new Profile{team=HoAndTheBells.World.CampaignStore.Data.team,coins=HoAndTheBells.World.CampaignStore.Data.coins}:Read(ProfilePath)??Read(ProfilePath+".bak")??new Profile();
                profile.coins=Math.Max(0,profile.coins);
            }
            var ids=(profile.team??Array.Empty<string>()).Where(roster.Contains).Distinct().Take(4).ToList();
            foreach(string id in characters.Where(c=>c).Select(c=>c.id))if(ids.Count<2 && !ids.Contains(id))ids.Add(id);
            profile.team=ids.ToArray();
            if(HoAndTheBells.World.CampaignStore.Active)profile.team=HoAndTheBells.World.CampaignStore.NormalizeTeam(profile.team);
            foreach(string id in roster)if(!members.ContainsKey(id))members[id]=new MemberState();
            if(!Team.Contains(ActiveId))ActiveId=Team.FirstOrDefault();
        }
        private static Profile Read(string path)
        {
            try{return File.Exists(path)?JsonUtility.FromJson<Profile>(File.ReadAllText(path)):null;}
            catch(IOException){return null;}catch(ArgumentException){return null;}
        }
        public static MemberState Member(string id)
        {
            if(string.IsNullOrEmpty(id))return null;
            if(!members.TryGetValue(id,out var state))members[id]=state=new MemberState();
            return state;
        }
        public static bool SetTeam(IEnumerable<string> team)
        {
            var ids=team?.ToArray();
            if(ids==null || ids.Length<2 || ids.Length>4 || ids.Distinct().Count()!=ids.Length || ids.Any(id=>!roster.Contains(id) || !RecruitmentContracts.IsUnlocked(id)))return false;
            if(HoAndTheBells.World.CampaignStore.Active && (!ids.Contains("ho") || !ids.Contains("grao")))return false;
            profile.team=ids;if(!ids.Contains(ActiveId))ActiveId=ids[0];Save();Changed?.Invoke();return true;
        }
        public static void SetLives(string id,int lives)
        {
            var member=Member(id);if(member==null)return;
            member.lives=Mathf.Clamp(lives,0,7);
            if(member.lives==0 && member.unavailable<=0)Down(id);else Changed?.Invoke();
        }
        public static void Down(string id)
        {
            var member=Member(id);if(member==null || member.unavailable>0)return;
            member.lives=0;member.unavailable=30;member.bankedHearts=0;Changed?.Invoke();
        }
        public static void Tick(float dt)
        {
            if(dt<=0)return;
            bool changed=false;
            foreach(string id in Team)
            {
                var member=Member(id);if(member.unavailable<=0)continue;
                member.unavailable=Mathf.Max(0,member.unavailable-dt);
                if(member.unavailable<=0){member.lives=Mathf.Clamp(1+member.bankedHearts,1,7);member.bankedHearts=0;changed=true;}
            }
            if(changed)Changed?.Invoke();
        }
        public static void CollectHeart()
        {
            foreach(string id in Team)
            {
                var member=Member(id);
                if(member.Available)member.lives=Math.Min(7,member.lives+1);
                else member.bankedHearts=Math.Min(6,member.bankedHearts+1);
            }
            Changed?.Invoke();
        }
        public static void HealAll()
        {
            foreach(string id in Team){var member=Member(id);member.lives=7;member.unavailable=0;member.bankedHearts=0;}
            Changed?.Invoke();
        }
        public static void AddCoin()=>AddCoins(1);
        public static void AddCoins(int amount){if(profile==null || amount<=0)return;profile.coins=(int)Math.Min(int.MaxValue,(long)profile.coins+amount);Save();Changed?.Invoke();}
        public static bool TrySpendCoins(int amount){if(profile==null || amount<0 || profile.coins<amount)return false;profile.coins-=amount;Save();Changed?.Invoke();return true;}
        public static void Save()
        {
            if(HoAndTheBells.World.CampaignStore.Active && profile!=null){HoAndTheBells.World.CampaignStore.Data.team=profile.team;HoAndTheBells.World.CampaignStore.Data.coins=profile.coins;return;}
            if(!PersistenceEnabled || profile==null)return;
            string path=ProfilePath,temp=path+".tmp";Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(temp,JsonUtility.ToJson(profile,true));
            if(File.Exists(path))File.Replace(temp,path,path+".bak");else File.Move(temp,path);
        }
        public static void EndRun()
        {members.Clear();BrokenBarrels.Clear();ActiveId=Team.FirstOrDefault();}
        public static void ResetRun()=>EndRun();
        public static void ReloadProfile(){profile=null;EndRun();}
        public static void RestoreTeam()=>HealAll();
        public static void ResetForTests(string path)
        {profile=null;members.Clear();roster.Clear();BrokenBarrels.Clear();ActiveId=null;ProfilePathOverride=path;PersistenceEnabled=false;}
    }
}
