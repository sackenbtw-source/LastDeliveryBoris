using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace Boris
{
    internal sealed class CabRadio:MonoBehaviour
    {
        readonly List<string> library=new(),bag=new();
        readonly System.Random random=new();
        AudioSource speaker,hiss;
        AudioClip decoded,dial;
        Coroutine loading;
        bool on,paused,ready;
        float blend;
        string previous;
        internal AudioSource Speaker=>speaker;
        internal int TrackCount=>library.Count;

        public void Configure()
        {
            speaker=gameObject.AddComponent<AudioSource>();speaker.playOnAwake=false;speaker.volume=0;
            speaker.spatialBlend=1;speaker.dopplerLevel=0;speaker.spread=0;speaker.minDistance=1.5f;speaker.maxDistance=8;
            gameObject.AddComponent<AudioHighPassFilter>().cutoffFrequency=235;
            gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency=3250;
            gameObject.AddComponent<AudioDistortionFilter>().distortionLevel=.085f;
            hiss=gameObject.AddComponent<AudioSource>();hiss.spatialBlend=1;hiss.minDistance=1.5f;hiss.maxDistance=8;
            hiss.dopplerLevel=0;hiss.loop=true;hiss.volume=0;hiss.clip=Resources.Load<AudioClip>("Audio/Winter/RadioHiss");hiss.Play();
            dial=Resources.Load<AudioClip>("Audio/Winter/RadioDial");
            string folder=Path.Combine(Path.GetDirectoryName(Application.dataPath),"Радио");
            if(Directory.Exists(folder)){
                foreach(string file in Directory.GetFiles(folder)){
                    if(Format(file)!=AudioType.UNKNOWN)library.Add(new Uri(file).AbsoluteUri);
                }
            }
            if(library.Count==0){
                const string site="https://shufutinsky.ru/wp-content/uploads/2019/08/";
                foreach(string item in new[]{"Gulyaj-Dusha-Gulyaj-Dusha","Bum-Bum-Eh-Tsyganka","Bum-Bum-Mardzhandzha","Nakolochka-Ya-Poedu-Na-Yug","Ataman-Zahodite-K-Nam-Na-Ogonek"})
                    library.Add(site+item+".mp3");
            }
        }
        static AudioType Format(string path)
        {
            switch(Path.GetExtension(path).ToLowerInvariant()){
                case ".mp3":return AudioType.MPEG;
                case ".wav":return AudioType.WAV;
                case ".ogg":return AudioType.OGGVORBIS;
                default:return AudioType.UNKNOWN;
            }
        }
        string TakeNext()
        {
            if(bag.Count==0){
                bag.AddRange(library);
                for(int i=bag.Count-1;i>0;i--){int j=random.Next(i+1);(bag[i],bag[j])=(bag[j],bag[i]);}
                if(bag.Count>1 && bag[bag.Count-1]==previous)(bag[0],bag[bag.Count-1])=(bag[bag.Count-1],bag[0]);
            }
            int last=bag.Count-1;string next=bag[last];bag.RemoveAt(last);return next;
        }
        public void Tick(bool enabled,float musicGain,float dt)
        {
            on=enabled;
            blend=Mathf.MoveTowards(blend,on?1:0,dt*1.6f);
            speaker.volume=.71f*blend*musicGain;hiss.volume=(.010f+(loading!=null?.04f:0))*blend*musicGain;
            if(!on){
                if(blend<=0 && speaker.isPlaying){speaker.Pause();paused=true;}
                return;
            }
            if(paused){speaker.UnPause();paused=false;}
            if(ready){speaker.Play();hiss.PlayOneShot(dial,1.1f);ready=false;}
            if(speaker.isPlaying || loading!=null || library.Count==0)return;
            loading=StartCoroutine(Tune());
        }
        IEnumerator Tune()
        {
            yield return null;
            string url=TakeNext();
            using(var request=UnityWebRequestMultimedia.GetAudioClip(url,Format(url))){
                request.timeout=18;
                yield return request.SendWebRequest();
                var clip=request.result==UnityWebRequest.Result.Success?DownloadHandlerAudioClip.GetContent(request):null;
                if(clip && clip.length>1){
                    speaker.Stop();speaker.clip=null;if(decoded)Destroy(decoded);
                    decoded=clip;previous=url;speaker.clip=decoded;paused=false;ready=true;
                    Debug.Log("CAB RADIO READY "+Uri.UnescapeDataString(Path.GetFileNameWithoutExtension(url))+" "+clip.length.ToString("F1")+"s");
                }else{
                    if(clip)Destroy(clip);
                    Debug.LogWarning("Радио пропустило недоступную запись: "+Uri.UnescapeDataString(Path.GetFileName(url)));
                    library.Remove(url);
                }
            }
            loading=null;
        }
        void OnDestroy(){if(decoded)Destroy(decoded);}
    }
}
