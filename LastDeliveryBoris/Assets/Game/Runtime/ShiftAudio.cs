using UnityEngine;

namespace Boris
{
    internal sealed class ShiftAudio
    {
        readonly AudioSource music;
        readonly string prefix;
        float mix;
        bool dirty;
        public int Music { get; private set; }
        public int Effects { get; private set; }
        public float EffectsGain => Gain(Effects);
        public float MusicGain=>Gain(Music);

        public ShiftAudio(GameObject host, string preferencePrefix)
        {
            prefix=preferencePrefix;
            Music=Mathf.Clamp(PlayerPrefs.GetInt(prefix+".Music",65),0,100);
            Effects=Mathf.Clamp(PlayerPrefs.GetInt(prefix+".Effects",100),0,100);
            music=host.AddComponent<AudioSource>();
            music.playOnAwake=false;
            music.loop=true;
            music.volume=0;
            music.clip=Resources.Load<AudioClip>("Audio/NightShift");
            music.Play();
        }

        static float Gain(int percent) => Mathf.Pow(percent*.01f,2);

        public void SetLevel(bool musicChannel,int percent)
        {
            percent=Mathf.Clamp(percent,0,100);
            if(percent==(musicChannel?Music:Effects))return;
            if(musicChannel)Music=percent;else Effects=percent;
            dirty=true;
            music.volume=mix*Gain(Music);
        }

        public void Tick(bool foreground,float dt)
        {
            mix=Mathf.MoveTowards(mix,foreground?.52f:0,dt*.66f);
            music.volume=mix*Gain(Music);
        }

        public void Save()
        {
            if(!dirty)return;
            PlayerPrefs.SetInt(prefix+".Music",Music);
            PlayerPrefs.SetInt(prefix+".Effects",Effects);
            PlayerPrefs.Save();
            dirty=false;
        }
    }
}
