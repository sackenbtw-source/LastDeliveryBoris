using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Boris
{
    internal sealed class ShiftMenu
    {
        internal enum Command { None, Start, Quit }
        static readonly Color Ink=new(.12f,.18f,.15f), Green=new(.15f,.29f,.23f);
        static readonly Color Red=new(.53f,.21f,.15f), Paper=new(.97f,.92f,.80f);
        static readonly Color Rule=new(.29f,.33f,.25f,.53f);
        readonly ShiftAudio sound;
        readonly System.Action soundCheck;
        readonly RectTransform root, home, settings;
        readonly Image[] marks=new Image[3], tracks=new Image[2], thumbs=new Image[2];
        readonly Text[] options=new Text[3], values=new Text[2], settingsLabels=new Text[3];
        readonly Image[] settingMarks=new Image[3];
        readonly Text help;
        readonly RectTransform pointer;
        readonly Font titleFont;
        static readonly float[] homeRows={-24,-91,-158}, settingsRows={57,-50,-165};
        const float Column=237, Width=386, TrackLeft=59, TrackRight=415;
        int selected,drag=-1;
        Vector2Int heldDirection;
        bool vrHints;
        float nextRepeat;
        internal bool InSettings { get; private set; }
        public GameObject Root=>root.gameObject;

        public ShiftMenu(Transform vehicle,ShiftAudio audio,System.Action preview)
        {
            sound=audio;soundCheck=preview;
            titleFont=Resources.Load<Font>("Fonts/Signage");
            root=CabinUI.Canvas("Shift ledger",vehicle,new Vector3(0,1.76f,.47f),1.24f,980,584);
            root.localRotation=Quaternion.Euler(12,0,0);
            AlaskaWorld.Box("Bound pages",root,new Vector3(0,3,6),new Vector3(932,526,11),AlaskaWorld.Mat("Paper edges",new Color(.72f,.66f,.52f)));
            AlaskaWorld.Box("Back cover",root,new Vector3(0,0,15),new Vector3(965,555,7),AlaskaWorld.Mat("Green bookcloth",Green));
            var sheet=CabinUI.Rect("Cloth and paper",root,0,0,980,584).gameObject.AddComponent<RawImage>();
            sheet.texture=Resources.Load<Texture2D>("UI/ShiftLedger");sheet.raycastTarget=false;
            Label(root,"Shift bookmark",281,256,98,36,"Смена",22,Paper,titleFont,TextAnchor.MiddleCenter);
            Label(root,"Sound bookmark",392,256,98,36,"Звук",22,Paper,titleFont,TextAnchor.MiddleCenter);
            Label(root,"Map heading",-237,202,401,61,"Схема зимника",42,Ink,titleFont);
            var map=CabinUI.Rect("Survey route",root,0,0,980,584).gameObject.AddComponent<LedgerRoute>();
            map.raycastTarget=false;
            string[] stops={"Автобаза","Лесной кордон","Ретранслятор","Метеостанция"};
            for(int i=0;i<stops.Length;i++){
                Vector2 p=LedgerRoute.MapPoint(AlaskaWorld.StationZ[i]);
                Label(root,"Stop "+i,p.x+127,p.y,214,36,stops[i],24,Ink,titleFont);
            }
            var stamp=CabinUI.Rect("Depot stamp",root,-333,-202,193,51);
            stamp.localRotation=Quaternion.Euler(0,0,-4);
            Line(stamp,0,21,184,2,Red);Line(stamp,0,-21,184,2,Red);
            Line(stamp,-92,0,2,42,Red);Line(stamp,92,0,2,42,Red);
            Label(stamp,"Depot",0,1,181,42,"АВТОБАЗА",26,Red,titleFont,TextAnchor.MiddleCenter);
            Label(root,"Distance",-129,-202,182,57,"3 рейса\n3,24 км",22,Ink,CabinUI.Mono,TextAnchor.MiddleRight);
            Label(root,"Section",Column,214,Width,34,"ЖУРНАЛ СМЕНЫ",21,Green,CabinUI.Mono);
            Line(root,Column,188,Width,2,Rule);
            home=CabinUI.Rect("Shift",root,0,0,980,584);
            settings=CabinUI.Rect("Sound settings",root,0,0,980,584);
            Label(home,"Title",Column,105,Width,151,"Вахта на\nчестном слове",56,Ink,titleFont);
            string[] actions={"Начать смену","Настройки","Выйти"};
            for(int i=0;i<actions.Length;i++){
                marks[i]=Line(home,Column,homeRows[i],Width,58,Green);
                options[i]=Label(home,actions[i],Column+10,homeRows[i]+1,Width-25,54,actions[i],32,Ink,titleFont);
                if(i<2)Line(home,Column,homeRows[i]-33,Width,1,Rule);
            }
            Label(settings,"Title",Column,146,Width,68,"Настройки звука",46,Ink,titleFont);
            string[] labels={"Музыка","Звуки","Назад"};
            for(int i=0;i<labels.Length;i++){
                float y=settingsRows[i];
                settingMarks[i]=Line(settings,Column,y-(i<2?9:0),Width,i<2?83:53,Green);
                settingsLabels[i]=Label(settings,labels[i],Column+10,y+(i<2?12:0),Width-25,46,labels[i],30,Ink,titleFont);
                if(i==2)continue;
                values[i]=Label(settings,"Volume",363,y+12,104,43,"",23,Ink,CabinUI.Mono,TextAnchor.MiddleRight);
                float barY=y-28;
                Line(settings,Column,barY,TrackRight-TrackLeft,5,new Color(.48f,.51f,.41f));
                tracks[i]=Line(settings,TrackLeft,barY,0,5,Red);
                tracks[i].rectTransform.pivot=new Vector2(0,.5f);
                thumbs[i]=Line(settings,TrackLeft,barY,10,19,Red);
            }
            Line(root,Column,-201,Width,1,Rule);
            help=Label(root,"Controls",Column,-230,Width,50,"",22,Ink,titleFont);
            pointer=Line(root,0,0,8,8,Red).rectTransform;
            Reset();
        }

        static Text Label(Transform parent,string name,float x,float y,float w,float h,string text,int size,Color color,Font font,TextAnchor anchor=TextAnchor.MiddleLeft)
        {
            var label=CabinUI.Text(name,parent,x,y,w,h,text,size,color,anchor);
            label.font=font;label.lineSpacing=.94f;
            return label;
        }
        static Image Line(Transform parent,float x,float y,float width,float height,Color color)
        {
            var image=CabinUI.Rect("Print",parent,x,y,width,height).gameObject.AddComponent<Image>();
            image.color=color;image.raycastTarget=false;return image;
        }
        public void Reset(){ShowPage(false,0);heldDirection=Vector2Int.zero;}
        void ShowPage(bool showSettings,int focus)
        {
            InSettings=showSettings;selected=focus;drag=-1;
            home.gameObject.SetActive(!showSettings);settings.gameObject.SetActive(showSettings);
            pointer.gameObject.SetActive(false);Refresh();
        }
        void Refresh()
        {
            for(int i=0;i<3;i++){
                bool focus=i==selected;
                marks[i].enabled=focus;settingMarks[i].enabled=focus;
                options[i].color=settingsLabels[i].color=focus?Paper:Ink;
                if(i>=2)continue;
                int volume=i==0?sound.Music:sound.Effects;
                values[i].text=volume+"%";values[i].color=focus?Paper:Ink;
                float width=(TrackRight-TrackLeft)*volume*.01f;
                tracks[i].rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width);
                thumbs[i].rectTransform.anchoredPosition=new Vector2(TrackLeft+width,settingsRows[i]-28);
                tracks[i].color=thumbs[i].color=focus?Paper:Red;
            }
            help.text=vrHints?(InSettings?"Стик ↔ громкость   ·   B назад":"Стик ↕ выбор   ·   A открыть"):
                (InSettings?"← → громкость   ·   Esc назад":"↑ ↓ выбор   ·   Ввод открыть");
        }
        internal void Navigate(Vector2Int direction)
        {
            if(direction.y!=0){
                selected=(selected-direction.y+3)%3;Refresh();
            }else if(InSettings && selected<2 && direction.x!=0){
                ApplyLevel(selected,(selected==0?sound.Music:sound.Effects)+5*direction.x);
            }
        }
        void ApplyLevel(int channel,int value)
        {
            value=Mathf.Clamp(value,0,100);
            if(value==(channel==0?sound.Music:sound.Effects))return;
            sound.SetLevel(channel==0,value);Refresh();
            if(channel==1)soundCheck();
        }
        internal Command Accept()
        {
            if(InSettings){
                if(selected==2)Back();
                return Command.None;
            }
            if(selected==1){ShowPage(true,0);return Command.None;}
            return selected==0?Command.Start:Command.Quit;
        }
        internal Command Back()
        {
            if(!InSettings)return Command.Quit;
            sound.Save();ShowPage(false,1);return Command.None;
        }
        int RowAt(Vector2 p)
        {
            if(Mathf.Abs(p.x-Column)>Width*.5f)return -1;
            for(int i=0;i<3;i++){
                float y=InSettings?settingsRows[i]-(i<2?9:0):homeRows[i];
                if(Mathf.Abs(p.y-y)<(InSettings&&i<2?43:31))return i;
            }
            return -1;
        }
        bool LocalPoint(Ray ray,out Vector2 point)
        {
            point=default;
            if(!new Plane(root.forward,root.position).Raycast(ray,out float distance))return false;
            point=root.InverseTransformPoint(ray.GetPoint(distance));return true;
        }
        internal Command Pointer(Vector2 p,bool moved,bool pressed,bool held)
        {
            if(pressed && p.y>233 && p.y<276){
                if(Mathf.Abs(p.x-392)<51){ShowPage(true,0);return Command.None;}
                if(Mathf.Abs(p.x-281)<51){sound.Save();Reset();return Command.None;}
            }
            int hit=RowAt(p);
            if(!held)drag=-1;
            if(drag<0 && hit>=0 && (moved||pressed) && selected!=hit){selected=hit;Refresh();}
            if(pressed && hit>=0){
                if(!InSettings || hit==2)return Accept();
                drag=hit;
            }
            if(drag>=0 && held)ApplyLevel(drag,Mathf.RoundToInt(Mathf.InverseLerp(TrackLeft,TrackRight,p.x)*100));
            return Command.None;
        }
        internal Command HandPointer(Ray ray,bool pressed,bool held)
        {
            if(!LocalPoint(ray,out var point)){
                pointer.gameObject.SetActive(false);drag=-1;return Command.None;
            }
            pointer.gameObject.SetActive(root.rect.Contains(point));pointer.anchoredPosition=point;
            return Pointer(point,false,pressed,held);
        }
        public Command Read(DriverInput input,SeatedRig seat,Camera camera)
        {
            if(vrHints!=input.HeadsetActive){vrHints=input.HeadsetActive;Refresh();}
            if(input.BackPressed||input.PausePressed)return Back();
            var k=Keyboard.current;
            var stick=input.MenuStick;
            Vector2Int dir=Vector2Int.zero;
            if(Mathf.Max(Mathf.Abs(stick.x),Mathf.Abs(stick.y))>.56f)
                dir=Mathf.Abs(stick.y)>=Mathf.Abs(stick.x)?new Vector2Int(0,(int)Mathf.Sign(stick.y)):new Vector2Int((int)Mathf.Sign(stick.x),0);
            if(k?.upArrowKey.isPressed==true)dir=Vector2Int.up;
            if(k?.downArrowKey.isPressed==true)dir=Vector2Int.down;
            if(k?.leftArrowKey.isPressed==true)dir=Vector2Int.left;
            if(k?.rightArrowKey.isPressed==true)dir=Vector2Int.right;
            if(dir!=Vector2Int.zero && (dir!=heldDirection || Time.unscaledTime>=nextRepeat)){
                Navigate(dir);nextRepeat=Time.unscaledTime+(dir!=heldDirection?.38f:.14f);
            }
            heldDirection=dir;
            if(input.ActionPressed)return Accept();
            if(vrHints && seat.RightTracked)
                return HandPointer(new Ray(seat.RightHand.position,seat.RightHand.forward),input.RightTriggerPressed,input.RightTriggerHeld);
            pointer.gameObject.SetActive(false);
            var mouse=Mouse.current;
            if(!vrHints && mouse!=null && LocalPoint(camera.ScreenPointToRay(mouse.position.ReadValue()),out var pos))
                return Pointer(pos,mouse.delta.ReadValue().sqrMagnitude>.01f,mouse.leftButton.wasPressedThisFrame,mouse.leftButton.isPressed);
            drag=-1;return Command.None;
        }
    }

    internal sealed class LedgerRoute:MaskableGraphic
    {
        static readonly Color RouteInk=new(.54f,.22f,.13f),Dot=new(.16f,.29f,.22f);
        internal static Vector2 MapPoint(float z)
        {
            float t=z/AlaskaWorld.StationZ[3];
            return new Vector2(-353+78*t+AlaskaWorld.X(z)*.35f,-117+245*t);
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var prev=MapPoint(0);
            for(int i=1;i<=128;i++){
                var p=MapPoint(AlaskaWorld.StationZ[3]*i/128);
                var n=Vector2.Perpendicular((p-prev).normalized)*2.1f;int v=mesh.currentVertCount;
                mesh.AddVert(prev-n,RouteInk,Vector2.zero);mesh.AddVert(prev+n,RouteInk,Vector2.zero);
                mesh.AddVert(p+n,RouteInk,Vector2.zero);mesh.AddVert(p-n,RouteInk,Vector2.zero);
                mesh.AddTriangle(v,v+1,v+2);mesh.AddTriangle(v,v+2,v+3);prev=p;
            }
            foreach(float stop in AlaskaWorld.StationZ){
                var p=MapPoint(stop);int center=mesh.currentVertCount;mesh.AddVert(p,Dot,Vector2.zero);
                for(int j=0;j<20;j++){
                    float a=2*Mathf.PI*j/20;mesh.AddVert(p+7*new Vector2(Mathf.Cos(a),Mathf.Sin(a)),Dot,Vector2.zero);
                }
                for(int j=0;j<20;j++)mesh.AddTriangle(center,center+1+j,center+1+(j+1)%20);
            }
        }
    }
}
