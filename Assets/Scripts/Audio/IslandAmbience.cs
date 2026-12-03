using HoAndTheBells.Player;
using UnityEngine;

namespace HoAndTheBells.Audio
{
    public sealed class IslandAmbience : MonoBehaviour
    {
        public AudioSource[] layers;
        public float[] levels;
        public AudioSource birdSource;
        public AudioClip[] birds;
        public bool menu;
        public int BirdCalls {get;private set;}
        private float fade,nextBird;
        private int lastBird=-1;
        private AdventurePlayerInput input;
        private void Start()
        {
            input=FindAnyObjectByType<AdventurePlayerInput>();
            for(int i=0;i<layers.Length;i++)
            {
                var source=layers[i];if(!source || !source.isActiveAndEnabled || !source.clip)continue;
                source.volume=0;source.loop=true;source.time=Random.Range(0,source.clip.length);source.Play();
            }
            nextBird=Time.time+Random.Range(4,9);
        }
        private void Update()
        {
            if(Time.timeScale<=0 || AudioListener.pause)return;
            float target=input && (input.DialogueActive || input.PortalActive)? .45f:1;
            fade=Mathf.MoveTowards(fade,target,Time.deltaTime/2);
            for(int i=0;i<layers.Length;i++)if(layers[i])layers[i].volume=levels[i]*fade;
            if(Time.time<nextBird || !birdSource || birds==null || birds.Length==0)return;
            nextBird=Time.time+Random.Range(menu?12:7,menu?22:17);
            int index=Random.Range(0,birds.Length);if(index==lastBird && birds.Length>1)index=(index+1)%birds.Length;lastBird=index;
            var camera=Camera.main;
            if(camera)birdSource.transform.position=camera.transform.position+Quaternion.Euler(0,Random.Range(0,360),0)*new Vector3(9,7,0);
            birdSource.pitch=Random.Range(.95f,1.05f);birdSource.volume=(menu?.3f:.65f)*fade;
            birdSource.clip=birds[index];birdSource.Play();BirdCalls++;
        }
        private void OnDisable()
        {
            if(layers!=null)foreach(var source in layers)if(source)source.Stop();
            if(birdSource)birdSource.Stop();
        }
    }
}
