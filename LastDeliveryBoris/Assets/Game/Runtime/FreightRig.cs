using UnityEngine;

namespace Boris
{
    public sealed class FreightRig
    {
        public enum Location {Source,Hanging,Deck,Delivered}
        public Location State {get;private set;}
        public bool Clamped {get;private set;}
        public bool Active {get;private set;}
        public float Carriage {get;private set;}
        public float Height {get;private set;}=2.8f;
        public bool ReadyToDrive=>State==Location.Deck && Clamped && !Active;
        public bool Attached=>State==Location.Hanging;
        public bool MovementBlocked {get;private set;}
        const int CargoMask=(1<<9)|(1<<11);
        const int FreeHookMask=CargoMask|(1<<12);
        public const float TravelLimit=4.12f,AttachOffset=.49f;
        static readonly Vector3 HookHalf=new(.145f,.06f,.145f);
        static readonly Vector3 CargoHalf=new(.55f,.375f,.425f);
        public string LastMessage {get;private set;}
        public Transform Cargo=>cargo;
        readonly Transform vehicle,root,hook,trolley,cable;
        readonly GameObject stowed;
        readonly GameObject[] locks=new GameObject[2];
        Transform cargo;
        readonly System.Collections.Generic.List<GameObject> delivered=new();
        public void ClearDelivered(){foreach(var go in delivered)if(go!=null)Object.Destroy(go);delivered.Clear();if(State==Location.Delivered && cargo!=null){Object.Destroy(cargo.gameObject);cargo=null;}}
        float sourceZ;
        public static readonly Vector3 Deck=new(0,.94f,2.3f);
        public FreightRig(Transform vehicle)
        {
            this.vehicle=vehicle;root=new GameObject("Folding transfer crane").transform;root.SetParent(vehicle,false);
            var frame=Resources.Load<GameObject>("Art/CraneFrame");
            if(frame!=null)Object.Instantiate(frame,root,false);
            else
            {
                for(int side=-1;side<=1;side+=2)
                {
                    Structure("Rear crane mast",root,new Vector3(side*1.15f,1.9f,3.18f),new Vector3(.15f,2.9f,.15f));
                    Structure("Crane cantilever",root,new Vector3(side*1.15f,3.35f,2.74f),new Vector3(.18f,.18f,1.05f));
                }
                Structure("Transfer rail",root,new Vector3(0,3.4f,2.3f),new Vector3(8.8f,.2f,.2f));
            }
            // Physical collision envelopes remain explicit even for the imported frame.
            if(frame!=null)
            {
                for(int side=-1;side<=1;side+=2)
                    Structure("Rear mast collision",root,new Vector3(side*1.15f,1.9f,3.18f),new Vector3(.15f,2.9f,.15f),false);
                Structure("Rail collision",root,new Vector3(0,3.4f,2.3f),new Vector3(8.8f,.2f,.2f),false);
            }
            stowed=AlaskaWorld.Box("Folded crane pack",vehicle,new Vector3(0,1.20f,3.17f),new Vector3(2.45f,.16f,.28f),AlaskaWorld.metal);
            for(int side=-1;side<=1;side+=2)Structure("Carrier chassis beam",vehicle,new Vector3(side*.68f,.35f,1.9f),new Vector3(.16f,.16f,3));
            Structure("Crane chassis crossmember",vehicle,new Vector3(0,.35f,3.18f),new Vector3(2.45f,.16f,.20f));
            for(int side=-1;side<=1;side+=2)Structure("Lower fixed mast",vehicle,new Vector3(side*1.15f,.775f,3.18f),new Vector3(.17f,.70f,.17f));
            trolley=Object.Instantiate(Resources.Load<GameObject>("Art/CraneTrolley"),root,false).transform;trolley.name="Crane trolley";
            cable=AlaskaWorld.Box("Hoist cable",root,Vector3.zero,new Vector3(.025f,1,.025f),AlaskaWorld.ink).transform;
            hook=Object.Instantiate(Resources.Load<GameObject>("Art/MagnetHead"),root,false).transform;hook.name="Magnetic hook";
            Structure("Freight deck",vehicle,new Vector3(0,.49f,2.3f),new Vector3(1.65f,.15f,1.4f));
            for(int i=0;i<2;i++)locks[i]=AlaskaWorld.Box("Cargo latch",vehicle,new Vector3(i==0?-.62f:.62f,.85f,2.3f),new Vector3(.12f,.6f,.85f),AlaskaWorld.orange);
            Refresh();
        }
        public void Reset(int leg,float stationZ)
        {
            if(cargo!=null){if(State==Location.Delivered)delivered.Add(cargo.gameObject);else Object.Destroy(cargo.gameObject);}
            sourceZ=stationZ;State=Location.Source;Clamped=Active=false;Carriage=0;Height=2.8f;
            cargo=new GameObject("Mission cargo").transform;cargo.position=AlaskaWorld.Point(sourceZ)+new Vector3(4,.66f,2.3f);
            var visual=Resources.Load<GameObject>(leg==1?"Art/RelayBattery":"Art/Cargo");
            if(visual!=null)Object.Instantiate(visual,cargo,false);
            else AlaskaWorld.Box("Crate body",cargo,Vector3.zero,new Vector3(1.1f,.75f,.85f),AlaskaWorld.wood);
            cargo.gameObject.layer=12;var cargoCollider=cargo.gameObject.AddComponent<BoxCollider>();cargoCollider.size=CargoHalf*2+Vector3.up*.05f;cargoCollider.center=Vector3.up*.025f;
            AlaskaWorld.Box("Magnet contact mark",cargo,new Vector3(0,.414f,0),new Vector3(.18f,.02f,.18f),AlaskaWorld.lamp);
            var title=AlaskaWorld.Text("Cargo label",cargo,Vector3.zero,leg==0?"ГЕНЕРАТОР\nЛЕСНОЙ КОРДОН":leg==1?"АККУМУЛЯТОР\n180 КГ":"ПРОДУКТЫ\nОСТОРОЖНО, СТЕКЛО",.032f,Color.white);
            title.transform.localPosition=new Vector3(0,0,-.434f);
            Refresh();
        }
        public bool Toggle(bool powered,bool parked)
        {
            if(!powered){LastMessage="Сначала включи питание [P].";return false;}
            if(!parked){LastMessage="Сначала включи стояночный тормоз [пробел / Y].";return false;}
            if(Active && Attached){LastMessage="Груз висит на магните. Сначала поставь его на площадку.";return false;}
            Active=!Active;if(!Active){Carriage=0;Height=2.8f;}
            LastMessage=Active?"Кран: A/D или левый стик вбок — каретка; W/S или правый стик — высота.":"Стрела убрана. Перед дорогой проверь замки.";
            Refresh();return true;
        }
        public bool ToggleClamps()
        {
            if(State!=Location.Deck){LastMessage="Замки закрываются только вокруг груза на борту.";return false;}
            Clamped=!Clamped;LastMessage=Clamped?"Груз закреплён. Перед выездом убери кран.":"Замки открыты. Можно забирать груз магнитом.";Refresh();return true;
        }
        static void Structure(string name,Transform parent,Vector3 p,Vector3 size,bool visible=true)
        {
            var go=AlaskaWorld.Box(name,parent,p,size,AlaskaWorld.metal);go.layer=11;go.AddComponent<BoxCollider>();go.GetComponent<Renderer>().enabled=visible;
        }
        public void Step(float x,float y,float dt)
        {
            MovementBlocked=false;
            if(Active)
            {
                int steps=Mathf.Max(1,Mathf.CeilToInt(dt/.02f));float delta=dt/steps;
                for(int i=0;i<steps;i++)
                {
                    float nx=(!Attached||Height>=1.8f)?Mathf.Clamp(Carriage+x*1.05f*delta,-TravelLimit,TravelLimit):Carriage;
                    Move(nx,Height);
                    Move(Carriage,Mathf.Clamp(Height+y*.8f*delta,.85f,2.98f));
                }
            }
            Refresh();
        }
        void Move(float x,float h)
        {
            float offset=Attached?AttachOffset:0;Vector3 half=Attached?CargoHalf:HookHalf;
            Vector3 from=vehicle.TransformPoint(new Vector3(Carriage,Height-offset,2.3f));
            Vector3 to=vehicle.TransformPoint(new Vector3(x,h-offset,2.3f)),delta=to-from;
            if(delta.sqrMagnitude<.0000001f)return;
            Physics.SyncTransforms();float fraction=1;
            if(Physics.BoxCast(from,half-Vector3.one*.003f,delta.normalized,out var hit,vehicle.rotation,delta.magnitude+.008f,Attached?CargoMask:FreeHookMask,QueryTriggerInteraction.Ignore))
                fraction=Mathf.Clamp01((hit.distance-.006f)/delta.magnitude);
            float ground=AlaskaWorld.GroundY(to.x,to.z)+half.y+.003f;
            if(to.y<ground && delta.y<0)fraction=Mathf.Min(fraction,Mathf.Clamp01((ground-from.y)/delta.y));
            if(fraction<.999f){MovementBlocked=true;LastMessage=Attached?"Груз упёрся в опору или конструкцию. Подними его перед перемещением.":"Магнит упёрся в груз или конструкцию. Подними его для перемещения.";}
            Carriage=Mathf.Lerp(Carriage,x,fraction);Height=Mathf.Lerp(Height,h,fraction);
        }
        public bool Magnet(bool destination)
        {
            if(!Active){LastMessage="Магнит работает при развёрнутом кране [G].";return false;}
            if(!Attached)
            {
                if(State==Location.Delivered){LastMessage="Этот груз уже принят.";return false;}
                if(Clamped){LastMessage="Открой замки [F], потом поднимай груз.";return false;}
                if(Vector3.Distance(hook.position,cargo.position+Vector3.up*AttachOffset)>.14f)
                {LastMessage="Подведи магнит к светлой метке НАД ящиком и опусти его.";return false;}
                var aligned=vehicle.InverseTransformPoint(cargo.position);Carriage=aligned.x;Height=aligned.y+AttachOffset;
                cargo.SetParent(null,true);State=Location.Hanging;LastMessage="Магнит держит. Сначала подними ящик, затем перемещай каретку.";Refresh();return true;
            }
            Vector3 local=vehicle.InverseTransformPoint(cargo.position);
            if(Mathf.Abs(local.x)<.12f && Mathf.Abs(local.y-Deck.y)<.06f)
            {
                State=Location.Deck;cargo.SetParent(vehicle,false);cargo.localPosition=Deck;cargo.localRotation=Quaternion.identity;
                LastMessage="Груз на борту. Закрой замки [F], убери кран [G], отпусти тормоз.";
            }
            else if(destination && Mathf.Abs(local.x+4)<.12f && Mathf.Abs(local.y-.66f)<.06f)
            {State=Location.Delivered;cargo.SetParent(null,true);cargo.position=vehicle.TransformPoint(new Vector3(-4,.66f,2.3f));cargo.rotation=vehicle.rotation;cargo.gameObject.layer=9;LastMessage="Груз на приёмной площадке. Доставка принята.";}
            else if(!destination && Mathf.Abs(local.x-4)<.12f && Mathf.Abs(local.y-.66f)<.06f)
            {State=Location.Source;cargo.SetParent(null,true);cargo.position=vehicle.TransformPoint(new Vector3(4,.66f,2.3f));cargo.rotation=vehicle.rotation;LastMessage="Груз снова на складе.";}
            else {LastMessage="Опусти ящик: борт — по центру, приёмная площадка — слева.";return false;}
            Refresh();return true;
        }
        public void CloseAfterDelivery(){Active=false;Carriage=0;Height=2.8f;Refresh();}
        public void Refresh()
        {
            root.gameObject.SetActive(Active);stowed.SetActive(!Active);
            hook.localPosition=new Vector3(Carriage,Height,2.3f);trolley.localPosition=new Vector3(Carriage,3.25f,2.3f);
            float cableBottom=Height+.075f,cableTop=3.10f;
            cable.localPosition=new Vector3(Carriage,(cableBottom+cableTop)*.5f,2.3f);cable.localScale=new Vector3(.014f,Mathf.Max(.01f,cableTop-cableBottom),.014f);
            if(Attached && cargo!=null)cargo.position=hook.position-Vector3.up*AttachOffset;
            foreach(var latch in locks)latch.SetActive(Clamped);
        }
    }
}
