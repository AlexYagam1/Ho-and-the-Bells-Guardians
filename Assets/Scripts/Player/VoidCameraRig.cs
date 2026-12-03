using Unity.Cinemachine;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HoAndTheBells.Player
{
    [DefaultExecutionOrder(-40)]
    public sealed class VoidCameraRig : MonoBehaviour
    {
        [SerializeField] private CinemachineCamera recoveryCamera;
        [SerializeField] private GameObject playerVisual;
        [SerializeField] private Vector3 recoveryOffset = new Vector3(1.3f, 2.1f, -2.4f);
        [SerializeField, Min(0)] private float upwardTravel = 3f;
        [SerializeField, Min(.01f)] private float returnBlendSeconds = .35f;
        [SerializeField] private Color grayTint = new Color(.45f, .45f, .45f, 1);
        [SerializeField, Range(0, 1)] private float blinkOpacity = .8f;
        private CinemachineBrain brain;
        private CinemachineBlendDefinition previousBlend;
        private bool active, falling, returning;
        private float fallTime, fallDuration, returnRemaining;
        private Vector3 fallCameraStart;
        private Renderer[] renderers;
        private MaterialPropertyBlock[] originals;
        private MaterialPropertyBlock tint;
        private Material[][] originalMaterials, blinkMaterials;
        private readonly Dictionary<Material, Material> transparentMaterials = new Dictionary<Material, Material>();
        private bool grayApplied;
        private Animator animator;
        private AdventurePlayerMotor motor;
        private CharacterController capsule;
        public bool Active => active;
        public float ReturnBlendSeconds => returnBlendSeconds;

        private void Awake()
        {
            brain = Camera.main.GetComponent<CinemachineBrain>();
            recoveryCamera.enabled = false;
            CacheRenderers();
            var appearance=playerVisual.GetComponent<HoAndTheBells.NPC.CatAppearance>();if(appearance)appearance.VisualChanged+=CacheRenderers;
            tint = new MaterialPropertyBlock();
            animator = playerVisual.GetComponent<Animator>();
            motor = GetComponent<AdventurePlayerMotor>();
            capsule = GetComponent<CharacterController>();
        }
        private void CacheRenderers()
        {
            renderers = playerVisual.GetComponentsInChildren<Renderer>(true);
            originals = new MaterialPropertyBlock[renderers.Length];
            originalMaterials = new Material[renderers.Length][];
            blinkMaterials = new Material[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++)
            {
                originals[i] = new MaterialPropertyBlock();
                renderers[i].GetPropertyBlock(originals[i]);
                originalMaterials[i] = renderers[i].sharedMaterials;
            }
        }

        public void BeginFall(float duration)
        {
            Begin(); falling = true; fallTime = 0; fallDuration = Mathf.Max(.01f, duration);
            var output = Camera.main.transform;
            fallCameraStart = output.position + transform.rotation * recoveryOffset;
            if (animator != null) animator.CrossFadeInFixedTime("FallJump", .1f);
            PositionCamera();
        }

        public void ShowRecovery()
        {
            Begin(); falling = false;
            if (animator != null)
            {
                animator.SetBool("Airborne", false); animator.SetFloat("Speed", 0);
                animator.Play("Idle");
            }
            PositionCamera();
        }

        private void Begin()
        {
            if (!active)
            {
                previousBlend = brain.DefaultBlend;
                active = true;
                brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0);
            }
            returning = false;
            playerVisual.SetActive(true);
            recoveryCamera.Priority = 200;
            recoveryCamera.enabled = true;
        }

        public void SetGray(bool gray)
        {
            if (renderers == null || grayApplied == gray) return;
            grayApplied = gray;
            var pulseTint = grayTint;
            pulseTint.a *= blinkOpacity;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                if (!gray)
                {
                    renderers[i].sharedMaterials = originalMaterials[i];
                    renderers[i].SetPropertyBlock(originals[i]);
                    continue;
                }
                if (blinkMaterials[i] == null)
                {
                    blinkMaterials[i] = new Material[originalMaterials[i].Length];
                    for (int slot = 0; slot < blinkMaterials[i].Length; slot++)
                        blinkMaterials[i][slot] = TransparentVersion(originalMaterials[i][slot]);
                }
                renderers[i].sharedMaterials = blinkMaterials[i];
                renderers[i].GetPropertyBlock(tint);
                tint.SetColor("_BaseColor", pulseTint);
                tint.SetColor("_Color", pulseTint);
                tint.SetTexture("_BaseMap", Texture2D.whiteTexture);
                tint.SetTexture("_MainTex", Texture2D.whiteTexture);
                renderers[i].SetPropertyBlock(tint);
            }
        }

        private Material TransparentVersion(Material original)
        {
            if (original == null) return null;
            if (transparentMaterials.TryGetValue(original, out var cached)) return cached;
            // URP Lit needs transparent render state as well as alpha; changing color alone stays opaque.
            var material = new Material(original) { name = original.name + " (Recovery Blink)", hideFlags = HideFlags.DontSave };
            material.SetFloat("_Surface", 1);
            material.SetFloat("_Blend", 0);
            material.SetFloat("_AlphaClip", 0);
            material.SetFloat("_BlendModePreserveSpecular", 0);
            material.SetFloat("_AlphaToMask", 0);
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_SrcBlendAlpha", (int)BlendMode.One);
            material.SetInt("_DstBlendAlpha", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_ALPHATEST_ON");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.DisableKeyword("_ALPHAMODULATE_ON");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetShaderPassEnabled("DepthOnly", false);
            material.SetShaderPassEnabled("ShadowCaster", false);
            transparentMaterials.Add(original, material);
            return material;
        }

        public void ReturnToFirstPerson()
        {
            if (!active) return;
            SetGray(false);
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, returnBlendSeconds);
            recoveryCamera.enabled = false;
            returning = true; returnRemaining = returnBlendSeconds + .05f;
        }

        private void LateUpdate()
        {
            if (!active || Time.timeScale <= 0) return;
            if (!falling && animator != null)
            {
                animator.SetFloat("Speed", Vector3.ProjectOnPlane(capsule.velocity, Vector3.up).magnitude, .12f, Time.deltaTime);
                animator.SetBool("Airborne", !motor.IsGrounded);
            }
            if (returning)
            {
                returnRemaining -= Time.deltaTime;
                if (returnRemaining <= 0) Cancel();
                return;
            }
            if (falling) fallTime += Time.deltaTime;
            PositionCamera();
        }

        private void PositionCamera()
        {
            var focus = transform.position + Vector3.up * .9f;
            Vector3 desired;
            if (falling)
                desired = fallCameraStart + Vector3.up * (upwardTravel * Mathf.Clamp01(fallTime / fallDuration));
            else
            {
                desired = transform.position + transform.rotation * recoveryOffset;
                var delta = desired - focus;
                float distance = delta.magnitude;
                foreach (var hit in Physics.SphereCastAll(focus, .18f, delta.normalized, distance,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    if (hit.transform.IsChildOf(transform)) continue;
                    distance = Mathf.Min(distance, Mathf.Max(.1f, hit.distance - .08f));
                }
                desired = focus + delta.normalized * distance;
            }
            var rotation = Quaternion.LookRotation(focus - desired);
            recoveryCamera.transform.SetPositionAndRotation(desired, rotation);
            recoveryCamera.ForceCameraPosition(desired, rotation);
        }

        public void Cancel()
        {
            if (!active) return;
            // Scene roots can be destroyed in either order during a load or Play Mode exit.
            active = falling = returning = false;
            SetGray(false);
            if (recoveryCamera != null) recoveryCamera.enabled = false;
            if (playerVisual != null) playerVisual.SetActive(false);
            if (brain != null) brain.DefaultBlend = previousBlend;
        }
        private void OnDisable() { Cancel(); SetGray(false); }
        private void OnDestroy()
        {
            if(playerVisual){var appearance=playerVisual.GetComponent<HoAndTheBells.NPC.CatAppearance>();if(appearance)appearance.VisualChanged-=CacheRenderers;}
            foreach (var material in transparentMaterials.Values)
                if (material != null) Destroy(material);
            transparentMaterials.Clear();
        }
    }
}
