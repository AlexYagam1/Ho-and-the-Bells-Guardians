using HoAndTheBells.UI;
using UnityEngine;
using UnityEngine.UI;
namespace HoAndTheBells.World
{
    public sealed class GemNotice : MonoBehaviour
    {
        private Text label;
        private Canvas canvas;
        private float until;
        private static GemNotice instance;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]private static void Reset()=>instance=null;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create(){if(instance)return;var root=new GameObject("Avisos de joias");instance=root.AddComponent<GemNotice>();DontDestroyOnLoad(root);}
        private void Awake()
        {
            canvas=GameUi.Canvas("Joia adquirida",160);canvas.transform.SetParent(transform,false);
            label=GameUi.Label("",canvas.transform,new Vector2(.2f,.69f),new Vector2(.8f,.79f),30);label.alignment=TextAnchor.MiddleCenter;
            GemProgress.Acquired+=Show;
        }
        private void Show(string id)
        {
            label.text=id=="ruby"?"RUBI RECEBIDO · Fase 1 liberada":id=="sapphire"?"SAFIRA COLETADA · Requisito da fase 2 obtido":"ESMERALDA COLETADA";
            label.color=id=="ruby"?new Color(1,.35f,.4f):id=="sapphire"?new Color(.35f,.75f,1):new Color(.3f,1,.6f);until=Time.unscaledTime+5;
        }
        private void Update(){if(label)label.enabled=Time.unscaledTime<until && !(CampaignScene.Instance?.Sequencing??false);}
        private void OnDestroy(){GemProgress.Acquired-=Show;if(instance==this)instance=null;}
    }
}
