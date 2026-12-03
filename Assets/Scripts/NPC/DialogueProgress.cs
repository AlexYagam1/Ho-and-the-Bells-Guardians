using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace HoAndTheBells.NPC
{
    public sealed class DialogueProgress
    {
        [Serializable] private class Entry
        {
            public string catId, blockId;
            public bool unlocked, completed;
        }
        [Serializable] private class Save
        {
            public int version = 1;
            public List<Entry> entries = new List<Entry>();
        }
        private Save data = new Save();
        private readonly string path;
        public string LastError { get; private set; }

        public DialogueProgress(string savePath = null)
        {
            path = savePath ?? Path.Combine(Application.persistentDataPath, "cat-dialogue.json");
            foreach (var candidate in new[] { path, path + ".bak" })
            {
                if (!File.Exists(candidate)) continue;
                try
                {
                    var loaded = JsonUtility.FromJson<Save>(File.ReadAllText(candidate));
                    if (loaded == null || loaded.version != 1 || loaded.entries == null)
                        throw new InvalidDataException("Formato de progresso de diálogos inválido.");
                    loaded.entries.RemoveAll(e => e == null || string.IsNullOrEmpty(e.catId) || string.IsNullOrEmpty(e.blockId));
                    data = loaded;
                    break;
                }
                catch (Exception e) when (e is IOException || e is InvalidDataException || e is ArgumentException || e is UnauthorizedAccessException)
                { LastError = e.Message; }
            }
        }

        public bool IsComplete(string catId, string blockId) => HoAndTheBells.World.CampaignStore.Active?HoAndTheBells.World.CampaignStore.HasEvent("dialogue:"+catId+":"+blockId):Find(catId, blockId)?.completed == true;
        public bool IsUnlocked(string catId, string blockId) => Find(catId, blockId)?.unlocked == true;
        public void Unlock(string catId, string blockId) { Get(catId, blockId).unlocked = true; Persist(); }
        public void Complete(string catId, string blockId)
        {
            if(HoAndTheBells.World.CampaignStore.Active){HoAndTheBells.World.CampaignStore.Mark("dialogue:"+catId+":"+blockId);return;}
            var entry = Get(catId, blockId);
            entry.unlocked = entry.completed = true;
            Persist();
        }
        private Entry Find(string cat, string block) => data.entries.Find(e => e.catId == cat && e.blockId == block);
        private Entry Get(string cat, string block)
        {
            var entry = Find(cat, block);
            if (entry != null) return entry;
            entry = new Entry { catId = cat, blockId = block };
            data.entries.Add(entry);
            return entry;
        }
        private void Persist()
        {
            if(HoAndTheBells.World.CampaignStore.Active)return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
                using (var stream = new FileStream(path + ".tmp", FileMode.Create, FileAccess.Write))
                using (var writer = new StreamWriter(stream))
                {
                    writer.Write(JsonUtility.ToJson(data, true));
                    writer.Flush();
                    stream.Flush(true);
                }
                // Never replace a known-good backup with a corrupt primary recovered at load time.
                if (File.Exists(path)) File.Replace(path + ".tmp", path, LastError == null ? path + ".bak" : null);
                else File.Move(path + ".tmp", path);
                LastError = null;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            { LastError = e.Message; Debug.LogWarning("Não foi possível salvar os diálogos: " + LastError); }
        }
    }
}
