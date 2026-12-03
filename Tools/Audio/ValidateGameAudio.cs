using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HoAndTheBells.Audio;
using HoAndTheBells.Player;
using HoAndTheBells.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

public static class ValidateGameAudio
{
    public static object Scenes()
    {
        if(Application.isPlaying)throw new Exception("Exit Play Mode.");
        var checks=new List<string>();
        void Check(bool value,string name){if(!value)throw new Exception(name);checks.Add(name);}
        foreach(string name in new[]{"SampleScene","BaseIsland","MainMenu"})
        {
            EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
            Check(Object.FindObjectsByType<IslandAmbience>().Length==1,name+": uma ambientação");
            Check(Object.FindObjectsByType<AudioListener>().Length==1,name+": um listener");
            var ambience=Object.FindAnyObjectByType<IslandAmbience>();
            Check(ambience.layers.Length==3 && ambience.layers.All(s=>s && s.clip && s.outputAudioMixerGroup),name+": camadas roteadas e com clipes");
            Check(ambience.birds.Length==4 && ambience.birds.All(c=>c),name+": quatro cantos de pássaro");
            Check(Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include).All(s=>!s.playOnAwake && s.outputAudioMixerGroup && !s.ignoreListenerPause),name+": fontes respeitam mixer e pausa");
            if(name=="MainMenu")continue;
            var actors=Object.FindObjectsByType<MovementAudio>();Check(actors.Length==(name=="SampleScene"?6:5),name+": player e gatos conectados");
            Check(actors.All(a=>a.voices.Length==4 && a.voices.All(v=>v) && a.sounds && a.sounds.jump.Length==3 && a.sounds.doubleJump.Length==3 && a.sounds.dash.Length==3),name+": variações e pools limitados");
            Check(actors.Count(a=>a.localPlayer)==1,name+": somente jogador em 2D");
        }
        foreach(string path in Directory.GetFiles("Assets/Audio","*.wav",SearchOption.AllDirectories))
        {
            var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);var importer=(AudioImporter)AssetImporter.GetAtPath(path);
            bool loop=path.Contains("Ambience") && !path.Contains("Bird_");
            Check(clip && clip.length>0 && clip.frequency==48000,Path.GetFileName(path)+": áudio válido");
            Check(importer.defaultSampleSettings.loadType==(loop?AudioClipLoadType.Streaming:AudioClipLoadType.DecompressOnLoad),Path.GetFileName(path)+": importação adequada");
        }
        string json=Newtonsoft.Json.JsonConvert.SerializeObject(new{passed=true,count=checks.Count,checks},Newtonsoft.Json.Formatting.Indented);
        Directory.CreateDirectory("Temp/AudioValidation");File.WriteAllText("Temp/AudioValidation/scenes.json",json);
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");return json;
    }
    public static object Runtime()
    {
        if(!Application.isPlaying)throw new Exception("Enter Play Mode.");
        var checks=new List<string>();
        void Check(bool value,string name){if(!value)throw new Exception(name);checks.Add(name);}
        var motor=Object.FindAnyObjectByType<AdventurePlayerMotor>();var audio=motor.GetComponent<MovementAudio>();
        var spawn=Object.FindAnyObjectByType<PauseMenuController>();var position=motor.transform.position;var rotation=motor.transform.rotation;
        var ambience=Object.FindAnyObjectByType<IslandAmbience>();
        Check(ambience.layers.Where(s=>s.isActiveAndEnabled).All(s=>s.isPlaying),"loops ambientais em reprodução");
        var heard=new List<MovementCue>();void Record(MovementCue cue)=>heard.Add(cue);motor.MovementSound+=Record;
        try
        {
            motor.ResetToPose(spawn.SpawnPosition,rotation);
            for(int i=0;i<8;i++)motor.Simulate(Vector2.zero,false,false,.016f);
            Check(motor.IsGrounded,"jogador apoiado no chão");
            foreach(var voice in audio.voices)voice.Stop();int before=audio.PlayedCount;
            motor.Simulate(Vector2.zero,false,true,.016f);
            Check(heard.SequenceEqual(new[]{MovementCue.Jump}),"som de salto apenas no impulso aceito");
            motor.Simulate(Vector2.zero,false,true,.016f);
            Check(heard.SequenceEqual(new[]{MovementCue.Jump,MovementCue.DoubleJump,MovementCue.Dash}),"segundo salto e dash disparam juntos");
            motor.Simulate(Vector2.zero,false,true,.016f);
            Check(heard.Count==3,"terceiro salto rejeitado fica silencioso");
            Check(audio.PlayedCount-before==3,"três vozes de efeitos iniciadas");
            Check(audio.voices.Count(v=>v.isPlaying)==3,"pool reproduz clipes sem criar fontes extras");
            Check(audio.voices.All(v=>v.spatialBlend==0 && v.outputAudioMixerGroup==audio.sounds.output),"jogador roteado em 2D");
            spawn.Pause();Check(AudioListener.pause && !audio.PlayCue(MovementCue.Dash),"pausa bloqueia novos efeitos e pausa listener");spawn.Resume();
            foreach(var voice in audio.voices)voice.Stop();
            Check(audio.PlayCue(MovementCue.Jump),"som volta após pausa");var first=audio.voices.First(v=>v.isPlaying).clip;
            foreach(var voice in audio.voices)voice.Stop();audio.PlayCue(MovementCue.Jump);
            Check(audio.voices.First(v=>v.isPlaying).clip!=first,"variação evita repetição imediata");
            var npc=Object.FindObjectsByType<MovementAudio>().First(a=>!a.localPlayer);
            var npcPosition=npc.transform.position;npc.transform.position=new Vector3(10000,0,10000);
            try{Check(!npc.PlayCue(MovementCue.Dash),"gato distante não ocupa voz");}finally{npc.transform.position=npcPosition;}
            Check(Object.FindObjectsByType<AudioSource>().Length==Object.FindObjectsByType<MovementAudio>().Length*4+4,"quantidade de fontes permanece limitada");
            string json=Newtonsoft.Json.JsonConvert.SerializeObject(new{passed=true,count=checks.Count,frame=Time.frameCount,checks},Newtonsoft.Json.Formatting.Indented);
            Directory.CreateDirectory("Temp/AudioValidation");File.WriteAllText("Temp/AudioValidation/runtime.json",json);return json;
        }
        finally
        {
            motor.MovementSound-=Record;if(spawn.IsPaused)spawn.Resume();motor.ResetToPose(position,rotation);
            foreach(var voice in audio.voices)voice.Stop();
        }
    }
}
