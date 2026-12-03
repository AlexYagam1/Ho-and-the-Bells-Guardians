using HoAndTheBells.Player;
using HoAndTheBells.NPC;
using UnityEngine;

namespace HoAndTheBells.Audio
{
    public sealed class MovementAudio : MonoBehaviour
    {
        public MovementSounds sounds;
        public AudioSource[] voices;
        public bool localPlayer;
        public int PlayedCount {get;private set;}
        public MovementCue LastCue {get;private set;}
        private readonly int[] last={-1,-1,-1};
        private AdventurePlayerMotor motor;
        private CatNpcAirTraversal traversal;
        private ShowcaseCircuit circuit;

        private void OnEnable()
        {
            motor=GetComponent<AdventurePlayerMotor>();traversal=GetComponent<CatNpcAirTraversal>();circuit=GetComponent<ShowcaseCircuit>();
            if(motor)motor.MovementSound+=Play;
            if(traversal)traversal.MovementSound+=Play;
            if(circuit)circuit.MovementSound+=Play;
        }
        private void OnDisable()
        {
            if(motor)motor.MovementSound-=Play;
            if(traversal)traversal.MovementSound-=Play;
            if(circuit)circuit.MovementSound-=Play;
            if(voices!=null)foreach(var voice in voices)if(voice)voice.Stop();
        }
        private void Play(MovementCue cue)=>PlayCue(cue);
        public bool PlayCue(MovementCue cue)
        {
            if(!sounds || voices==null || voices.Length==0 || Time.timeScale<=0 || AudioListener.pause)return false;
            if(!localPlayer && Camera.main && Vector3.Distance(Camera.main.transform.position,transform.position)>28)return false;
            var clips=sounds.Clips(cue);if(clips==null || clips.Length==0)return false;
            int index=Random.Range(0,clips.Length);
            if(clips.Length>1 && index==last[(int)cue])index=(index+1)%clips.Length;
            last[(int)cue]=index;
            if(!clips[index])return false;
            AudioSource selected=null;
            foreach(var voice in voices)if(voice && !voice.isPlaying){selected=voice;break;}
            if(!selected)return false; // Bounded pool: never allocate an extra voice during gameplay.
            selected.outputAudioMixerGroup=sounds.output;
            selected.spatialBlend=localPlayer?0:1;selected.dopplerLevel=0;
            selected.pitch=Random.Range(.96f,1.04f);selected.clip=clips[index];
            selected.volume=(cue==MovementCue.Dash?.65f:.8f)*(localPlayer?1:.7f)*Random.Range(.94f,1);
            selected.Play();PlayedCount++;LastCue=cue;return true;
        }
    }
}
