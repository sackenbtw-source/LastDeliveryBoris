using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Management;

namespace Boris
{
    public sealed partial class DeliveryGame:MonoBehaviour
    {
        public enum Phase {Briefing,Active,Paused,Debrief,Won,Lost,Menu}
        public Phase phase;
        public static event Action<string,float> Feedback;
        internal Transform vehicle;
        internal Camera view;
        internal DriverInput input;
        internal MotionLink motion;
        internal HapticsLink haptics;
        bool homeMotionReview, homeVestReview;
        internal SeatedRig seat;
        internal CockpitControls controls;
        internal FreightRig freight;
        internal readonly VehicleMotor motor=new();
        UnityEngine.UI.Text dashboard,board,radio;
        CabinHUD hud;
        GameObject boardRoot;
        AudioSource engine,clickSound;
        ShiftAudio sound;
        VehicleSound foley;
        CabRadio cabRadio;
        Light[] headlights;
        internal int leg,recoveries;
        int firstLeg;
        internal float integrity=100,elapsed,finalClock=FinalRoad.DepartureWindow,score;
        bool finalDeparted;
        FinalSnow squall;
        float lastGroundZ,impact,impactCooldown,messageTime=12;
        internal bool power,park=true,autoTest,reviewCapture;
        bool diagnostic,destinationDock;
        string message="Лена: Борис, три адреса до метели. Начинай с генератора.";
        readonly Queue<string> dialogue=new();
        readonly HashSet<int> radioPlayed=new();
        string ip="127.0.0.1",port="6065";
        internal static readonly string[] Destinations={"ЛЕСНОЙ КОРДОН","РЕТРАНСЛЯТОР","МЕТЕОСТАНЦИЯ"};
        internal static readonly string[] CargoNames={"Генератор","Аккумуляторный блок · 180 кг","Продукты и хозяйственные припасы"};
        readonly string[] dispatches={
            "Заполярье. Три доставки до вечерней метели.\nПетрович ждёт генератор для кордона.\nГруз справа, приёмка у двери склада слева.\nВпереди вырубка, колеи и тесный двор.",
            "Грузовик оставил аккумулятор на кордоне.\nДальше к ретранслятору проедет БОР-1.\n180 кг: медленнее разгон, длиннее торможение.\nВпереди подъём, мост и скальный проход.",
            "Припасы для метеостанции. В ящиках стекло.\nЗа подъёмом завал. На гати держи до 10 км/ч.\nСправа объезд между скалами. Дальше гололёд.\nЗимник закроют через 9 минут после выезда."
        };
        float SourceZ=>AlaskaWorld.StationZ[leg];
        float DestinationZ=>AlaskaWorld.StationZ[leg+1];
        bool At(float z)=>Vector2.Distance(motor.Position,new Vector2(AlaskaWorld.X(z),z))<5;
        internal bool CanDrive=>phase==Phase.Active && power && !park && freight.ReadyToDrive;
        void Awake()
        {
            autoTest=Array.Exists(Environment.GetCommandLineArgs(),s=>s=="--smoke-test");
            homeMotionReview=Array.Exists(Environment.GetCommandLineArgs(),s=>s=="--home-emulator-review");
            homeVestReview=!autoTest && !homeMotionReview && Array.Exists(Environment.GetCommandLineArgs(),s=>s=="--home-vest-review");
            Application.targetFrameRate=90;Application.runInBackground=autoTest||homeMotionReview||homeVestReview;
            var saved=FindFirstObjectByType<SavedWorld>();if(saved!=null)saved.Bind();else AlaskaWorld.Build();vehicle=new GameObject("BOR-1 tracked capsule").transform;
            AlaskaWorld.Cockpit(vehicle);squall=new FinalSnow(vehicle);
            headlights=vehicle.GetComponentsInChildren<Light>();
            view=new GameObject("Driver view").AddComponent<Camera>();view.nearClipPlane=.035f;view.farClipPlane=500;view.fieldOfView=78;
            view.tag="MainCamera";view.gameObject.AddComponent<AudioListener>();
            seat=gameObject.AddComponent<SeatedRig>();seat.Configure(vehicle,view);
            input=gameObject.AddComponent<DriverInput>();input.view=view;
            motion=gameObject.AddComponent<MotionLink>();ip=motion.config.ip;port=motion.config.port.ToString();
            haptics=gameObject.AddComponent<HapticsLink>();if(autoTest||homeMotionReview)haptics.config.enabled=false;
            freight=new FreightRig(vehicle);hud=new CabinHUD(vehicle);
            controls=new CockpitControls(vehicle,seat);controls.Pressed=Control;
            boardRoot=hud.BoardRoot;board=hud.Board;radio=hud.Radio;dashboard=hud.Dashboard;
            sound=new ShiftAudio(gameObject,autoTest?"Boris.QA.Audio":"Boris.Audio");
            foley=new VehicleSound(vehicle);engine=foley.Motor;clickSound=foley.Console;foley.SetEffects(sound.EffectsGain);
            var grille=new GameObject("Cab radio speaker");grille.transform.SetParent(vehicle,false);
            grille.transform.localPosition=new Vector3(.85f,1.14f,-.055f);
            cabRadio=grille.AddComponent<CabRadio>();cabRadio.Configure();
            if(!homeMotionReview && !homeVestReview && Array.Exists(Environment.GetCommandLineArgs(),s=>s=="--from-relay"))
            {
                firstLeg=leg=2;AlaskaWorld.SetSitePowered(1,true);AlaskaWorld.SetSitePowered(2,true);message=dispatches[leg];
                Debug.Log("Starting shift at relay for weather station");
            }
            else if(!autoTest && !homeMotionReview && !homeVestReview && Array.Exists(Environment.GetCommandLineArgs(),s=>s=="--from-cordon"))
            {
                firstLeg=leg=1;AlaskaWorld.SetSitePowered(1,true);message=dispatches[leg];
                Debug.Log("Starting shift at forest station with relay battery");
            }
            CreateScreens();ResetLeg();phase=firstLeg==0 && !homeMotionReview && !homeVestReview?Phase.Menu:Phase.Briefing;
            mainMenu.SetActive(phase==Phase.Menu);
            if(!homeMotionReview && !homeVestReview && Array.Exists(Environment.GetCommandLineArgs(),s=>s=="--preview-ending")){
                endingPreview=true;firstLeg=leg=2;mainMenu.SetActive(false);ResetLeg();Warp(DestinationZ);
                phase=Phase.Won;EndShift();
            }
            if(autoTest)StartCoroutine(endingPreview?CheckEndingPreview():firstLeg==2?CheckFinalStart():CampaignSmoke());
            if(homeMotionReview){reviewCapture=true;StartCoroutine(HomeMotionReview());}
            if(homeVestReview){reviewCapture=true;StartCoroutine(HomeVestReview());}
        }
        IEnumerator Start()
        {
            if(autoTest||homeMotionReview||homeVestReview)yield break;
            var xr=XRGeneralSettings.Instance?.Manager;
            if(xr!=null && !xr.isInitializationComplete){yield return xr.InitializeLoader();if(xr.activeLoader!=null)xr.StartSubsystems();}
        }
        void OnDestroy(){sound?.Save();squall?.Dispose();}
        void OnApplicationPause(bool paused){if(paused)sound?.Save();}
        void OnApplicationQuit()
        {
            sound?.Save();
            var xr=XRGeneralSettings.Instance?.Manager;if(xr!=null && xr.isInitializationComplete){xr.StopSubsystems();xr.DeinitializeLoader();}
        }
        void Update()
        {
            if(reviewCapture)return;
            float dt=Mathf.Min(Time.deltaTime,.05f);
            if(Keyboard.current?.f1Key.wasPressedThisFrame==true)ToggleDiagnostic(1);
            if(Keyboard.current?.f2Key.wasPressedThisFrame==true)ToggleDiagnostic(2);
            if(!autoTest && !hapticDiagnostics && !changingSeat)
            {
                if(input.CalibratePressed)Control("seat");
                if(phase==Phase.Menu){
                    if(!diagnostic)RunMenuCommand(ledger.Read(input,seat,view));
                }else{
                    if(phase!=Phase.Won)controls.Tick(input,phase==Phase.Active);
                    if(input.PausePressed)TogglePause();
                    if(input.ActionPressed || phase==Phase.Won && (input.BackPressed || input.PausePressed))Interact();
                    if(input.PowerPressed)Control("power");if(input.BrakePressed)Control("park");
                    if(input.ClampPressed)Control("clamp");if(input.CranePressed)Control("crane");if(input.RecoverPressed)Recover();
                }
            }
            if(phase==Phase.Active && !autoTest && !hapticDiagnostics)Simulate(dt,controls.Left,controls.Right,Mathf.Clamp(controls.CraneX+mouseCraneX,-1,1),Mathf.Clamp(controls.CraneY+mouseCraneY,-1,1));
            else if(phase!=Phase.Active)motor.Stop();
            UpdatePose();UpdatePresentation(dt);
        }
        internal void Simulate(float dt,float left,float right,float craneX=0,float craneY=0)
        {
            if(phase!=Phase.Active)return;
            elapsed+=dt;
            if(leg==2 && CanDrive && (Mathf.Abs(motor.Speed)>.1f || Mathf.Abs(left)+Mathf.Abs(right)>.16f))finalDeparted=true;
            if(leg==2 && finalDeparted)finalClock-=dt;
            motor.LoadFactor=leg==1?.82f:leg==2?.93f:1;
            motor.StepTracks(left,right,!CanDrive,dt);
            if(freight.Active && power)freight.Step(craneX,craneY,dt);
            impactCooldown-=dt;
            if(motor.CollisionSpeed>1 && impactCooldown<=0)
            {
                integrity-=Mathf.Max(0,motor.CollisionSpeed-.8f)*(leg==2?3:1.8f);impact=2.5f;impactCooldown=1;
                Feedback?.Invoke("impact",motor.CollisionSpeed/VehicleMotor.TopSpeed);Say(ImpactText(motor.CollisionName));
                bool snow=SnowContact(motor.CollisionName);
                foley.Chassis(snow?"SnowHit":"Impact",Mathf.Clamp(.38f+motor.CollisionSpeed*.1f,.4f,1));
                if(freight.State==FreightRig.Location.Deck)foley.Cargo(leg==2?"Bottles":"Cargo");
                Debug.Log($"ROAD CONTACT: {motor.CollisionName}; position={motor.Position}; speed={motor.CollisionSpeed:F2}; remaining={DestinationZ-motor.Position.y:F1}m");
            }
            if(leg==2 && freight.State==FreightRig.Location.Deck && Mathf.Abs(motor.Speed)>2.8f)
                integrity-=FinalRoad.GlassDamage(motor.Position,motor.Speed,dt);
            CheckGround();RadioTriggers();
            if(integrity<=0 || finalClock<=0){phase=Phase.Lost;park=true;motor.Stop();Feedback?.Invoke("failed",1);}
        }
        static bool SnowContact(string name)=>name!=null && (name.IndexOf("snow",StringComparison.OrdinalIgnoreCase)>=0 || name.IndexOf("drift",StringComparison.OrdinalIgnoreCase)>=0);
        internal static string ImpactText(string name)
        {
            string key=(name??string.Empty).ToLowerInvariant();
            if(SnowContact(name))return "Удар о сугроб. Груз повреждён.";
            if(key.Contains("rock")||key.Contains("boulder")||key.Contains("stone"))return "Удар о камень. Груз повреждён.";
            if(key.Contains("rail")||key.Contains("barrier"))return "Задели ограждение. Груз повреждён.";
            if(key.Contains("trunk")||key.Contains("spruce")||key.Contains("tree"))return "Задели дерево. Груз повреждён.";
            if(key.Contains("log")||key.Contains("timber"))return "Удар о бревно. Груз повреждён.";
            return "Столкновение с препятствием. Груз повреждён.";
        }
        void UpdatePresentation(float dt)
        {
            impact=Mathf.MoveTowards(impact,0,dt*4);messageTime-=dt;
            if(messageTime<=0 && dialogue.Count>0)Say(dialogue.Dequeue(),6);
            SurfaceAngles(out float bodyPitch,out float bodyRoll);
            float rough=AlaskaWorld.Roughness(motor.Position)*Mathf.Clamp01(Mathf.Abs(motor.Speed)/4)*Mathf.Sin(Time.time*10)*.65f;
            motion.SetMotion(bodyPitch*.65f-motor.Acceleration*.7f+rough+impact,bodyRoll*.7f-motor.YawRate*motor.Speed*.035f-motor.YawRate*.025f,
                new Vector2((controls.Left-controls.Right)*.5f,(controls.Left+controls.Right)*.5f),CanDrive,dt);
            haptics.TickVehicle(CanDrive,motor.Speed,AlaskaWorld.Roughness(motor.Position));
            sound.Tick(phase==Phase.Menu,dt);
            cabRadio.Tick(phase!=Phase.Menu && phase!=Phase.Won && phase!=Phase.Lost,sound.MusicGain,dt);
            foley.SetEffects(sound.EffectsGain);
            foley.Tick(phase,power,leg,motor,freight,squall.Intensity,dt);
            foreach(var light in headlights)light.enabled=power;
            controls.SetState("power",power);controls.SetState("park",park);controls.SetState("crane",freight.Active);controls.SetState("clamp",freight.Clamped);controls.SetState("magnet",freight.Attached);controls.SetState("seat",seat.Calibrated);
            controls.SetMode(freight.Active);
            float distance=Vector2.Distance(motor.Position,new Vector2(AlaskaWorld.X(DestinationZ),DestinationZ));
            hud.Instruments(motor.Speed,integrity,leg,distance,park,freight.Active,freight.Carriage,freight.Height,Destinations[leg],Clock(leg==2?finalClock:elapsed));
            if(phase==Phase.Menu || phase==Phase.Won){hud.HideAll();if(phase==Phase.Won)engine.volume=0;}
            else hud.Tick(phase!=Phase.Active,BoardText(),messageTime>0?message:Objective(),dt);
            squall.Update(leg==2,motor.Position,power,phase==Phase.Active || phase==Phase.Won?dt:0,sound.EffectsGain);
        }
        void SurfaceAngles(out float pitch,out float roll)
        {
            float a=motor.Heading*Mathf.Deg2Rad;Vector2 f=new(Mathf.Sin(a),Mathf.Cos(a)),r=new(f.y,-f.x),p=motor.Position;
            float forward=(AlaskaWorld.GroundY(p.x+f.x,p.y+f.y)-AlaskaWorld.GroundY(p.x-f.x,p.y-f.y))*.5f;
            float side=(AlaskaWorld.GroundY(p.x+r.x,p.y+r.y)-AlaskaWorld.GroundY(p.x-r.x,p.y-r.y))*.5f;
            pitch=-Mathf.Atan(forward)*Mathf.Rad2Deg;roll=Mathf.Atan(side)*Mathf.Rad2Deg;
        }
        internal void UpdatePose()
        {
            float snowLift=.67f*FinalRoad.SnowDepth(motor.Position);
            vehicle.position=new Vector3(motor.Position.x,AlaskaWorld.GroundY(motor.Position.x,motor.Position.y)+snowLift,motor.Position.y);
            SurfaceAngles(out float pitch,out float roll);vehicle.rotation=Quaternion.Euler(pitch,motor.Heading,roll);
        }
        internal void Warp(float z)
        {
            motor.Reset(new Vector2(AlaskaWorld.X(z),z),AlaskaWorld.Heading(z));lastGroundZ=z;UpdatePose();
        }
        void CheckGround()
        {
            if(!VehicleMotor.FootprintSupported(motor.Position,motor.Heading))
            {
                Warp(lastGroundZ);park=true;integrity=Mathf.Max(0,integrity-8);elapsed+=30;if(leg==2)finalClock-=30;recoveries++;
                motion.ResetTarget();Say("Возврат на дорогу. Потеря: 8% груза и 30 секунд.");return;
            }
            bool nearGap=false;foreach(var gap in AlaskaWorld.Ravines)if(motor.Position.y>gap.x-10 && motor.Position.y<gap.y+10)nearGap=true;
            float z=motor.Position.y;
            if(!nearGap && Mathf.Abs(AlaskaWorld.LateralDistance(motor.Position))<5 && !VehicleMotor.FootprintBlocked(new Vector2(AlaskaWorld.X(z),z),AlaskaWorld.Heading(z),out _))lastGroundZ=z;
        }
        internal void Control(string id)
        {
            if(id=="seat")
            {
                bool calibrated=seat.Calibrate();input.ResetLook();
                Say(calibrated?"Посадка настроена. Можно сидеть на стуле.":seat.Active?"Ждём отслеживание шлема. Нажми X ещё раз, когда оно восстановится.":"Взгляд на ПК выровнен. Для посадки в VR нужен активный Quest Link.");return;
            }
            if(phase!=Phase.Active)return;
            clickSound.Play();Feedback?.Invoke("control",.35f);
            switch(id)
            {
                case "power":
                    if(Mathf.Abs(motor.Speed)>.2f){Say("Сначала остановись.");return;}power=!power;if(power){Feedback?.Invoke("engine_start",1);foley.Chassis("Ignition");}if(!power)park=true;Say(power?"БОР-1: питание включено. Проверь груз и замки.":"Питание выключено.");break;
                case "park":
                    if(park && (!power || !freight.ReadyToDrive)){Say(Objective());return;}
                    park=!park;foley.Chassis(park?"BrakeOn":"BrakeOff");Say(park?"Стояночный тормоз включён.":"Тормоз отпущен. Два рычага вперёд — поехали.");break;
                case "crane":
                    if(!freight.Active)
                    {
                        if(!power || !park || Mathf.Abs(motor.Speed)>.2f){Say("Для крана: питание включено, тормоз включён, машина стоит.");return;}
                        bool source=At(SourceZ),destination=At(DestinationZ);
                        if(!source&&!destination){Say("Кран работает на погрузочной площадке между короткими оранжевыми линиями.");return;}
                        float dockZ=destination?DestinationZ:SourceZ;
                        if(Mathf.Abs(motor.Position.x-AlaskaWorld.X(dockZ))>.8f || Mathf.Abs(motor.Position.y-dockZ)>1.4f || Mathf.Abs(Mathf.DeltaAngle(motor.Heading,0))>12)
                        {Say("Встань ровно между линиями: нос у поперечной отметки. Затем включи кран.");return;}
                        destinationDock=destination;Warp(destination?DestinationZ:SourceZ);
                    }
                    bool beforeCrane=freight.Active;freight.Toggle(power,park);Say(freight.LastMessage);
                    if(freight.Active!=beforeCrane)foley.Crane(freight.Active?"CraneOut":"CraneIn",freight);
                    if(!freight.Active && freight.State==FreightRig.Location.Delivered)CompleteDelivery();break;
                case "clamp":
                    if(!park || !freight.Active || Mathf.Abs(motor.Speed)>.1f){Say("Замки: остановись, включи тормоз и разверни кран. Затем нажми курок на кнопке ЗАМКИ.");return;}
                    bool beforeClamp=freight.Clamped;freight.ToggleClamps();if(beforeClamp!=freight.Clamped){Feedback?.Invoke("clamp",1);foley.Cargo(freight.Clamped?"LockOn":"LockOff");}Debug.Log($"CLAMPS manual={freight.Clamped} leg={leg+1} at={motor.Position}");Say(freight.LastMessage);break;
                case "magnet":
                    if(!power){Say("Для магнита нужно включить питание.");return;}
                    bool beforeMagnet=freight.Attached;freight.Magnet(destinationDock);
                    if(beforeMagnet!=freight.Attached){
                        Feedback?.Invoke("magnet",1);foley.Crane(freight.Attached?"MagnetOn":"MagnetOff",freight);
                        if(!freight.Attached)foley.Crane("SetDown",freight);
                    }
                    Say(freight.LastMessage);
                    if(freight.State==FreightRig.Location.Delivered)Say("Груз принят. Убери КРАН, чтобы закончить рейс.");break;
            }
        }
        public void Interact()
        {
            if(changingSeat)return;
            if(phase==Phase.Menu){RunMenuCommand(ledger.Accept());return;}
            if(phase==Phase.Briefing){seat.Calibrate();phase=Phase.Active;Say(Objective());return;}
            if(phase==Phase.Paused){phase=Phase.Active;Say(Objective());return;}
            if(phase==Phase.Debrief){leg++;ResetLeg();phase=Phase.Active;Say(dispatches[leg],15);return;}
            if(phase==Phase.Lost){recoveries++;ResetLeg();phase=Phase.Active;Say("Повтор рейса. Груз восстановлен, предыдущие доставки сохранены.");return;}
            if(phase==Phase.Won){ReturnToMenu();return;}
            if(freight.Active)Control("magnet");else Say(Objective());
        }
        void CompleteDelivery()
        {
            score+=Mathf.Clamp(integrity,0,100);AlaskaWorld.SetSitePowered(leg+1,true);freight.CloseAfterDelivery();park=true;motor.Stop();Feedback?.Invoke("delivery",1);
            phase=leg==2?Phase.Won:Phase.Debrief;Debug.Log($"DELIVERY leg={leg+1} integrity={integrity:F1} elapsed={elapsed:F1}");
            if(phase==Phase.Won)EndShift();
        }
        internal void ResetLeg()
        {
            integrity=100;finalClock=FinalRoad.DepartureWindow;finalDeparted=false;squall.Reset();dialogue.Clear();messageTime=0;radioPlayed.RemoveWhere(key=>key/10==leg+1);power=false;park=true;destinationDock=false;impact=0;
            Warp(SourceZ);freight.Reset(leg,SourceZ);motion.ResetTarget();
        }
        void TogglePause()
        {
            if(phase==Phase.Active){phase=Phase.Paused;motor.Stop();}
            else if(phase==Phase.Paused)phase=Phase.Active;
        }
        void Recover()
        {
            if(phase!=Phase.Active && phase!=Phase.Paused)return;
            if(Mathf.Abs(motor.Speed)>.3f || freight.Attached){Say("Для эвакуации остановись и поставь подвешенный груз.");return;}
            float start=Mathf.Clamp(motor.Position.y,SourceZ,DestinationZ);
            for(int i=0;i<160;i++)
            {
                float z=Mathf.Clamp(start-i*2,SourceZ,DestinationZ);var p=new Vector2(AlaskaWorld.X(z),z);
                if(!VehicleMotor.FootprintBlocked(p,AlaskaWorld.Heading(z),out _) && VehicleMotor.FootprintSupported(p,AlaskaWorld.Heading(z))){Warp(z);break;}
            }
            park=true;integrity=Mathf.Max(0,integrity-2);elapsed+=20;if(leg==2)finalClock-=20;recoveries++;motion.ResetTarget();Say("Возврат на дорогу: 20 секунд и 2% груза.");
        }
        string Objective()
        {
            if(!power)return "Включи ПИТАНИЕ [P / кнопка на пульте].";
            if(freight.Active)
            {
                if(freight.State==FreightRig.Location.Delivered)return "Груз принят. Убери КРАН [G / кнопка], чтобы закончить рейс.";
                if(freight.MovementBlocked)return freight.LastMessage;
                if(freight.Attached)return freight.Height<1.8f?"Подними ящик выше H 1.8, потом двигай каретку.":destinationDock?"Перенеси ящик ВЛЕВО: X -4.0. Опусти до H 1.1. МАГНИТ [A].":"Перенеси ящик на борт: X 0.0. Опусти до H 1.4. МАГНИТ [A].";
                if(freight.State==FreightRig.Location.Source)return "Магнит к ящику СПРАВА: X +4.0, H 1.1. Нажми МАГНИТ [A].";
                if(destinationDock && freight.Clamped)return "Разгрузка: открой ЗАМКИ [F], магнит к борту: X 0, H 1.4.";
                if(destinationDock)return "Подведи магнит к борту: X 0.0, H 1.4. Нажми МАГНИТ [A].";
                return !freight.Clamped?"Груз на борту. Закрой ЗАМКИ [F].":"Убери КРАН [G], затем отпусти ТОРМОЗ [Y / пробел].";
            }
            if(freight.State==FreightRig.Location.Source)return "Включи КРАН [G]. Груз ждёт на правой площадке.";
            if(!freight.Clamped)return "Закрой ЗАМКИ [F] перед выездом.";
            if(At(DestinationZ))return "Остановись, включи ТОРМОЗ, разверни КРАН. Разгрузка СЛЕВА.";
            if(leg==2 && !park){
                float z=motor.Position.y;
                if(z>2240 && z<2350)return "Бурелом слева, дальше осыпь справа. Пройди завал змейкой.";
                if(z>2440 && z<2800)return "Прямо — разбитая гать, до 10 км/ч. Справа — узкий объезд по колее.";
                if(z>2835 && z<3030)return "Наледь. Сбрось ход до поворота: тормозной путь длиннее.";
            }
            return park?"Отпусти ТОРМОЗ [Y / пробел]. Оба рычага вперёд — ход.":$"{Destinations[leg]} • Следуй вешкам. {((leg==2)?"На гати и неровностях — до 10 км/ч.":"Сбавляй перед поворотами и неровностями.")}";
        }
        void RadioTriggers()
        {
            float z=motor.Position.y;
            void Cue(int key,float from,float to,params string[] lines)
            {
                if(z<from || z>to || !radioPlayed.Add(key))return;
                foreach(string line in lines)dialogue.Enqueue(line);
            }
            if(leg==0)
            {
                Cue(11,60,95,"Лена: за выездом штабель. Держись правой колеи.");
                Cue(12,500,545,"Петрович: на гати не гони. Крайние брёвна разошлись.");
                Cue(13,760,815,"Борис: ты говорил, у сарая свободно.","Петрович: вчера было.","Борис: а приехал я сегодня.");
            }
            if(leg==1)
            {
                Cue(21,960,1000,"Лена: аккумулятор тяжёлый. На спуске сбрось ход заранее.");
                Cue(22,1320,1370,"Связист: мост узкий. После моста сразу подъём.");
                Cue(23,1870,1920,"Связист: приёмка слева у двери. Следующий груз уже на правом поддоне.");
            }
            if(leg==2)
            {
                Cue(31,2110,2155,"Лена: Борис, теперь слышишь меня?","Борис: теперь слышу.","Лена: отлично. По поводу аванса…","Борис: опять пропадаешь.");
                Cue(32,2390,2445,"Дежурная: прямо гать, её разбило. Справа объезд ровнее. В ящиках стекло.");
                Cue(33,2850,2890,"Дежурная: на открытом участке держись вешек. У станции разгрузишь у кладовой.");
            }
        }
        void Say(string text,float duration=9){message=text;messageTime=duration;}
        void OnApplicationFocus(bool focused){if(!autoTest && !focused && phase==Phase.Active){phase=Phase.Paused;motor.Stop();}}
        internal static string Clock(float seconds){int value=Mathf.Max(0,Mathf.FloorToInt(seconds));return $"{value/60:00}:{value%60:00}";}
        static string Wrap(string text,int limit)
        {
            var result=new System.Text.StringBuilder();int column=0;
            foreach(string line in text.Split('\n'))
            {
                foreach(string word in line.Split(' ')){if(column+word.Length>limit){result.Append('\n');column=0;}result.Append(word).Append(' ');column+=word.Length+1;}
                result.Append('\n');column=0;
            }
            return result.ToString().TrimEnd();
        }
    }
}
