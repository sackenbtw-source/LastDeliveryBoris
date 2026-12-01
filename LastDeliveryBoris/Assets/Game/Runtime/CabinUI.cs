using System;
using UnityEngine;
using UnityEngine.UI;

namespace Boris
{
    public static class CabinUI
    {
        public static readonly Color Ice=new(.72f,.88f,.91f),Amber=new(1,.66f,.26f),Mint=new(.36f,.88f,.72f);
        static Font sans,mono;static Sprite rounded;
        public static Font Sans=>sans??=Resources.Load<Font>("Fonts/PanelSans");
        public static Font Mono=>mono??=Resources.Load<Font>("Fonts/PanelMono");
        public static RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);return r;
        }
        public static RectTransform Canvas(string name,Transform parent,Vector3 p,float metres,float width,float height)
        {
            var r=Rect(name,parent,0,0,width,height);r.localPosition=p;r.localScale=Vector3.one*(metres/width);
            var canvas=r.gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.additionalShaderChannels=AdditionalCanvasShaderChannels.TexCoord1;
            return r;
        }
        public static Image Panel(string name,Transform parent,float x,float y,float w,float h,Color colour)
        {
            if(rounded==null)rounded=Resources.Load<Sprite>("UI/RoundedPanel");
            if(rounded==null)
            {
                var tex=new Texture2D(32,32,TextureFormat.RGBA32,false);tex.name="Rounded panel mask";tex.filterMode=FilterMode.Bilinear;tex.wrapMode=TextureWrapMode.Clamp;
                for(int j=0;j<32;j++)for(int i=0;i<32;i++)
                {Vector2 q=new(Mathf.Abs(i-15.5f)-7.5f,Mathf.Abs(j-15.5f)-7.5f);float d=new Vector2(Mathf.Max(q.x,0),Mathf.Max(q.y,0)).magnitude+Mathf.Min(Mathf.Max(q.x,q.y),0)-7;tex.SetPixel(i,j,new Color(1,1,1,Mathf.Clamp01(.5f-d)));}
                tex.Apply();rounded=Sprite.Create(tex,new Rect(0,0,32,32),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,new Vector4(12,12,12,12));
            }
            var img=Rect(name,parent,x,y,w,h).gameObject.AddComponent<Image>();img.sprite=rounded;img.type=Image.Type.Sliced;img.color=colour;img.raycastTarget=false;return img;
        }
        public static Text Text(string name,Transform parent,float x,float y,float w,float h,string content,int size,Color colour,TextAnchor anchor=TextAnchor.MiddleLeft,bool numbers=false)
        {
            var t=Rect(name,parent,x,y,w,h).gameObject.AddComponent<Text>();t.font=numbers?Mono:Sans;t.fontSize=size;t.text=content;t.color=colour;t.alignment=anchor;
            t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;t.supportRichText=true;t.raycastTarget=false;t.lineSpacing=1.08f;return t;
        }
        public static CabinGlyph Icon(Transform parent,string glyph,float x,float y,float size,Color c)
        {var g=Rect("Icon / "+glyph,parent,x,y,size,size).gameObject.AddComponent<CabinGlyph>();g.Glyph=glyph;g.color=c;g.raycastTarget=false;return g;}
    }
    public sealed class CabinHUD
    {
        public GameObject BoardRoot;
        public Text Board,Radio,Dashboard;
        Text speed,unit,route,cargo,status,clock;
        Image cargoBar;
        CanvasGroup boardGroup,hintGroup;
        RectTransform boardRect,hintRect;
        Vector3 boardPos,hintPos;
        public CabinInterfaceView View;
        string hintShown="",hintPending="";float hintAge;Vector2 cargoSize;
        public CabinHUD(Transform vehicle,bool authoring=false)
        {
            if(!authoring)
            {
                var prefab=Resources.Load<CabinInterfaceView>("UI/CabinInterface");
                if(prefab!=null){View=UnityEngine.Object.Instantiate(prefab,vehicle,false);Bind();return;}
                throw new InvalidOperationException("Missing UI/CabinInterface. Run Boris/Create cabin workshop in the editor.");
            }
            View=vehicle.gameObject.AddComponent<CabinInterfaceView>();
            var display=CabinUI.Canvas("Instrument LCD",vehicle,new Vector3(0,1.245f,.354f),1.02f,1020,205);
            CabinUI.Panel("LCD surround",display,0,0,1020,205,new Color(.035f,.08f,.095f,.98f));
            CabinUI.Panel("LCD inlay",display,0,0,1006,191,new Color(.009f,.025f,.031f,.97f));
            CabinUI.Text("Unit mark",display,-388,76,200,22,"БОР-1",15,CabinUI.Ice);
            speed=CabinUI.Text("Speed",display,-390,5,200,105,"00",66,CabinUI.Ice,TextAnchor.MiddleLeft,true);
            unit=CabinUI.Text("Speed unit",display,-322,-65,64,25,"КМ/Ч",17,CabinUI.Ice);
            CabinUI.Panel("Separator",display,-250,0,2,158,new Color(.23f,.43f,.46f,.6f));
            route=CabinUI.Text("Destination",display,35,66,520,30,"ЛЕСНОЙ КОРДОН",23,Color.white);
            Dashboard=CabinUI.Text("Distance",display,35,29,520,36,"880 М",29,CabinUI.Ice,TextAnchor.MiddleLeft,true);
            status=CabinUI.Text("State",display,35,-12,520,27,"СТОЯНКА",18,CabinUI.Amber);
            clock=CabinUI.Text("Mission",display,35,-62,520,25,"РЕЙС 01 / 03",17,CabinUI.Ice,trueAnchor(),true);
            CabinUI.Panel("Cargo groove",display,403,-9,112,8,new Color(.15f,.25f,.27f));
            cargoBar=CabinUI.Panel("Cargo fill",display,403,-9,112,8,CabinUI.Mint);
            cargo=CabinUI.Text("Cargo value",display,399,32,130,45,"100%",30,CabinUI.Mint,TextAnchor.MiddleCenter,true);
            CabinUI.Text("Cargo label",display,399,75,130,22,"ГРУЗ",16,CabinUI.Ice,TextAnchor.MiddleCenter);
            CabinUI.Text("Serial",display,399,-66,150,23,"СЕВЕР",13,new Color(.4f,.6f,.63f),TextAnchor.MiddleCenter,true);

            boardRect=CabinUI.Canvas("Floating dispatch card",vehicle,new Vector3(0,1.95f,1.20f),1.6f,1000,530);boardPos=boardRect.localPosition;
            BoardRoot=boardRect.gameObject;boardGroup=BoardRoot.AddComponent<CanvasGroup>();boardGroup.alpha=1;
            CabinUI.Panel("Glass border",boardRect,0,0,1000,530,new Color(.35f,.65f,.69f,.20f));
            CabinUI.Panel("Translucent glass",boardRect,0,0,994,524,new Color(.018f,.047f,.060f,.72f));
            CabinUI.Panel("Amber accent",boardRect,-458,217,5,30,CabinUI.Amber);
            CabinUI.Text("Dispatch header",boardRect,-45,217,802,30,"БОР–1   /   СМЕННОЕ ЗАДАНИЕ",22,CabinUI.Ice);
            CabinUI.Text("Dispatch code",boardRect,387,217,150,25,"СЕВЕР",17,new Color(.5f,.73f,.76f),TextAnchor.MiddleRight,true);
            CabinUI.Panel("Header separator",boardRect,0,186,914,1,new Color(.6f,.8f,.83f,.20f));
            Board=CabinUI.Text("Mission card body",boardRect,0,5,912,338,"",28,Color.white,TextAnchor.UpperLeft);
            Board.verticalOverflow=VerticalWrapMode.Truncate;Board.resizeTextForBestFit=true;Board.resizeTextMinSize=21;Board.resizeTextMaxSize=28;
            CabinUI.Panel("Accept chip",boardRect,-392,-216,125,43,new Color(.21f,.48f,.47f,.6f));
            CabinUI.Text("Accept key",boardRect,-392,-216,125,43,"A / ВВОД",20,Color.white,TextAnchor.MiddleCenter,true);
            CabinUI.Text("Accept action",boardRect,53,-216,720,42,"ПРИНЯТЬ / ПРОДОЛЖИТЬ",21,CabinUI.Ice);

            hintRect=CabinUI.Canvas("Animated operator hint",vehicle,new Vector3(0,1.56f,.95f),1.36f,1000,118);hintPos=hintRect.localPosition;
            hintGroup=hintRect.gameObject.AddComponent<CanvasGroup>();hintGroup.alpha=1;
            CabinUI.Panel("Hint glass",hintRect,0,0,1000,118,new Color(.015f,.042f,.053f,.70f));
            CabinUI.Panel("Hint edge",hintRect,-480,0,4,76,CabinUI.Amber);
            CabinUI.Text("Hint header",hintRect,-344,34,238,24,"БОРТОВАЯ СВЯЗЬ",15,CabinUI.Ice);
            Radio=CabinUI.Text("Hint body",hintRect,0,-12,918,61,"",23,Color.white);Radio.verticalOverflow=VerticalWrapMode.Truncate;Radio.resizeTextForBestFit=true;Radio.resizeTextMinSize=18;Radio.resizeTextMaxSize=23;
            View.Speed=speed;View.Unit=unit;View.Route=route;View.Cargo=cargo;View.Status=status;View.Clock=clock;View.Distance=Dashboard;
            View.Board=Board;View.Hint=Radio;View.CargoBar=cargoBar;
            View.BoardAnchor=boardRect;View.HintAnchor=hintRect;
            View.BoardMotion=WrapMotion(boardRect,boardGroup);View.HintMotion=WrapMotion(hintRect,hintGroup);
            View.BoardGroup=View.BoardMotion.gameObject.AddComponent<CanvasGroup>();View.HintGroup=View.HintMotion.gameObject.AddComponent<CanvasGroup>();
            View.BoardGroup.alpha=View.HintGroup.alpha=1;
        }
        static RectTransform WrapMotion(RectTransform canvas,CanvasGroup oldGroup)
        {
            var motion=CabinUI.Rect("Animated content",canvas,0,0,canvas.sizeDelta.x,canvas.sizeDelta.y);
            var items=new System.Collections.Generic.List<Transform>();foreach(Transform t in canvas)if(t!=motion)items.Add(t);
            foreach(var t in items)t.SetParent(motion,false);
            UnityEngine.Object.DestroyImmediate(oldGroup);return motion;
        }
        void Bind()
        {
            speed=View.Speed;unit=View.Unit;route=View.Route;cargo=View.Cargo;status=View.Status;clock=View.Clock;Dashboard=View.Distance;
            Board=View.Board;Radio=View.Hint;cargoBar=View.CargoBar;cargoSize=cargoBar.rectTransform.sizeDelta;
            var fill=cargoBar.rectTransform;
            fill.anchoredPosition-=Vector2.right*(fill.rect.width*fill.pivot.x);
            fill.pivot=new Vector2(0,fill.pivot.y);
            boardRect=View.BoardMotion;hintRect=View.HintMotion;boardGroup=View.BoardGroup;hintGroup=View.HintGroup;
            boardPos=boardRect.localPosition;hintPos=hintRect.localPosition;BoardRoot=boardRect.gameObject;
            boardGroup.alpha=hintGroup.alpha=0;
        }
        static TextAnchor trueAnchor()=>TextAnchor.MiddleLeft;
        public void Instruments(float velocity,float integrity,int leg,float distance,bool parked,bool crane,float x,float h,string destination,string time)
        {
            speed.text=crane?x.ToString("+0.0;-0.0;0.0"):Mathf.Abs(velocity*3.6f).ToString("00");unit.text=crane?"X / М":"КМ/Ч";
            route.text=destination;Dashboard.text=crane?$"ВЫСОТА  {h:0.00} М":$"{distance:0} М";
            cargo.text=$"{Mathf.Max(0,integrity):0}%";cargo.color=cargoBar.color=integrity<45?new Color(1,.32f,.19f):CabinUI.Mint;
            cargoBar.rectTransform.sizeDelta=new Vector2(cargoSize.x*Mathf.Clamp01(integrity/100),cargoSize.y);
            status.text=crane?"КРАН РАЗВЁРНУТ":parked?"СТОЯНОЧНЫЙ ТОРМОЗ":"ХОД / ГРУЗ ЗАКРЕПЛЁН";clock.text=$"РЕЙС {leg+1:00} / 03     {time}";
        }
        public void Tick(bool showBoard,string board,string hint,float dt)
        {
            Board.text=board;
            if(hint!=hintPending){hintPending=hint;hintAge=0;}
            hintAge+=dt;
            // Fade the outgoing panel completely before admitting the incoming panel.
            if(showBoard)
            {
                hintGroup.alpha=Mathf.MoveTowards(hintGroup.alpha,0,dt*View.FadeSpeed);
                boardGroup.alpha=Mathf.MoveTowards(boardGroup.alpha,hintGroup.alpha<=.001f?1:0,dt*View.FadeSpeed);
            }
            else
            {
                boardGroup.alpha=Mathf.MoveTowards(boardGroup.alpha,0,dt*View.FadeSpeed);
                bool changing=hintShown!=hintPending;
                float target=boardGroup.alpha>.001f||changing?0:hintAge>12?.66f:1;
                hintGroup.alpha=Mathf.MoveTowards(hintGroup.alpha,target,dt*View.FadeSpeed);
                if(hintGroup.alpha<=.001f&&changing){hintShown=hintPending;Radio.text=hintShown;}
            }
            BoardRoot.SetActive(boardGroup.alpha>.001f);
            hintRect.gameObject.SetActive(hintGroup.alpha>.001f);
            boardRect.localPosition=boardPos+Vector3.down*(1-boardGroup.alpha)*View.SlidePixels;
            hintRect.localPosition=hintPos+Vector3.down*(1-hintGroup.alpha)*View.SlidePixels;
            boardRect.localScale=Vector3.one*Mathf.Lerp(.985f,1,boardGroup.alpha);
        }
        public void HideAll(){BoardRoot.SetActive(false);hintRect.gameObject.SetActive(false);}
    }
}
