using System.Linq;
using HoAndTheBells.World;
namespace HoAndTheBells.Party
{
 public static class RecruitmentContracts
 {
  private const string Prefix="recruit-contract:";
  public static bool IsUnlocked(string id)
  {
   if(!CampaignStore.Active)return true;
   var character=PartyController.Instance?.Character(id);
   return id=="ho" || id=="grao" || id=="brasa" || id=="orion" || CampaignStore.HasEvent(Prefix+id) || (character && character.contractPrice<=0);
  }
  public static void Migrate(CampaignStore.SaveData data)
  {
   const string policy="recruit-contracts-v1";if(data.events.Contains(policy))return;
   foreach(string id in data.team??System.Array.Empty<string>())if(!data.events.Contains(Prefix+id))data.events.Add(Prefix+id);
   data.events.Add(policy);
  }
  public static bool Buy(string id,out string message)
  {
   message="Contrato indisponível.";var character=PartyController.Instance?.Character(id);
   if(!CampaignStore.Active || !character)return false;
   if(IsUnlocked(id)){message="Este companheiro já está disponível no Quadro.";return false;}
   int price=character.contractPrice;if(price<=0 || !PartySession.TrySpendCoins(price)){message="Você precisa de "+price+" moedas.";return false;}
   string token=Prefix+id;CampaignStore.Data.events.Add(token);
   if(!CampaignStore.Save(false)){CampaignStore.Data.events.Remove(token);PartySession.AddCoins(price);message="Não foi possível salvar. Suas moedas foram devolvidas.";return false;}
   CampaignStore.Notify();message="Contrato de "+character.displayName+" adquirido! Organize a equipe no Quadro.";return true;
  }
 }
}
