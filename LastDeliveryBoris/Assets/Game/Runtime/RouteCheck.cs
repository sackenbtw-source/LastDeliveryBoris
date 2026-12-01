using System.IO;
using System.Text;
using UnityEngine;

namespace Boris
{
    public static class RouteCheck
    {
        static float Bypass(float z,float start,float end,float side)
        {
            return side*Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,start+18,z))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(end-18,end,z)));
        }
        public static Vector2 Path(float z,bool smooth=true)=>new(AlaskaWorld.X(z)+Bypass(z,65,151,2.8f)+Bypass(z,300,363,-2.7f)+Bypass(z,435,498,2.6f)
            +Bypass(z,659,731,2.7f)+Bypass(z,1115,1188,-2.7f)+Bypass(z,1718,1798,2.9f)
            +Bypass(z,2175,2214,-2.8f)+Bypass(z,2209,2255,2.8f)
            +Bypass(z,2263,2319,3.35f)+Bypass(z,2314,2368,-3.3f)
            +Bypass(z,2983,3030,-3.2f)+Bypass(z,3027,3077,-3.15f)+Bypass(z,3068,3121,3.25f)
            +(smooth?AlaskaWorld.Detour(z)+Bypass(z,2553,2599,-2.15f)+Bypass(z,2680,2727,2.15f):0),z);
        public static Vector2 Pilot(VehicleMotor motor,float throttle=.84f,bool smooth=true)
        {
            float forwardLook=Mathf.Max(2.8f,6*Mathf.Cos(motor.Heading*Mathf.Deg2Rad));
            Vector2 delta=Path(motor.Position.y+forwardLook,smooth)-motor.Position;
            float alpha=Mathf.DeltaAngle(motor.Heading,Mathf.Atan2(delta.x,delta.y)*Mathf.Rad2Deg)*Mathf.Deg2Rad;
            float limit=(AlaskaWorld.RoadDistance(motor.Position)>6.7f?2.7f:VehicleMotor.TopSpeed)*motor.LoadFactor;
            float velocity=limit*throttle;
            float desiredYaw=2*velocity*Mathf.Sin(alpha)/Mathf.Max(2,delta.magnitude);
            float difference=desiredYaw*1.5f/limit;
            return new Vector2(Mathf.Clamp(throttle+difference,-1,1),Mathf.Clamp(throttle-difference,-1,1));
        }
        public static bool Run(string output)
        {
            bool ok=true;var report=new StringBuilder();
            void Check(bool valid,string detail){ok&=valid;report.AppendLine((valid?"PASS: ":"FAIL: ")+detail);}
            int intrusions=0;
            foreach(var tree in AlaskaWorld.Trees)foreach(var yard in AlaskaWorld.Clearings)
            {
                Vector2 closest=new(Mathf.Clamp(tree.position.x,yard.xMin,yard.xMax),Mathf.Clamp(tree.position.y,yard.yMin,yard.yMax));
                if((tree.position-closest).sqrMagnitude<tree.radius*tree.radius)intrusions++;
            }
            Check(AlaskaWorld.Trees.Count>=1300 && intrusions==0,$"{AlaskaWorld.Trees.Count} trees; {intrusions} crown / yard overlaps");
            foreach(var gap in AlaskaWorld.Ravines)
            {
                float z=(gap.x+gap.y)*.5f,x=AlaskaWorld.X(z);
                Check(!VehicleMotor.FootprintSupported(new Vector2(x+18,z),0),$"ravine {z}: no invisible ground outside bridge");
                Check(VehicleMotor.FootprintSupported(new Vector2(x,z),0),$"ravine {z}: supported deck");
                Check(VehicleMotor.FootprintBlocked(new Vector2(x+2.5f,z),0,out _),$"ravine {z}: working rails");
                Check(VehicleMotor.FootprintBlocked(new Vector2(0,1381),0,out _) && !VehicleMotor.FootprintBlocked(Path(1381),AlaskaWorld.Heading(1381),out _),"bridge approach bends around a solid rock and leaves a clear return to the deck");
                float joint=gap.x-4+2*(gap.y-gap.x+8)/9;
                Check(AlaskaWorld.Roughness(joint)>.2f && AlaskaWorld.Roughness(joint+2)<.01f,"timber deck joint produces localized surface feedback");
            }
            foreach(float z in AlaskaWorld.StationZ)
                Check(Mathf.Abs(AlaskaWorld.Y(z-10)-AlaskaWorld.Y(z+10))<.001f && !VehicleMotor.FootprintBlocked(new Vector2(AlaskaWorld.X(z),z),0,out _),$"level and clear station at {z}");
            foreach(bool smooth in new[]{false,true})
            {
                var driver=new VehicleMotor();driver.Reset(Path(2470,smooth),0);int hits=0;
                for(int step=0;step<6000 && driver.Position.y<2830;step++)
                {var command=Pilot(driver,.68f,smooth);driver.StepTracks(command.x,command.y,false,.05f);if(driver.CollisionSpeed>.01f){hits++;break;}}
                Check(driver.Position.y>2829 && hits==0,$"{(smooth?"smooth bypass":"direct rough causeway")}: full drivable branch, no collisions");
            }
            Check(AlaskaWorld.Roughness(Path(2630,false))>.8f && AlaskaWorld.Roughness(Path(2630,true))<.01f,"route choice changes cargo exposure to roughness");
            Check(AlaskaWorld.RoadDistance(Path(2630,true))<.01f,"packed bypass uses road traction, not off-road penalty");
            int floating=0;float worst=0;string worstName="";
            foreach(var contact in AlaskaWorld.GroundContacts)
                for(int i=0;i<=4;i++)for(int j=0;j<=4;j++)
                {
                    float gap=contact.bottom-AlaskaWorld.GroundY(Mathf.Lerp(contact.area.xMin,contact.area.xMax,i/4f),Mathf.Lerp(contact.area.yMin,contact.area.yMax,j/4f));
                    if(gap>0.03f)floating++;if(gap>worst){worst=gap;worstName=contact.name;}
                }
            Check(floating==0,$"ground support audit: {AlaskaWorld.GroundContacts.Count} supports, {floating} unsupported samples, worst gap {worst:F3}m {worstName}");
            foreach(float station in AlaskaWorld.StationZ)
            {
                float x=AlaskaWorld.X(station);bool receivingNearDoor=false,issuingNearStore=false;
                foreach(var building in AlaskaWorld.buildings)
                {
                    float Distance(float px)=>Vector2.Distance(new Vector2(px,station+2.3f),new Vector2(Mathf.Clamp(px,building.xMin,building.xMax),Mathf.Clamp(station+2.3f,building.yMin,building.yMax)));
                    receivingNearDoor|=Distance(x-4)<2.6f;issuingNearStore|=Distance(x+4)<2.6f;
                }
                Check(receivingNearDoor && issuingNearStore,$"station {station}: both pallets beside buildings (<=2.6m), turning lane clear");
            }
            Check(GameObject.Find("Cliff edge fence")==null && GameObject.Find("Bend chevron")==null,"no long cliff fences or highway chevrons");
            foreach(var obstacle in AlaskaWorld.Scenery.GetComponentsInChildren<WorldObstacle>())
            {
                if(obstacle.name!="валун у колеи")continue;
                var visible=obstacle.transform.parent.GetComponent<MeshRenderer>();var footprint=obstacle.Footprint;
                Check(visible!=null && visible.enabled && Mathf.Abs(visible.bounds.size.x-footprint.width)<.05f && Mathf.Abs(visible.bounds.size.z-footprint.height)<.05f && visible.bounds.size.y>.8f,"330m roadside rock: visible dimensions match its collision footprint");
            }
            File.WriteAllText(output,report.ToString());Debug.Log("ROUTE GEOMETRY\n"+report);return ok;
        }
    }
}
