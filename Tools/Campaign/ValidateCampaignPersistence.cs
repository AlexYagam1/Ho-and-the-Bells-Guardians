using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using HoAndTheBells.World;
using UnityEngine;
public static class ValidateCampaignPersistence
{
    public static object Run()
    {
        if(!CampaignStore.Active || string.IsNullOrEmpty(CampaignStore.RootOverride))throw new Exception("Temporary session required");
        string previous=CampaignStore.RootOverride;var data=CampaignStore.Data;var checks=new List<string>();
        void Check(bool value,string text){if(!value)throw new Exception(text);checks.Add(text);}
        try
        {
            string migration=Path.GetFullPath("Temp/CampaignValidation/Migration");Directory.CreateDirectory(migration);CampaignStore.RootOverride=migration;
            File.WriteAllText(Path.Combine(migration,"party-profile.json"),"{\"version\":1,\"coins\":123,\"team\":[\"brasa\",\"orion\",\"neve\"]}");
            File.WriteAllText(Path.Combine(migration,"gem-progress.json"),"{\"version\":1,\"gems\":[\"ruby\",\"sapphire\"]}");
            var before=File.ReadAllText(Path.Combine(migration,"party-profile.json"));
            var imported=(CampaignStore.SaveData)typeof(CampaignStore).GetMethod("ImportLegacy",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,null);
            Check(imported.coins==123 && imported.gems.Contains("sapphire"),"migração preserva moedas e joias");
            Check(imported.team.SequenceEqual(new[]{"grao","ho","brasa","orion"}),"migração acrescenta irmãos e mantém dois companheiros");
            Check(File.ReadAllText(Path.Combine(migration,"party-profile.json"))==before,"migração não escreve no perfil anterior");
            string fixtures=Path.GetFullPath("Temp/CampaignValidation/Atomic-"+Guid.NewGuid());CampaignStore.RootOverride=fixtures;CampaignStore.NewGame();
            GemProgress.Grant("ruby");GemProgress.Grant("sapphire");Check(CampaignStore.Continue() && GemProgress.Has("sapphire"),"releitura recupera save automático mais recente");
            File.WriteAllText(Path.Combine(fixtures,"campaign-auto.json"),"{\"version\":99}");
            Check(CampaignStore.Continue() && GemProgress.Has("ruby"),"versão primária inválida recupera backup válido");
            Check(CampaignStore.NormalizeTeam(new[]{"ho","grao","cosmo"}).SequenceEqual(new[]{"ho","grao","cosmo"}),"ordem personalizada sobrevive normalização");
            File.WriteAllText("Temp/CampaignValidation/persistence-results.txt",string.Join("\n",checks.Select(c=>"PASS "+c)));return checks.ToArray();
        }
        finally{CampaignStore.RootOverride=previous;typeof(CampaignStore).GetProperty("Data").GetSetMethod(true).Invoke(null,new object[]{data});}
    }
}
