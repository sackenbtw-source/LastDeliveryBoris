using System.Collections.Generic;
using UnityEngine;

namespace Boris
{
    internal sealed class VehicleSound
    {
        readonly Dictionary<string,AudioClip> clips=new();
        readonly AudioSource motor,console,rollers,powder,air,spindrift,winch,hook,deck,chassis;
        readonly AudioLowPassFilter cabinAir;
        readonly AudioSource outdoors,window;
        readonly System.Random weatherRandom=new(458);
        Vector3 branchPosition;
        float branchWait=13,gritWait=6,iceWait=3;
        float effects=1,craneSpeed,lastX,lastH,trackMix,snowMix,shakeTime;
        bool craneWasActive;
        public AudioSource Motor=>motor;
        public AudioSource Console=>console;

        public VehicleSound(Transform cab)
        {
            foreach(var clip in Resources.LoadAll<AudioClip>("Audio/Winter"))clips.Add(clip.name,clip);
            motor=Loop(cab,"Diesel",new Vector3(0,.72f,.88f),.65f);
            rollers=Loop(cab,"Tracks",new Vector3(-.25f,.18f,-.05f),.55f);
            powder=Loop(cab,"Powder",new Vector3(.35f,.2f,.15f),.6f);
            air=Loop(cab,"NightAir",Vector3.zero,0);cabinAir=air.gameObject.AddComponent<AudioLowPassFilter>();
            spindrift=Loop(cab,"Spindrift",Vector3.zero,0);
            winch=Loop(cab,"Winch",new Vector3(0,2.4f,2.3f),1);
            console=Emitter(cab,"Panel keys",new Vector3(0,1.15f,.25f),.55f);
            console.clip=clips["Switch"];
            hook=Emitter(cab,"Magnet and carriage",Vector3.zero,1);
            deck=Emitter(cab,"Locks and cargo",FreightRig.Deck,1);
            chassis=Emitter(cab,"Chassis",new Vector3(0,.55f,.5f),.55f);
            outdoors=Emitter(cab,"Spruce in the wind",Vector3.zero,1);outdoors.minDistance=5;outdoors.maxDistance=40;
            window=Emitter(cab,"Snow on glass",new Vector3(-.69f,1.65f,.4f),.85f);
        }
        static AudioSource Emitter(Transform cab,string name,Vector3 position,float spatial)
        {
            var go=new GameObject(name);go.transform.SetParent(cab,false);go.transform.localPosition=position;
            var s=go.AddComponent<AudioSource>();s.playOnAwake=false;s.spatialBlend=spatial;s.dopplerLevel=0;
            s.minDistance=1.6f;s.maxDistance=24;s.rolloffMode=AudioRolloffMode.Logarithmic;
            return s;
        }
        AudioSource Loop(Transform cab,string id,Vector3 position,float spatial)
        {
            var s=Emitter(cab,id,position,spatial);s.clip=clips[id];s.loop=true;s.volume=0;s.Play();return s;
        }
        public void SetEffects(float gain)
        {
            effects=gain;console.volume=.40f*gain;chassis.volume=.77f*gain;deck.volume=.72f*gain;hook.volume=.83f*gain;
            outdoors.volume=.58f*gain;window.volume=.35f*gain;
        }
        public void Chassis(string id,float strength=1)=>chassis.PlayOneShot(clips[id],Mathf.Clamp01(strength));
        public void Cargo(string id,float strength=1)=>deck.PlayOneShot(clips[id],Mathf.Clamp01(strength));
        public void Crane(string id,FreightRig rig)
        {
            hook.transform.localPosition=new Vector3(rig.Carriage,rig.Height,2.3f);
            hook.PlayOneShot(clips[id]);
        }
        public void Tick(DeliveryGame.Phase phase,bool power,int leg,VehicleMotor drive,FreightRig rig,float storm,float dt)
        {
            bool driving=phase==DeliveryGame.Phase.Active;
            bool indoors=phase==DeliveryGame.Phase.Won;
            float speed=Mathf.Abs(drive.Speed);
            float tread=driving?Mathf.Clamp01((Mathf.Abs(drive.LeftSpeed)+Mathf.Abs(drive.RightSpeed))*.105f):0;
            float depth=FinalRoad.SnowDepth(drive.Position);
            float loose=Mathf.Clamp01(Mathf.Abs(AlaskaWorld.LateralDistance(drive.Position))/8+depth*.7f);
            trackMix=Mathf.MoveTowards(trackMix,tread,dt*2);
            snowMix=Mathf.MoveTowards(snowMix,loose,dt);
            motor.pitch=.82f+tread*.49f;
            motor.volume=Mathf.MoveTowards(motor.volume,((power && driving)?.22f+.24f*tread:0)*effects,dt*2);
            if(effects<=0)motor.volume=0;
            rollers.pitch=.69f+1.10f*trackMix;rollers.volume=(.50f-.20f*snowMix)*Mathf.Sqrt(trackMix)*effects;
            powder.pitch=.79f+.40f*trackMix;powder.volume=(.08f+.37f*snowMix)*trackMix*effects;
            cabinAir.cutoffFrequency=indoors?750:2450;
            air.volume=(indoors?.088f:.17f)*(1-.37f*storm)*effects;
            spindrift.volume=indoors?.045f*storm*effects:(.016f+.35f*storm+.055f*tread)*effects;
            bool active=driving && power && rig.Active;
            float travel=Mathf.Abs(rig.Carriage-lastX)+Mathf.Abs(rig.Height-lastH);
            float target=active && craneWasActive && dt>.0001f?Mathf.Clamp01(travel/dt):0;
            craneSpeed=Mathf.MoveTowards(craneSpeed,target,dt*5);
            lastX=rig.Carriage;lastH=rig.Height;craneWasActive=active;
            winch.transform.localPosition=new Vector3(rig.Carriage,3.15f,2.3f);
            winch.pitch=.78f+.37f*craneSpeed;winch.volume=.46f*craneSpeed*effects;
            if(driving)WinterDetails(drive.Position,speed,storm,dt);
            shakeTime-=dt;
            float rough=AlaskaWorld.Roughness(drive.Position);
            if(driving && rig.State==FreightRig.Location.Deck && speed>1.7f && rough>.12f && shakeTime<=0){
                float strength=Mathf.Clamp(.18f+rough*speed*.14f,.22f,.9f);
                Chassis("Timber",strength);
                Cargo(leg==2?"Bottles":"Cargo",strength*.83f);
                shakeTime=.34f+1.2f/Mathf.Max(2,speed);
            }
        }
        void WinterDetails(Vector2 position,float speed,float storm,float dt)
        {
            if(outdoors.isPlaying)outdoors.transform.position=branchPosition;
            branchWait-=dt;
            if(branchWait<=0){
                branchWait=18+(float)weatherRandom.NextDouble()*18;
                float nearest=35*35;
                foreach(var tree in AlaskaWorld.Trees){
                    float d=(tree.position-position).sqrMagnitude;
                    if(d>=nearest)continue;
                    nearest=d;
                    branchPosition=new Vector3(tree.position.x,AlaskaWorld.GroundY(tree.position.x,tree.position.y)+2.4f,tree.position.y);
                }
                if(nearest<35*35){
                    outdoors.transform.position=branchPosition;outdoors.pitch=.86f+.25f*(float)weatherRandom.NextDouble();
                    outdoors.PlayOneShot(clips["Spruce"]);
                }
            }
            gritWait-=dt*storm;
            if(gritWait<=0){
                gritWait=4+(float)weatherRandom.NextDouble()*6;
                window.transform.localPosition=new Vector3(weatherRandom.Next(2)==0?-.69f:.69f,1.65f,.4f);
                window.PlayOneShot(clips["WindowGrit"],.4f+.6f*storm);
            }
            iceWait=Mathf.Max(0,iceWait-dt);
            if(iceWait<=0 && speed>1.8f && FinalRoad.Ice(position)>.45f){
                iceWait=3+(float)weatherRandom.NextDouble()*7;Chassis("Ice",Mathf.Clamp01(speed*.12f));
            }
        }
    }
}
