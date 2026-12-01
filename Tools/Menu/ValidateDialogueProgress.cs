using System;
using System.IO;
using HoAndTheBells.NPC;

void Check(bool value, string message) { if (!value) throw new Exception(message); }
string path = Path.GetFullPath("Temp/DialogueValidation/" + Guid.NewGuid().ToString("N") + ".json");
var progress = new DialogueProgress(path);
Check(!progress.IsComplete("cat", "intro"), "Fresh progress must be empty.");
progress.Complete("cat", "intro");
progress.Unlock("cat", "story");
var loaded = new DialogueProgress(path);
Check(loaded.IsComplete("cat", "intro") && loaded.IsUnlocked("cat", "story"), "Disk reload lost progress.");
loaded.Complete("cat", "story");
Check(new DialogueProgress(path).IsComplete("cat", "story"), "New story instruction did not persist.");
File.WriteAllText(path, "{ invalid json");
var backup = new DialogueProgress(path);
Check(backup.IsComplete("cat", "intro") && backup.IsUnlocked("cat", "story"), "Backup recovery failed.");
backup.Complete("cat", "recovered");
Check(new DialogueProgress(path).IsComplete("cat", "recovered"), "Recovered progress cannot be saved.");
File.WriteAllText(path, "{\"version\":99,\"entries\":[]}");
Check(new DialogueProgress(path).IsComplete("cat", "intro"), "Unsupported schema must try backup.");
return "PASS: isolated save, reload, instruction unlock/completion, corrupt-primary recovery, backup preservation, unsupported schema fallback. " + path;
