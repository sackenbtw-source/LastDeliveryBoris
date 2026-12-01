using System.Collections.Generic;
using UnityEngine;

namespace Boris
{
    public static partial class AlaskaWorld
    {
        [System.Serializable] public struct GroundContact {public string name;public Rect area;public float bottom;}
        public static readonly List<GroundContact> GroundContacts=new();
        public static readonly List<Rect> buildings=new();
        static readonly Dictionary<int,GameObject> PoweredSites=new();
        public static bool SitePowered(int station)=>PoweredSites.TryGetValue(station,out var lights)&&lights.activeSelf;
        public static void SetSitePowered(int station,bool enabled){if(PoweredSites.TryGetValue(station,out var lights))lights.SetActive(enabled);}

        // Every ground-supported prop is embedded below its lowest footprint sample.
        // Broad objects get a foundation instead of floating across sloping terrain.
        static GameObject GroundBox(string name,float x,float z,Vector3 size,Material mat,bool solid=false)
        {
            var area=new Rect(x-size.x*.5f,z-size.z*.5f,size.x,size.z);
            float low=float.PositiveInfinity,high=float.NegativeInfinity;
            for(int i=0;i<=4;i++)for(int j=0;j<=4;j++)
            {
                float y=GroundY(Mathf.Lerp(area.xMin,area.xMax,i/4f),Mathf.Lerp(area.yMin,area.yMax,j/4f));
                low=Mathf.Min(low,y);high=Mathf.Max(high,y);
            }
            float bottom=low-.18f,top=high+size.y;
            var p=new Vector3(x,(bottom+top)*.5f,z);var actual=new Vector3(size.x,top-bottom,size.z);
            var go=Box(name,null,p,actual,mat);GroundContacts.Add(new GroundContact{name=name,area=area,bottom=bottom});
            if(solid)Register(name,p,actual,go.transform);
            go.layer=9;go.AddComponent<BoxCollider>();return go;
        }
        static void Prop(string name,float z,float offset,Vector3 size,Material mat)
        {
            var obj=GroundBox(name,X(z)+offset,z,size,mat,true);
            Box("Snow on "+name,null,obj.transform.position+Vector3.up*(obj.transform.localScale.y*.5f+.045f),new Vector3(size.x+.08f,.09f,size.z+.08f),snow);
        }
        static void Pole(float z,float offset,bool reflective=false)
        {
            var post=GroundBox("Winter road stake",X(z)+offset,z,new Vector3(.09f,1.3f,.09f),wood);
            if(reflective)Box("White stake band",null,new Vector3(post.transform.position.x,GroundY(post.transform.position.x,z)+1.03f,z),new Vector3(.105f,.22f,.105f),snow);
        }
        static void Sign(float z,float offset,string caption,float width=2.5f)
        {
            float x=X(z)+offset,y=GroundY(x,z);
            GroundBox("Sign support",x,z+.16f,new Vector3(.13f,2.35f,.13f),wood);
            var root=new GameObject("Sign / "+caption).transform;root.SetParent(scenery,false);
            root.position=new Vector3(x,y+2.05f,z);root.rotation=Quaternion.Euler(0,Heading(z),0);
            Box("Sign board",root,Vector3.zero,new Vector3(width,.75f,.09f),wood);
            Text("Sign lettering",root,new Vector3(0,0,-.055f),caption,.075f,Color.white);
        }
        // Conforming surface strips replace level boxes laid across slopes.
        static void Ribbon(string name,float start,float end,float offset,float halfWidth,Material mat,float lift=0.018f,bool branch=false)
        {
            int n=Mathf.Max(1,Mathf.CeilToInt((end-start)/1.5f));var vertices=new Vector3[(n+1)*3];var triangles=new int[n*12];int t=0;
            for(int i=0;i<=n;i++)
            {
                float z=Mathf.Lerp(start,end,(float)i/n),center=offset+(branch?Detour(z):0);
                float slope=branch?((X(z+.5f)+Detour(z+.5f))-(X(z-.5f)+Detour(z-.5f))):Slope(z);
                float width=halfWidth*Mathf.Sqrt(1+slope*slope);
                for(int j=0;j<3;j++)vertices[i*3+j]=Point(z,center+(j-1)*width)+Vector3.up*lift;
                if(i<n)for(int j=0;j<2;j++){int a=i*3+j;triangles[t++]=a;triangles[t++]=a+3;triangles[t++]=a+1;triangles[t++]=a+1;triangles[t++]=a+3;triangles[t++]=a+4;}
            }
            var mesh=new Mesh{name=name};mesh.vertices=vertices;mesh.triangles=triangles;mesh.RecalculateNormals();MeshObject(name,mesh,mat);
        }
        static void SnowBank(float start,float end,int side,float height=1)
        {
            int n=Mathf.CeilToInt((end-start)/3);var v=new Vector3[(n+1)*3];var tris=new List<int>();
            for(int i=0;i<=n;i++)
            {
                float z=Mathf.Lerp(start,end,(float)i/n),fade=Mathf.Sin(Mathf.PI*i/n);
                float edge=side*(RoadHalfWidth(z)+.15f);
                v[i*3]=Point(z,edge)-Vector3.up*.08f;
                v[i*3+1]=Point(z,edge+side*1.1f)+Vector3.up*(height*fade);
                v[i*3+2]=Point(z,edge+side*3)-Vector3.up*.08f;
                if(i<n)for(int j=0;j<2;j++)
                {int a=i*3+j;if(side>0)tris.AddRange(new[]{a,a+3,a+1,a+1,a+3,a+4});else tris.AddRange(new[]{a,a+1,a+3,a+1,a+4,a+3});}
            }
            var mesh=new Mesh{name="Snowbank"};mesh.vertices=v;mesh.SetTriangles(tris,0);mesh.RecalculateNormals();MeshObject("Snowbank along winter road",mesh,snow);
        }
        static void BuildRoadEvents()
        {
            // First leg: depot exit, logging bend, uneven timber crossing and a snow pinch.
            Sign(48,8,"КОРДОН →");
            Prop("штабель брёвен",110,-3.7f,new Vector3(4.2f,1.1f,3),wood);
            Prop("штабель брёвен",119,-4.4f,new Vector3(3.5f,.8f,3),wood);
            SnowBank(145,215,-1,.8f);SnowBank(270,335,1,1.1f);
            Prop("валун у колеи",330,3.5f,new Vector3(2.8f,1.1f,3),metal);
            Prop("край вырубки",466,-4,new Vector3(3.5f,.9f,2),wood);
            Sign(510,9,"НЕРОВНАЯ ДОРОГА",3.2f);
            for(float z=550;z<590;z+=2.5f)Ribbon("Embedded corduroy timber",z,z+.6f,0,5.4f,wood,.022f);
            SnowBank(605,650,-1,1.25f);SnowBank(605,650,1,1.05f);
            Prop("снежный нанос",694,-3.8f,new Vector3(3.3f,.65f,3),snow);
            Sign(805,9,"ЛЕСНОЙ КОРДОН",3);
            // Second leg: loaded ascent, camber, braking before bridge, then rock cut.
            Sign(980,9,"ПОДЪЁМ");SnowBank(1040,1100,-1,1);
            Prop("скальный выступ",1150,4.1f,new Vector3(2.9f,1.6f,3.5f),metal);
            for(float z=1190;z<1230;z+=3)Ribbon("Buried cross timber",z,z+.55f,0,5.4f,wood,.02f);
            Sign(1360,8,"МОСТ\n10 КМ/Ч",2);
            foreach(float z in new[]{1390f,1410f,1495f})for(int side=-1;side<=1;side+=2)Pole(z,side*6.5f,true);
            for(float z=1532;z<=1560;z+=6)
                for(int side=-1;side<=1;side+=2)Prop("скала у подъёма",z,side*(RoadHalfWidth(z)+.3f),new Vector3(3,2.8f,5.5f),metal);
            Prop("обломок скалы",1760,-3.8f,new Vector3(3.2f,1.3f,3),metal);
            SnowBank(1840,1880,1,.9f);Sign(1950,9,"РЕТРАНСЛЯТОР",3);
            // Third leg: exposed winter road and a genuine rough / smooth route choice.
            for(float z=2150;z<3180;z+=55)
            {
                if(z>2480 && z<2830)continue;
                Pole(z,RoadHalfWidth(z)+.9f,true);
                if(z>2860)Pole(z,-RoadHalfWidth(z)-.9f,true);
            }
            SnowBank(2190,2240,1,1.2f);Prop("снежный нанос",2300,-3.7f,new Vector3(3.2f,.85f,3),snow);
            for(float z=2320;z<2370;z+=4)Ribbon("Frozen ruts",z,z+.7f,0,5.3f,snow,.028f);
            Sign(2450,9,"ПРЯМО — ГАТЬ\nОБЪЕЗД СПРАВА",3.2f);
            Clearings.Add(Rect.MinMaxRect(X(2630)-11,2470,X(2630)+35,2840));
            Ribbon("Packed bypass",2490,2820,0,4.1f,road,.012f,true);
            for(float z=2520;z<2780;z+=3.3f)Ribbon("Rough timber causeway",z,z+.65f,0,5.5f,wood,.04f);
            for(float z=2515;z<2810;z+=38)Pole(z,Detour(z)+4.8f,true);
            // A felled trunk lies beside the causeway, with a passable gap on the main line.
            Prop("спиленное дерево",2650,-7.8f,new Vector3(7,.75f,1.3f),wood);
            SnowBank(2860,2910,-1,1.2f);
            for(float z=2970;z<3020;z+=3)Ribbon("Frozen washboard",z,z+.55f,0,5.4f,snow,.025f);
            Sign(3155,9,"МЕТЕОСТАНЦИЯ",3);SnowBank(3090,3140,1,.9f);
            // Sparse, functional guidance at difficult bends. No roadside fences or joke signs.
            foreach(float z in new[]{158f,213f,370f,503f,660f,738f,1018f,1250f,1588f,1665f,1800f})
                Pole(z,RoadHalfWidth(z)+1.1f,true);
        }
        static void Pad(float z,float minX,float maxX,float from,float to)
        {
            int n=Mathf.CeilToInt((to-from)/2);var vertices=new Vector3[(n+1)*2];var tris=new List<int>();
            for(int i=0;i<=n;i++)
            {
                float zz=z+Mathf.Lerp(from,to,(float)i/n);
                vertices[i*2]=new Vector3(minX,GroundY(minX,zz)+.012f,zz);vertices[i*2+1]=new Vector3(maxX,GroundY(maxX,zz)+.012f,zz);
                if(i<n){int a=i*2;tris.AddRange(new[]{a,a+2,a+1,a+1,a+2,a+3});}
            }
            var mesh=new Mesh{name="Packed station yard"};mesh.vertices=vertices;mesh.SetTriangles(tris,0);mesh.RecalculateNormals();MeshObject("Packed station yard",mesh,road);
        }
        static void BuildStation(float z,string title,int index)
        {
            float x=X(z),y=Y(z);
            Clearings.Add(Rect.MinMaxRect(x-20,z-26,x+20,z+26));
            Pad(z,x-18,x+16,-24,24);
            // Receiving pallet is two metres from the service door; the outgoing pallet faces it.
            var building=GroundBox("Склад / "+title,x-10,z+2.3f,new Vector3(7,3.5f,9),wood,true);
            buildings.Add(new Rect(x-13.5f,z-2.2f,7,9));
            Box("Building snow roof",null,new Vector3(x-10,y+3.72f,z+2.3f),new Vector3(7.7f,.42f,9.7f),snow);
            Box("Service door",null,new Vector3(x-6.47f,y+1.18f,z+2.3f),new Vector3(.08f,2.32f,1.5f),metal);
            GroundBox("Door step",x-5.9f,z+2.3f,new Vector3(1.1f,.13f,1.7f),wood);
            var lettering=Text("Service building name",scenery,new Vector3(x-10,y+2.6f,z-2.26f),title,.085f,Color.white);
            for(int side=-1;side<=1;side+=2)
                Box("Unlit window",null,new Vector3(x-10+side*2.05f,y+1.8f,z-2.23f),new Vector3(1.22f,1.32f,.05f),ink);
            var lightRoot=new GameObject("Power restored / "+title);lightRoot.transform.SetParent(scenery,false);PoweredSites[index]=lightRoot;
            for(int side=-1;side<=1;side+=2)
                Box("Lit window",lightRoot.transform,new Vector3(x-10+side*2.05f,y+1.8f,z-2.24f),new Vector3(1.2f,1.3f,.06f),lamp);
            lightRoot.SetActive(index==0||index==3);
            // A small covered store puts the outgoing load immediately beside a building too.
            GroundBox("Склад выдачи",x+8.1f,z+2.3f,new Vector3(4.2f,2.8f,7),metal,true);
            buildings.Add(new Rect(x+6,z-1.2f,4.2f,7));
            Box("Store snow roof",null,new Vector3(x+8.1f,y+3,z+2.3f),new Vector3(4.7f,.4f,7.6f),snow);
            Box("Store door",null,new Vector3(x+5.96f,y+1.1f,z+2.3f),new Vector3(.08f,2.15f,1.8f),wood);
            for(int side=-1;side<=1;side+=2)
            {
                GroundBox("Cargo pallet",x+side*4,z+2.3f,new Vector3(1.55f,.285f,1.45f),wood,true);
                GroundBox("Dock sign post",x+side*4,z+3.85f,new Vector3(.1f,1.5f,.1f),wood);
                Box("Dock instruction board",null,new Vector3(x+side*4,y+1.3f,z+3.7f),new Vector3(1.4f,.46f,.08f),metal);
                Text("Dock instruction",scenery,new Vector3(x+side*4,y+1.3f,z+3.65f),side<0?"ПРИЁМ":"ВЫДАЧА",.075f,Color.white);
            }
            // Two short painted stop lines, not a giant orange pad across the landscape.
            Box("Bay left guide",null,new Vector3(x-1.7f,y+.027f,z),new Vector3(.1f,.025f,6),orange);
            Box("Bay right guide",null,new Vector3(x+1.7f,y+.027f,z),new Vector3(.1f,.025f,6),orange);
            Box("Bay stop line",null,new Vector3(x,y+.027f,z+3.3f),new Vector3(3.5f,.025f,.12f),orange);
            Sign(z-12,7,"ПОГРУЗКА\nСТОП У ЛИНИИ",2.6f);
            if(index==1)
            {
                // Petrovich's trailer blocks the direct approach to his shed, not the road.
                Prop("прицеп Петровича",z-10,-8,new Vector3(3.7f,1.25f,2),metal);
                for(int side=-1;side<=1;side+=2)
                    GroundBox("Trailer wheel",x-8+side*1.5f,z-10,new Vector3(.55f,.65f,1),ink);
            }
            if(index==2)
            {
                for(int dx=-1;dx<=1;dx+=2)for(int dz=-1;dz<=1;dz+=2)
                    GroundBox("Tower footing",x-12+dx*1.7f,z+15+dz*1.7f,new Vector3(.7f,1,.7f),metal,true);
                // Four narrow mast legs descend into those foundations.
                for(int dx=-1;dx<=1;dx+=2)for(int dz=-1;dz<=1;dz+=2)
                    Box("Relay mast leg",null,new Vector3(x-12+dx*1.7f,y+8,z+15+dz*1.7f),new Vector3(.2f,16,.2f),metal);
                for(float h=3;h<=15;h+=3)Box("Relay cross member",null,new Vector3(x-12,y+h,z+15),new Vector3(3.6f,.18f,3.6f),metal);
                Box("Relay beacon",lightRoot.transform,new Vector3(x-12,y+16.4f,z+15),new Vector3(.4f,.4f,.4f),lamp);
            }
            if(index==3)
            {
                GroundBox("Weather instrument pole",x-15,z+16,new Vector3(.15f,5,.15f),metal);
                Box("Weather vane",null,new Vector3(x-15,y+5,z+16),new Vector3(2,.12f,.12f),orange);
                GroundBox("Instrument shelter legs",x+9,z+15,new Vector3(1.4f,1.2f,1.4f),wood);
                Box("Weather instrument shelter",null,new Vector3(x+9,y+1.7f,z+15),new Vector3(1.6f,1,1.6f),snow);
            }
        }
    }
}
