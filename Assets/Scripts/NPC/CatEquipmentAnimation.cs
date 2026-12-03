using System.Linq;
using UnityEngine;

namespace HoAndTheBells.NPC
{
    // Keep the Animator component stable: traversal, dialogue and the showcase retain its reference.
    public sealed class CatEquipmentAnimation : MonoBehaviour
    {
        public GameObject backpackModel,needleModel;
        public RuntimeAnimatorController backpackController,needleController;
        [SerializeField,HideInInspector] private bool usingNeedle;
        public void RefreshSource()
        {
            bool target=GetComponent<CatAppearance>()?.needle??usingNeedle;
            usingNeedle=!target;Apply(target);GetComponent<CatAppearance>()?.Apply();
        }

        public void Apply(bool needle)
        {
            if(usingNeedle==needle)return;
            var source=needle?needleModel:backpackModel;
            var controller=needle?needleController:backpackController;
            var animator=GetComponent<Animator>();
            if(!source || !controller || !animator)return;
#if UNITY_EDITOR
            if(!Application.isPlaying)
            {
                var instanceRoot=UnityEditor.PrefabUtility.GetOutermostPrefabInstanceRoot(gameObject);
                if(instanceRoot)UnityEditor.PrefabUtility.UnpackPrefabInstance(instanceRoot,UnityEditor.PrefabUnpackMode.Completely,UnityEditor.InteractionMode.AutomatedAction);
            }
#endif
            bool live=Application.isPlaying && animator.isInitialized;
            var state=live?animator.GetCurrentAnimatorStateInfo(0):default;
            float speed=live?animator.GetFloat("Speed"):0;
            bool airborne=live && animator.GetBool("Airborne");
            bool enabled=animator.enabled;animator.enabled=false;
            foreach(var child in transform.Cast<Transform>().ToArray())
            {
                child.gameObject.SetActive(false);child.SetParent(null);
                Remove(child.gameObject);
            }
            var instance=Instantiate(source);
            var imported=instance.GetComponent<Animator>();
            if(imported) { imported.enabled=false;animator.avatar=imported.avatar; }
            foreach(var child in instance.transform.Cast<Transform>().ToArray())child.SetParent(transform,false);
            Remove(instance);
            animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;
            animator.enabled=enabled;usingNeedle=needle;
            if(Application.isPlaying && animator.isActiveAndEnabled)
            {
                animator.Rebind();animator.SetFloat("Speed",speed);animator.SetBool("Airborne",airborne);
                if(live && animator.HasState(0,state.fullPathHash))animator.Play(state.fullPathHash,0,state.normalizedTime);
                animator.Update(0);
            }
        }
        private static void Remove(GameObject obj)
        { if(Application.isPlaying)Destroy(obj);else DestroyImmediate(obj); }
    }
}
