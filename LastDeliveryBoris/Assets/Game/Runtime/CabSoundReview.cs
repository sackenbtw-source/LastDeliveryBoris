using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Boris
{
    public sealed partial class DeliveryGame
    {
        IEnumerator CheckCabAudio()
        {
            var source=cabRadio.Speaker;
            int count=cabRadio.TrackCount;
            Check(count>1 && source.spatialBlend==1 && source.dopplerLevel==0 &&
                source.GetComponent<AudioHighPassFilter>() && source.GetComponent<AudioLowPassFilter>() &&
                view.transform.InverseTransformPoint(source.transform.position).x>.4f,
                "radio is a band-limited point source at the right receiver");
            var heard=new HashSet<AudioClip>();
            AudioClip last=null;
            for(int i=0;i<=count;i++){
                float timeout=Time.realtimeSinceStartup+9;
                while((!source.isPlaying || source.clip==last) && Time.realtimeSinceStartup<timeout)yield return null;
                if(!source.isPlaying || source.clip==last){Check(false,"radio failed to advance after a track ended");break;}
                last=source.clip;
                Check(last.length>10 && (i==count || heard.Add(last)),"decoded playlist track "+(i+1)+" of "+count+" before/after reshuffle");
                if(i==count)break;
                source.time=Mathf.Max(0,last.length-.20f);
            }
            if(last && source.isPlaying){
                int music=sound.Music,effects=sound.Effects;
                sound.SetLevel(true,95);sound.SetLevel(false,0);
                source.time=Mathf.Min(28,last.length*.4f);
                var rotation=view.transform.localRotation;
                var samples=new float[1024];double[] energy=new double[4];
                for(int direction=0;direction<2;direction++){
                    view.transform.localRotation=Quaternion.Euler(0,180*direction,0);
                    yield return new WaitForSecondsRealtime(.42f);
                    for(int i=0;i<16;i++){
                        for(int channel=0;channel<2;channel++){
                            AudioListener.GetOutputData(samples,channel);
                            foreach(float sample in samples)energy[2*direction+channel]+=sample*sample;
                        }
                        yield return null;
                    }
                }
                view.transform.localRotation=rotation;
                Check(energy[1]>energy[0]*1.3 && energy[2]>energy[3]*1.3,
                    $"radio stereo output swaps ears when turning: forward L/R {energy[0]:F2}/{energy[1]:F2}, back {energy[2]:F2}/{energy[3]:F2}");
                sound.SetLevel(true,0);sound.SetLevel(false,100);
                yield return new WaitForSecondsRealtime(.35f);
                float airPeak=0,mechanicalPeak=0;
                for(int take=0;take<2;take++){
                    if(take==1){foley.Crane("MagnetOn",freight);foley.Cargo("LockOn");}
                    for(int i=0;i<12;i++){
                        AudioListener.GetOutputData(samples,0);
                        foreach(float sample in samples){
                            if(take==0)airPeak=Mathf.Max(airPeak,Mathf.Abs(sample));
                            else mechanicalPeak=Mathf.Max(mechanicalPeak,Mathf.Abs(sample));
                        }
                        yield return null;
                    }
                }
                Check(airPeak>.001f && mechanicalPeak>airPeak*1.25f && mechanicalPeak<.999f,
                    $"winter bed and loading transients reach the listener with headroom: peak {airPeak:F3}/{mechanicalPeak:F3}");
                sound.SetLevel(true,music);sound.SetLevel(false,effects);
            }
            var pos=new Vector2(AlaskaWorld.X(2950),2950);
            squall.Reset();squall.Update(true,pos,true,0);
            float startIntensity=squall.Intensity;
            squall.Update(true,pos,true,8);float rising=squall.Intensity;
            squall.Update(true,pos,true,18);
            Check(startIntensity==0 && rising>.01f && rising<.30f && squall.Intensity>rising+.30f,
                $"blizzard ramps from clear through light snow into a squall: {startIntensity:F2}/{rising:F2}/{squall.Intensity:F2}");
            squall.Reset();
            Check(ImpactText("Snow verge core")=="Удар о сугроб. Груз повреждён." &&
                ImpactText("Unnamed Object 23")=="Столкновение с препятствием. Груз повреждён.","localized snow and unknown obstacle messages");
        }
    }
}
