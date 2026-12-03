using UnityEngine;

namespace HoAndTheBells.Player
{
    [ExecuteAlways, RequireComponent(typeof(Camera))]
    public sealed class CameraRenderDistances : MonoBehaviour
    {
        [Min(1)] public float grassDistance=65;
        [Min(1)] public float rockDistance=130;

        private void OnEnable()=>Apply();
        private void OnValidate()=>Apply();

        public void Apply()
        {
            var camera=GetComponent<Camera>();
            if(!camera)return;
            // Camera.layerCullDistances is runtime state, not serialized into the scene.
            var distances=camera.layerCullDistances;
            int grass=LayerMask.NameToLayer("AmbientGrass"),rocks=LayerMask.NameToLayer("AmbientRocks");
            if(grass>=0)distances[grass]=grassDistance;
            if(rocks>=0)distances[rocks]=rockDistance;
            camera.layerCullDistances=distances;
            camera.useOcclusionCulling=true;
        }
    }
}
