using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HoAndTheBells.Party;
using UnityEngine;
using Object=UnityEngine.Object;

public static class ValidateParty
{
    public static object State()
    {
        if(Application.isPlaying)throw new InvalidOperationException("Run the isolated state test outside Play Mode.");
        string directory=Path.GetFullPath("Temp/CombatValidation");Directory.CreateDirectory(directory);
        string path=Path.Combine(directory,"party-profile-test.json");
        foreach(string file in new[]{path,path+".bak",path+".tmp"})if(File.Exists(file))File.Delete(file);
        var characters=new[]{"nimbo","mare","brasa","orion","cosmo","neve","faisca","lotus"}.Select(id=>{var c=ScriptableObject.CreateInstance<PartyCharacter>();c.id=id;return c;}).ToArray();
        var checks=new List<string>();void Check(bool value,string message){if(!value)throw new Exception(message);checks.Add(message);}
        try
        {
            PartySession.ResetForTests(path);PartySession.Initialize(characters);
            Check(PartySession.Team.SequenceEqual(new[]{"nimbo","mare","brasa","orion"}),"quatro integrantes iniciais");
            Check(PartySession.Team.All(id=>PartySession.Member(id).lives==7),"sete corações por integrante");
            Check(!PartySession.SetTeam(new[]{"nimbo"}),"mínimo de dois integrantes");
            Check(!PartySession.SetTeam(new[]{"nimbo","mare","brasa","orion","cosmo"}),"máximo de quatro integrantes");
            Check(!PartySession.SetTeam(new[]{"nimbo","nimbo"}),"duplicatas rejeitadas");
            Check(!PartySession.SetTeam(new[]{"nimbo","fantasma"}),"identidades desconhecidas rejeitadas");
            Check(PartySession.SetTeam(new[]{"mare","nimbo"}),"equipe de dois permite reordenar");
            Check(!File.Exists(path),"persistência desativada não grava perfil");
            PartySession.SetLives("nimbo",4);PartySession.Down("mare");
            Check(!PartySession.Member("mare").Available && PartySession.Member("mare").unavailable==30,"derrota inicia trinta segundos");
            PartySession.Tick(0);Check(PartySession.Member("mare").unavailable==30,"timer não avança sem tempo de jogo");
            PartySession.Tick(29.5f);Check(!PartySession.Member("mare").Available,"indisponível antes do prazo");
            PartySession.CollectHeart();Check(PartySession.Member("nimbo").lives==5,"coração cura integrante disponível");
            Check(!PartySession.Member("mare").Available && PartySession.Member("mare").bankedHearts==1,"cura de indisponível fica reservada");
            PartySession.CollectHeart();PartySession.CollectHeart();PartySession.Tick(.5f);
            Check(PartySession.Member("mare").Available && PartySession.Member("mare").lives==4,"retorno soma um coração e reservas");
            Check(PartySession.Member("mare").bankedHearts==0,"reservas consumidas no retorno");
            PartySession.Down("mare");for(int i=0;i<20;i++)PartySession.CollectHeart();PartySession.Tick(30);
            Check(PartySession.Member("mare").lives==7,"reservas limitadas a sete corações finais");
            PartySession.Down("nimbo");PartySession.CollectHeart();PartySession.HealAll();
            Check(PartySession.Team.All(id=>PartySession.Member(id).lives==7 && PartySession.Member(id).unavailable==0 && PartySession.Member(id).bankedHearts==0),"área segura recupera equipe e encerra timers");
            PartySession.BrokenBarrels.Add("test-barrel");PartySession.AddCoin();Check(PartySession.Coins==1,"moeda acrescenta uma unidade");
            PartySession.PersistenceEnabled=true;PartySession.Save();Check(File.Exists(path),"perfil isolado gravado");
            PartySession.AddCoin();Check(File.Exists(path+".bak"),"gravação posterior preserva backup");
            PartySession.ResetForTests(path);PartySession.Initialize(characters);
            Check(PartySession.Coins==2 && PartySession.Team.SequenceEqual(new[]{"mare","nimbo"}),"perfil restaura moedas e ordem");
            PartySession.BrokenBarrels.Add("test-barrel");PartySession.Down("mare");PartySession.RestoreTeam();
            Check(PartySession.BrokenBarrels.Contains("test-barrel"),"continuar não restaura barris quebrados");
            PartySession.EndRun();PartySession.Initialize(characters);
            Check(PartySession.BrokenBarrels.Count==0 && PartySession.Member("mare").lives==7,"nova partida reinicia saúde e barris");
            Check(PartySession.Coins==2,"nova partida conserva moedas");
            string json=Newtonsoft.Json.JsonConvert.SerializeObject(new{passed=true,count=checks.Count,checks},Newtonsoft.Json.Formatting.Indented);
            File.WriteAllText(Path.Combine(directory,"party-state.json"),json);return json;
        }
        finally
        {
            PartySession.ResetForTests(null);PartySession.PersistenceEnabled=true;
            foreach(var character in characters)Object.DestroyImmediate(character);
        }
    }
}
