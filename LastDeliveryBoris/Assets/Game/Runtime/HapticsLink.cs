using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;
using SDK=tact_csharp2.BhapticsSDK2Wrapper;

namespace Boris
{
    public sealed class HapticsLink:MonoBehaviour
    {
        [Serializable] public sealed class Settings
        {
            public string appId="",apiKey="";
            public bool enabled,vest=true,arms,hands,feet,gloves,visor;
            public float intensity=.45f;
        }
        public Settings config=new();
        public string ConfigPath=>Path.Combine(Application.persistentDataPath,"bhaptics-settings.json");
        public string Status {get;private set;}="Не подключено";
        public string NativeVersion {get;private set;}="не загружен";
        public string Devices {get;private set;}="нет подтверждённых устройств";
        public int Submitted {get;private set;}
        public int Rejected {get;private set;}
        public string LastEvent {get;private set;}="—";
        public bool Connected {get;private set;}
        public bool PreviewVest {get; set;}
        bool initialized,nativeAvailable;
        float poll,nextRoad,nextEngine,nextImpact;
        public static readonly string[] DeviceNames={"Жилет","Левый рукав","Правый рукав","Накладка шлема","Левая кисть (Tactosy)","Правая кисть (Tactosy)","Левая стопа","Правая стопа","TactGlove L","TactGlove R"};
        public readonly bool[] detected=new bool[10];
        void Awake()
        {
            try {if(File.Exists(ConfigPath))config=JsonUtility.FromJson<Settings>(File.ReadAllText(ConfigPath))??new();}
            catch{Status="Не удалось прочитать настройки";}
            config.intensity=Mathf.Clamp(config.intensity,.05f,.8f);
            ProbeNative();
        }
        public void ProbeNative()
        {
            try {NativeVersion=Marshal.PtrToStringAnsi(SDK.bHapticsGetVersion());nativeAvailable=true;Status=SDK.isPlayerInstalled()?"SDK готов. Нужны Player и данные приложения":"SDK готов. bHaptics Player не установлен";}
            catch(Exception e){nativeAvailable=false;Status="SDK недоступен: "+e.GetType().Name;}
        }
        void OnEnable(){DeliveryGame.Feedback+=OnFeedback;}
        void Start(){if(config.enabled)Connect();}
        void OnDisable(){DeliveryGame.Feedback-=OnFeedback;Disconnect();}
        public void Save(){try{File.WriteAllText(ConfigPath,JsonUtility.ToJson(config,true));}catch{Status="Не удалось сохранить настройки";}}
        public void Connect()
        {
            Disconnect();if(!nativeAvailable){ProbeNative();if(!nativeAvailable)return;}
            if(string.IsNullOrWhiteSpace(config.appId)||string.IsNullOrWhiteSpace(config.apiKey)){Status="Заполни App ID и API Key своего приложения";return;}
            try
            {
                if(!SDK.isPlayerRunning()){Status="Запусти bHaptics Player на этом ПК";return;}
                initialized=true;SDK.registryAndInit(config.apiKey.Trim(),config.appId.Trim(),"");
                config.enabled=true;Save();Status="Ожидание соединения с Player…";poll=0;
            }
            catch(Exception e){Status="Подключение: "+e.GetType().Name;}
        }
        void Update()
        {
            if(!initialized||Time.unscaledTime<poll)return;poll=Time.unscaledTime+1;
            try
            {
                Connected=SDK.wsIsConnected();Devices="";
                for(int i=0;i<10;i++){detected[i]=Connected&&SDK.isbHapticsConnected(i);if(detected[i])Devices+=(Devices.Length>0?", ":"")+DeviceNames[i];}
                if(Devices.Length==0)Devices="нет подтверждённых устройств";
                Status=Connected?"Связь с Player есть; устройства — ниже":"Player пока не подтвердил соединение";
            }
            catch(Exception e){Connected=false;Status="SDK: "+e.GetType().Name;}
        }
        public bool Selected(int p)=>p switch {0=>config.vest,1 or 2=>config.arms,3=>config.visor,4 or 5=>config.hands,6 or 7=>config.feet,8 or 9=>config.gloves,_=>false};
        public static int MotorCount(int position)=>position is 8 or 9?8:position==3?4:3;
        // Direct SDK patterns: no cloud event name can silently mismatch this game's code.
        // Vest path coordinates let Player adapt to X16/X40/Pro layouts.
        public static int[] Pattern(int position,float strength)
        {
            int[] motors=new int[MotorCount(position)];int value=Mathf.Clamp(Mathf.RoundToInt(strength*100),0,80);
            for(int i=0;i<motors.Length;i++)motors[i]=value;return motors;
        }
        public void Test(int position)=>Send(position,.35f,180,"ручной тест");
        public bool CanSend(int position)=>config.enabled && Connected && Selected(position)
            && (detected[position] || (position==0 && PreviewVest));
        void Send(int position,float strength,int duration,string name)
        {
            if(!CanSend(position))return;
            LastEvent=name switch { "impact"=>"удар", "rough"=>"неровность", "control"=>"пульт", "magnet"=>"магнит", "clamp"=>"замки", "delivery"=>"доставка", "engine_start"=>"пуск двигателя", _=>name };
            try
            {
                int value=Mathf.Clamp(Mathf.RoundToInt(strength*config.intensity*100),0,80);
                int result=position==0?SDK.playPath(-1,0,duration,new[]{.25f,.75f,.25f,.75f},new[]{.28f,.28f,.72f,.72f},new[]{value,value,value,value},4):SDK.playDot(-1,position,duration,Pattern(position,strength*config.intensity),MotorCount(position));
                if(result<0)Rejected++;else Submitted++;
                if(PreviewVest && position==0)Debug.Log($"VEST PREVIEW {name} value={value} duration={duration} request={result} device={detected[0]}");
            }
            catch(Exception e){Rejected++;Status="Эффект: "+e.GetType().Name;}
        }
        public void OnFeedback(string name,float strength)
        {
            if(name=="impact"&&Time.unscaledTime<nextImpact)return;
            if(name=="impact")nextImpact=Time.unscaledTime+.35f;
            strength=Mathf.Clamp01(strength);
            if(name is "impact" or "rough")
            {Send(0,strength,180,name);Send(6,strength*.7f,140,name);Send(7,strength*.7f,140,name);Send(3,strength*.2f,100,name);}
            if(name is "control" or "magnet" or "clamp" or "delivery")
            {for(int i=1;i<=2;i++)Send(i,.35f,100,name);for(int i=4;i<=5;i++)Send(i,.45f,100,name);for(int i=8;i<=9;i++)Send(i,.4f,100,name);}
            if(name is "delivery" or "engine_start")Send(0,.3f,220,name);
        }
        public void TickVehicle(bool active,float speed,float roughness)
        {
            // Parked actions (power, unloading) have their own finite pulses.
            if(!active)return;
            if(Mathf.Abs(speed)>.3f&&Time.unscaledTime>=nextEngine)
            {nextEngine=Time.unscaledTime+1.2f;Send(0,.08f,150,"двигатель");}
            if(Mathf.Abs(speed)>1&&roughness>.08f&&Time.unscaledTime>=nextRoad)
            {nextRoad=Time.unscaledTime+.40f;OnFeedback("rough",Mathf.Clamp(roughness*Mathf.Abs(speed)*.12f,.08f,.65f));}
        }
        public void StopEffects(){if(initialized)try{SDK.stopAll();}catch{}}
        public void Disconnect()
        {
            StopEffects();if(initialized)try{SDK.bHapticsShutdown();}catch{}
            initialized=Connected=false;Array.Clear(detected,0,detected.Length);Status="Отключено";
        }
        void OnApplicationFocus(bool focus){if(!focus)StopEffects();}
        void OnApplicationPause(bool paused){if(paused)StopEffects();}
        void OnApplicationQuit(){Disconnect();}
    }
}
