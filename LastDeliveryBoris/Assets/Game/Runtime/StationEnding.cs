using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Boris
{
    public sealed class StationEnding
    {
        public readonly Transform Room,SeatMount;
        readonly Text numbers;
        readonly GameObject exterior;
        public StationEnding()
        {
            Room=Object.Instantiate(Resources.Load<GameObject>("Art/TeaRoom")).transform;
            Room.name="Weather station break room";
            Room.SetPositionAndRotation(AlaskaWorld.Point(3240.1f,-10)+Vector3.up*.12f,Quaternion.Euler(0,180,0));
            var shelter=AlaskaWorld.Scenery.Find("Third route - polar station/Meteorological station/DepotOffice");
            if(shelter)exterior=shelter.gameObject;
            foreach(var r in Room.GetComponentsInChildren<MeshRenderer>()){
                foreach(string wood in new[]{"Pine","Birch","Endgrain"})if(r.name=="Station "+wood)r.sharedMaterial=Resources.Load<Material>("Art/Station"+wood);
                if(r.name=="Station Jar glass")r.sharedMaterial=new Material(Resources.Load<Shader>("Art/PreserveGlass"));
            }
            SeatMount=new GameObject("Chair tracking space").transform;
            SeatMount.SetParent(Room,false);SeatMount.localPosition=Vector3.down*.39f;
            AddLight("Reading lamp",new Vector3(-.52f,1.14f,.80f),new Color(1,.78f,.52f),1.48f,3.8f);
            AddLight("Ceiling bounce",new Vector3(-.25f,2.25f,-.5f),new Color(1,.85f,.68f),1.18f,4.7f);
            AddLight("Winter window",new Vector3(-.85f,1.68f,2.5f),new Color(.49f,.69f,.86f),1.6f,7);
            Plane("Window glazing",new Vector3(-.76f,1.53f,1.64f),new Vector2(2.17f,1.14f),"CabGlass");
            Plane("Steam above tea",new Vector3(-.23f,1.077f,.235f),new Vector2(.16f,.232f),"TeaSteam");
            // The sheet lies on the painted backing built into TeaRoom.fbx.
            var card=CabinUI.Canvas("End of shift record",Room,new Vector3(1.18f,1.59f,1.538f),1.08f,620,286);
            CabinUI.Panel("Cream paper",card,0,0,620,286,new Color(.90f,.865f,.755f));
            var ink=new Color(.13f,.20f,.18f);
            CabinUI.Text("Station",card,0,102,544,32,"МЕТЕОСТАНЦИЯ  /  ЖУРНАЛ ВАХТЫ",20,ink);
            CabinUI.Text("Result",card,0,47,544,69,"Игра пройдена",52,ink);
            CabinUI.Panel("Rule",card,0,1,544,2,new Color(.52f,.54f,.45f));
            numbers=CabinUI.Text("Cargo record",card,0,-34,544,36,"",23,ink);
            CabinUI.Text("Return",card,0,-100,544,40,"A / ВВОД   В ГЛАВНОЕ МЕНЮ",24,new Color(.20f,.32f,.28f),TextAnchor.MiddleLeft,true);
            Room.gameObject.SetActive(false);
        }
        void AddLight(string name,Vector3 position,Color color,float intensity,float range)
        {
            var lamp=new GameObject(name).AddComponent<Light>();lamp.transform.SetParent(Room,false);lamp.transform.localPosition=position;
            lamp.type=LightType.Point;lamp.color=color;lamp.intensity=intensity;lamp.range=range;lamp.renderMode=LightRenderMode.ForcePixel;
        }
        void Plane(string name,Vector3 position,Vector2 size,string material)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Quad);go.name=name;go.transform.SetParent(Room,false);go.transform.localPosition=position;
            go.transform.localScale=new Vector3(size.x,size.y,1);Object.Destroy(go.GetComponent<Collider>());
            var r=go.GetComponent<MeshRenderer>();r.sharedMaterial=Resources.Load<Material>("Art/"+material);r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        }
        public void Enter(SeatedRig rig,int deliveries,float score,string time)
        {
            numbers.text=deliveries>0?$"Доставок  {deliveries}     Груз  {score/deliveries:0}%     Время  {time}":string.Empty;
            if(exterior)exterior.SetActive(false);
            Room.gameObject.SetActive(true);rig.Origin.SetParent(SeatMount,false);
        }
        public void Leave(SeatedRig rig,Transform vehicle)
        {
            rig.Origin.SetParent(vehicle,false);Room.gameObject.SetActive(false);if(exterior)exterior.SetActive(true);
        }
    }
}
