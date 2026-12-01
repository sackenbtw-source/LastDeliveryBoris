using System;
using System.Collections.Generic;
using UnityEngine;

namespace Boris
{
    public sealed class CockpitControls
    {
        [Serializable] public sealed class Button {public string id;public Transform root,face;public Renderer renderer;public CabinGlyph icon;public UnityEngine.UI.Image indicator;public Color color;[NonSerialized]public float press;[NonSerialized]public bool hovered;public Vector3 rest;}
        [Serializable] public sealed class Lever {public Transform pivot,knob;public UnityEngine.UI.Text label;[NonSerialized]public bool held;[NonSerialized]public float startZ,value;public Quaternion rest;}
        readonly List<Button> buttons=new();
        readonly Lever left,right;
        readonly Transform vehicle;
        readonly SeatedRig rig;
        readonly LineRenderer leftRay,rightRay;
        string leftContact,rightContact;
        public Action<string> Pressed;
        public float Left,Right,CraneX,CraneY;
        public CockpitControls(Transform root,SeatedRig seat,bool authoring=false)
        {
            vehicle=root;rig=seat;
            var layout=root.GetComponentInChildren<CabinInterfaceView>(true);
            if(!authoring)
            {
                buttons=layout.Buttons;left=layout.Left;right=layout.Right;
                foreach(var b in buttons){b.rest=b.face.localPosition;b.renderer.material=new Material(b.renderer.sharedMaterial);}
                left.rest=left.pivot.localRotation;right.rest=right.pivot.localRotation;
                leftRay=MakeRay();rightRay=MakeRay();return;
            }
            left=MakeLever(-1);right=MakeLever(1);
            MakeButton("power","ПИТАНИЕ",-.40f,.99f);
            MakeButton("park","ТОРМОЗ",-.24f,.99f);
            MakeButton("crane","КРАН",-.08f,.99f);
            MakeButton("clamp","ЗАМКИ",.08f,.99f);
            MakeButton("magnet","МАГНИТ",.24f,.99f);
            MakeButton("seat","ПОСАДКА",.40f,.99f);
            layout.Buttons=buttons;layout.Left=left;layout.Right=right;
        }
        Lever MakeLever(int side)
        {
            var lever=new Lever();
            var pedestal=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Art/LeverPedestal"),vehicle,false);
            pedestal.name=side<0?"Left lever pedestal":"Right lever pedestal";
            pedestal.transform.localPosition=new Vector3(side*.46f,.46f,-.12f);
            lever.pivot=new GameObject(side<0?"Left track lever":"Right track lever").transform;lever.pivot.SetParent(vehicle,false);lever.pivot.localPosition=new Vector3(side*.46f,1.01f,-.12f);
            AlaskaWorld.Box("Lever shaft",lever.pivot,Vector3.up*.12f,new Vector3(.035f,.24f,.035f),AlaskaWorld.ink);
            var handle=GameObject.CreatePrimitive(PrimitiveType.Capsule);handle.name="Rubber track grip";handle.transform.SetParent(lever.pivot,false);handle.transform.localPosition=Vector3.up*.25f;handle.transform.localRotation=Quaternion.Euler(0,0,90);handle.transform.localScale=new Vector3(.075f,.09f,.075f);RemoveCollider(handle);handle.GetComponent<Renderer>().sharedMaterial=AlaskaWorld.ink;lever.knob=handle.transform;
            AlaskaWorld.Box("Lever collar",lever.pivot,Vector3.up*.211f,new Vector3(.055f,.025f,.055f),AlaskaWorld.orange);
            var legend=CabinUI.Canvas("Lever legend",vehicle,new Vector3(side*.46f,.980f,.025f),.18f,180,40);legend.localRotation=Quaternion.Euler(90,0,0);
            CabinUI.Panel("Legend backing",legend,0,0,180,40,new Color(.015f,.04f,.05f,.9f));
            lever.label=CabinUI.Text("Track label",legend,0,0,176,36,side<0?"ЛЕВАЯ":"ПРАВАЯ",18,CabinUI.Ice,TextAnchor.MiddleCenter);
            return lever;
        }
        static void RemoveCollider(GameObject go){if(Application.isPlaying)UnityEngine.Object.Destroy(go.GetComponent<Collider>());else UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());}
        static GameObject Cylinder(string name,Transform parent,Vector3 position,Vector3 size,Material material)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localRotation=Quaternion.Euler(90,0,0);go.transform.localScale=size;
            RemoveCollider(go);go.GetComponent<Renderer>().sharedMaterial=material;return go;
        }
        void MakeButton(string id,string label,float x,float y)
        {
            var go=new GameObject("Control / "+id);go.transform.SetParent(vehicle,false);go.transform.localPosition=new Vector3(x,y,.345f);go.layer=8;
            var hit=go.AddComponent<BoxCollider>();hit.size=new Vector3(.145f,.14f,.065f);
            Cylinder("Control bezel",go.transform,new Vector3(0,0,.009f),new Vector3(.143f,.012f,.143f),AlaskaWorld.metal);
            var face=new GameObject("Button travel").transform;face.SetParent(go.transform,false);
            var key=Cylinder("Button cap",face,new Vector3(0,0,-.007f),new Vector3(.118f,.012f,.118f),AlaskaWorld.Mat("Button "+id,new Color(.045f,.09f,.10f)));
            var ui=CabinUI.Canvas("Button icon",face,new Vector3(0,0,-.021f),.11f,110,110);
            var icon=CabinUI.Icon(ui,id,0,0,76,CabinUI.Ice);
            var strip=CabinUI.Canvas("Button legend",go.transform,new Vector3(0,-.091f,-.017f),.15f,150,36);
            CabinUI.Text("Label",strip,0,0,150,36,label,17,CabinUI.Ice,TextAnchor.MiddleCenter);
            var indicator=CabinUI.Panel("Status diode",ui,0,44,24,4,new Color(.17f,.26f,.28f));
            buttons.Add(new Button{id=id,root=go.transform,face=face,renderer=key.GetComponent<Renderer>(),icon=icon,indicator=indicator,color=new Color(.045f,.09f,.10f)});
        }
        LineRenderer MakeRay()
        {
            var line=new GameObject("Controller pointer").AddComponent<LineRenderer>();line.transform.SetParent(vehicle,false);
            line.positionCount=2;line.startWidth=.004f;line.endWidth=.0015f;line.sharedMaterial=AlaskaWorld.lamp;line.enabled=false;return line;
        }
        public void Tick(DriverInput input,bool enabled)
        {
            foreach(var b in buttons){b.hovered=false;b.press=Mathf.MoveTowards(b.press,0,Time.deltaTime*5);b.face.localPosition=b.rest+Vector3.forward*(b.press*.009f);}
            Left=LeverValue(left,rig.LeftHand,rig.LeftTracked,input.LeftGrip,input.DriveLeft,enabled);
            Right=LeverValue(right,rig.RightHand,rig.RightTracked,input.RightGrip,input.DriveRight,enabled);
            CraneX=left.held?left.value:input.CraneHorizontal;CraneY=right.held?right.value:input.CraneVertical;
            HandlePointer(rig.LeftHand,rig.LeftTracked,input.LeftTriggerPressed,leftRay,ref leftContact);
            HandlePointer(rig.RightHand,rig.RightTracked,input.RightTriggerPressed,rightRay,ref rightContact);
        }
        float LeverValue(Lever lever,Transform hand,bool tracked,bool grip,float stick,bool enabled)
        {
            if(!lever.pivot.gameObject.activeInHierarchy)enabled=false;
            if(!enabled || !tracked || !grip)lever.held=false;
            if(enabled && tracked && grip && !lever.held && Vector3.Distance(hand.position,lever.knob.position)<.23f)
            {lever.held=true;lever.startZ=vehicle.InverseTransformPoint(hand.position).z;}
            lever.value=!enabled?0:lever.held?Mathf.Clamp((vehicle.InverseTransformPoint(hand.position).z-lever.startZ)/.18f,-1,1):stick;
            lever.pivot.localRotation=lever.rest*Quaternion.Euler(lever.value*30,0,0);return lever.value;
        }
        void HandlePointer(Transform hand,bool tracked,bool trigger,LineRenderer ray,ref string contact)
        {
            if(!tracked){ray.enabled=false;contact=null;return;}
            Vector3 start=hand.position+hand.forward*.06f,end=start+hand.forward*1.4f;
            Button hover=null,direct=null;
            foreach(var b in buttons)
            {
                if(b.root.gameObject.activeInHierarchy && Vector3.Distance(start,b.root.position)<.07f)direct=b;
            }
            if(Physics.Raycast(start,hand.forward,out RaycastHit hit,2,1<<8))
            {end=hit.point;hover=buttons.Find(b=>b.root==hit.transform);}
            ray.enabled=hover!=null;ray.SetPosition(0,start);ray.SetPosition(1,end);
            if(hover!=null)hover.hovered=true;if(direct!=null)direct.hovered=true;
            if(trigger && direct!=null)Press(direct);
            else if(direct!=null && direct.id!="clamp" && contact!=direct.id)Press(direct);
            else if(trigger && hover!=null)Press(hover);
            contact=direct?.id;
        }
        void Press(Button b){b.press=1;Pressed?.Invoke(b.id);}
        public void SetState(string id,bool active)
        {
            var b=buttons.Find(b=>b.id==id);if(b==null)return;
            b.renderer.sharedMaterial.color=b.hovered?new Color(.15f,.23f,.24f):b.color;
            b.icon.color=b.hovered?CabinUI.Amber:active?CabinUI.Mint:CabinUI.Ice;
            b.indicator.color=active?CabinUI.Mint:new Color(.17f,.26f,.28f);
        }
        public void SetMode(bool crane){left.label.text=crane?"КАРЕТКА":"ЛЕВАЯ";right.label.text=crane?"ПОДЪЁМ":"ПРАВАЯ";}
    }
}
