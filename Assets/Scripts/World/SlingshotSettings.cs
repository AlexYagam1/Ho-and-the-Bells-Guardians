using UnityEngine;

namespace HoAndTheBells.World
{
    [CreateAssetMenu(menuName="Ho & Grão/Estilingue")]
    public sealed class SlingshotSettings : ScriptableObject
    {
        public float interactionRange=2.5f,minRange=8,maxRange=40,coneAngle=60,landingRadius=1;
        public float prepareSeconds=.7f,returnSeconds=.35f;
        public float minimumApex=4,apexPerMetre=.2f;
    }
}
