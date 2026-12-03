using System.Collections.Generic;
using System.Linq;
using HoAndTheBells.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HoAndTheBells.Party
{
    public sealed class RecruitmentMenu : MonoBehaviour
    {
        public SafeRecruitmentZone zone;
        public bool IsOpen=>canvas && canvas.gameObject.activeSelf;
        private Canvas canvas;
        private Text description;
        private Button[] slots=new Button[4],choices;
        private readonly List<string> draft=new List<string>();
        private int selected;
        private void Build()
        {
            if(canvas)return;
            canvas=GameUi.Canvas("Recrutar equipe",125);
            var safe=GameUi.Node("Safe Area",canvas.transform,Vector2.zero,Vector2.one);safe.gameObject.AddComponent<HudSafeArea>();
            var header=GameUi.Panel("Cabeçalho",safe,new Vector2(.03f,.87f),new Vector2(.97f,.98f),new Color(.03f,.08f,.1f,.92f));
            GameUi.Label("ESCOLHA SUA EQUIPE · 2 A 4 GATOS",header,new Vector2(.03f,.3f),new Vector2(.97f,.95f),29);
            description=GameUi.Label("",header,new Vector2(.03f,.02f),new Vector2(.97f,.4f),20);
            var bottom=GameUi.Panel("Equipe",safe,new Vector2(.03f,.02f),new Vector2(.97f,.31f),new Color(.03f,.08f,.1f,.94f));
            for(int i=0;i<4;i++)
            {
                int index=i;slots[i]=GameUi.Button("",bottom,new Vector2(.02f+i*.24f,.56f),new Vector2(.245f+i*.24f,.95f),()=>{selected=index;Refresh();});
            }
            GameUi.Button("Mover à esquerda",bottom,new Vector2(.02f,.32f),new Vector2(.24f,.52f),()=>Move(-1));
            GameUi.Button("Mover à direita",bottom,new Vector2(.26f,.32f),new Vector2(.48f,.52f),()=>Move(1));
            GameUi.Button("Desativar",bottom,new Vector2(.50f,.32f),new Vector2(.70f,.52f),Remove);
            GameUi.Button("Confirmar equipe",bottom,new Vector2(.72f,.32f),new Vector2(.98f,.52f),()=>{Confirm();});
            GameUi.Button("Voltar",bottom,new Vector2(.72f,.04f),new Vector2(.98f,.25f),()=>zone.Close());
            var roster=PartyController.Instance.roster;choices=new Button[roster.Length];
            for(int i=0;i<roster.Length;i++)
            {
                int index=i;float cell=.92f/roster.Length;float left=.04f+i*cell;
                choices[i]=GameUi.Button(roster[i].displayName+"\n"+(roster[i].needle?"Agulha":"Bolsa"),safe,new Vector2(left,.33f),new Vector2(left+cell-.007f,.43f),()=>Choose(index));
                choices[i].GetComponentInChildren<Text>().fontSize=20;
            }
            canvas.gameObject.SetActive(false);
        }
        public void Open()
        {
            Build();draft.Clear();draft.AddRange(PartySession.Team);selected=0;canvas.gameObject.SetActive(true);Refresh();
            EventSystem.current?.SetSelectedGameObject(slots[0].gameObject);
        }
        public void Close(){if(canvas)canvas.gameObject.SetActive(false);}
        public bool Assign(int slot,string id)
        {
            if(slot<0 || slot>draft.Count || slot>=4 || !PartyController.Instance.Character(id))return false;
            int existing=draft.IndexOf(id);
            if(HoAndTheBells.World.CampaignStore.Active && slot<draft.Count && (draft[slot]=="ho" || draft[slot]=="grao") && existing<0){description.text="Ho e Grão permanecem juntos. Use um dos espaços livres.";return false;}
            if(existing==slot)return true;
            if(existing>=0)
            {
                if(slot>=draft.Count)return false;
                string swap=draft[slot];draft[slot]=id;draft[existing]=swap;
            }
            else if(slot==draft.Count)draft.Add(id);else draft[slot]=id;
            Refresh();return true;
        }
        private void Choose(int index)
        {
            string id=PartyController.Instance.roster[index].id;
            if(selected>draft.Count)selected=draft.Count;
            Assign(selected,id);
        }
        private void Move(int delta)
        {
            int next=selected+delta;if(selected>=draft.Count || next<0 || next>=draft.Count)return;
            string id=draft[selected];draft[selected]=draft[next];draft[next]=id;selected=next;Refresh();
        }
        private void Remove()
        {
            if(draft.Count<=2 || selected>=draft.Count){description.text="Mantenha pelo menos dois integrantes.";return;}
            if(HoAndTheBells.World.CampaignStore.Active && (draft[selected]=="ho" || draft[selected]=="grao")){description.text="Ho e Grão permanecem juntos na aventura.";return;}
            draft.RemoveAt(selected);selected=Mathf.Min(selected,draft.Count);Refresh();
        }
        public bool Confirm()
        {
            if(!PartyController.Instance.CommitTeam(draft.ToArray()))return false;
            zone.Close();return true;
        }
        private void Refresh()
        {
            if(!canvas)return;
            description.text="Selecione um slot e depois um gato. Integrantes já escolhidos trocam de posição.";
            for(int i=0;i<4;i++)
            {
                slots[i].GetComponentInChildren<Text>().text=(i+1)+" · "+(i<draft.Count?PartyController.Instance.Character(draft[i]).displayName:"Vazio");
                slots[i].GetComponent<Image>().color=i==selected?new Color(.5f,.52f,.2f):new Color(.18f,.32f,.33f);
            }
        }
        private void OnDestroy(){if(canvas)Destroy(canvas.gameObject);}
    }
}
