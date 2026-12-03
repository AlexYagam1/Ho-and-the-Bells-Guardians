using UnityEngine;

namespace HoAndTheBells.NPC
{
    [ExecuteAlways]
    public sealed class CatAppearance : MonoBehaviour
    {
        public static readonly string[] Models = {"G.Calda Fina", "G.Calda Grossa", "G.Calda Grossa-Gordo", "G.Calda Reta"};
        [Range(0,3)] public int model;
        public bool needle;
        public CatPalette palette;
        public CatPersonality personality;
        private CatPalette applied;
        public event System.Action VisualChanged;
        public void Apply()
        {
            var chosen = personality && personality.Palette ? personality.Palette : palette;
            if (!chosen) return;
            GetComponent<CatEquipmentAnimation>()?.Apply(needle);
            applied=chosen;
            int shape = Mathf.Clamp(model,0,3), accessory = shape == 2 ? 1 : 0;
            foreach (var renderer in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                string name = renderer.name;
                bool body = name.StartsWith("G.Calda");
                bool bag = name.StartsWith("Bolsa"), strap = name.StartsWith("AlçaBolsa");
                bool isNeedle = name == "Agulha";
                bool active = body ? name == Models[shape] : isNeedle ? needle :
                    (bag || strap) && !needle && name.EndsWith(".001") == (accessory == 1);
                renderer.gameObject.SetActive(active);
                if (body) renderer.sharedMaterial = chosen.bodies[shape];
                else if (bag) renderer.sharedMaterial = chosen.backpacks[accessory];
                else if (strap) renderer.sharedMaterial = chosen.straps[accessory];
                else if (isNeedle) renderer.sharedMaterial = chosen.needle;
                renderer.updateWhenOffscreen = false;
                // Conservative rest/bone animation envelope in the imported mesh's unscaled coordinates.
                renderer.localBounds = new Bounds(new Vector3(0,2,0),new Vector3(12,12,12));
            }
            foreach (var animator in GetComponentsInChildren<Animator>(true))
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            VisualChanged?.Invoke();
        }
        private void OnEnable() { if(Application.isPlaying)Apply();else applied=null; }
        private void OnValidate() { applied=null; }
        private void Update() { if((personality && personality.Palette?personality.Palette:palette)!=applied)Apply(); }
    }
}
