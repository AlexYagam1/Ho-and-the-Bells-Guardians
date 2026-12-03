using HoAndTheBells.World;
using UnityEngine;
namespace HoAndTheBells.NPC
{
    public sealed class RubyNpcReward : MonoBehaviour
    {
        public GemDefinition ruby;
        private CatDialogueController dialogue;
        private CatDialogueActor actor;
        private GameObject marker;
        public const string InstructionId="village-ruby-introduction-v1";
        public bool Pending=>!GemProgress.Has("ruby") && (!CampaignStore.Active || CampaignStore.Data.tutorial>=10);
        public CatPersonality.Instruction Instruction=>new CatPersonality.Instruction {id=InstructionId,initiallyAvailable=true,lines=new[]{
            "Este rubi abre o caminho para a primeira ilha. É seu!",
            "Lá você encontrará dois mecanismos em trilhos. Puxe os prendedores com a lã ou bata por trás para empurrá-los.",
            "As escadas levam ao alto. Procure os estilingues e traga a safira da ilha vizinha!"}};
        private void Start()
        {
            actor=GetComponent<CatDialogueActor>();dialogue=FindAnyObjectByType<CatDialogueController>();dialogue.DialogueCompleted+=Completed;
            if(ruby && ruby.model){marker=Instantiate(ruby.model,transform);marker.name="Rubi para entregar";marker.transform.localPosition=Vector3.up*2;marker.transform.localScale=Vector3.one*.35f;}
        }
        private void Update(){if(marker){marker.SetActive(Pending);marker.transform.Rotate(Vector3.up,40*Time.deltaTime,Space.World);}}
        public void Completed(string catId,string blockId,bool skipped)
        {if(actor && actor.Personality.CatId==catId && blockId==InstructionId && Pending)GemProgress.Grant("ruby");}
        private void OnDestroy(){if(dialogue)dialogue.DialogueCompleted-=Completed;}
    }
}
