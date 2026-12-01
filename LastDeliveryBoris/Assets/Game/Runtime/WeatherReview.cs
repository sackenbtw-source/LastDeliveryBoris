using UnityEngine;

namespace Boris
{
    public sealed partial class DeliveryGame
    {
        static readonly float[] WeatherViews={2150,2183,2277,2286,2316,2445,2507,2560,2588,2682,2788,2877,2938,2990,3034,3072,3186,3222,3238};
        System.Collections.IEnumerator CheckFinalStart()
        {
            yield return null;
            Check(leg==2 && firstLeg==2 && At(2030) && phase==Phase.Briefing && freight.State==FreightRig.Location.Source &&
                AlaskaWorld.SitePowered(2),"shortcut starts at relay with supplies, powered mast and parked cab");
            Interact();Simulate(4,0,0);
            Check(phase==Phase.Active && finalClock==FinalRoad.DepartureWindow && !finalDeparted,"loading at relay consumes no road closure time");
            var root=System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath,".."));
            CaptureCamera(view,root,"final-start","weather-review");
            Debug.Log("FINAL SHORTCUT "+(testOK?"PASS":"FAIL"));Application.Quit(testOK?0:1);
        }
        void CheckWinterRoad(string root,bool photos)
        {
            foreach(float z in new[]{2301f,2335,3053,3090})
            {
                var middle=new Vector2(AlaskaWorld.X(z),z);
                Check(VehicleMotor.FootprintBlocked(middle,AlaskaWorld.Heading(z),out var hazard) &&
                    !VehicleMotor.FootprintBlocked(RouteCheck.Path(z),AlaskaWorld.Heading(z),out _),
                    $"final obstacle at {z:F0} interrupts centre line; marked side passes ({hazard})");
            }
            void RunBranch(bool bypass,bool protect,out float seconds,out float damage)
            {
                var d=new VehicleMotor{LoadFactor=.93f};d.Reset(RouteCheck.Path(2490,bypass),0);
                seconds=damage=0;string contact=null;
                while(d.Position.y<2820 && seconds<160){
                    // Enter the entire timber section at the posted ten km/h, including the gaps between sleepers.
                    bool approachingTimber=d.Position.y>=2502 && d.Position.y<2782;
                    float cruise=protect && !bypass && approachingTimber?.40f:.90f;
                    if(bypass)cruise=.74f;
                    var tracks=RouteCheck.Pilot(d,cruise,bypass);d.StepTracks(tracks.x,tracks.y,false,.05f);
                    damage+=FinalRoad.GlassDamage(d.Position,d.Speed,.05f);seconds+=.05f;
                    if(d.CollisionName!=null){contact=d.CollisionName;break;}
                }
                Check(d.Position.y>=2820 && contact==null,$"final {(bypass?"bypass":"causeway")} {(protect?"careful":"fast")}: {seconds:F1}s / glass loss {damage:F1}% / contact {contact}");
            }
            RunBranch(false,false,out float fast,out float risk);
            RunBranch(false,true,out float careful,out float safe);
            RunBranch(true,true,out float outside,out float bypassLoss);
            Check(fast<outside && fast<careful && risk>35 && safe<10 && bypassLoss<5,
                $"fork tradeoff measured: fast {fast:F1}s / {risk:F1}%, slowed {careful:F1}s / {safe:F1}%, bypass {outside:F1}s / {bypassLoss:F1}%");
            float BrakeDistance(float z)
            {
                var d=new VehicleMotor{LoadFactor=.93f};
                d.Reset(new Vector2(AlaskaWorld.X(z),z),AlaskaWorld.Heading(z));
                for(int i=0;i<260 && d.Speed<4.2f;i++){var t=RouteCheck.Pilot(d,.86f);d.StepTracks(t.x,t.y,false,.05f);}
                float travel=0;for(int i=0;i<120;i++){var last=d.Position;d.StepTracks(0,0,true,.05f);travel+=Vector2.Distance(last,d.Position);}
                return travel;
            }
            float dry=BrakeDistance(15),slick=BrakeDistance(2917);
            Check(slick>dry*2,$"loaded stopping distance, packed snow {dry:F1}m / exposed ice {slick:F1}m");
            Check(FinalRoad.SnowDepth(new Vector2(AlaskaWorld.X(2198)+4,2198))>.8f &&
                FinalRoad.SnowDepth(RouteCheck.Path(2198))<.2f,"wind slab has deep core and passable shoulder");
            Check(Resources.Load<Material>("Art/WindSnow")?.shader.isSupported==true &&
                FinalRoad.VisibilityLoad(2950,0)>FinalRoad.VisibilityLoad(2050,0)+.5f,"supported snow shader and gusts peak on exposed ice");
            if(!photos)return;
            var cam=new GameObject("Polar route inspection camera").AddComponent<Camera>();cam.CopyFrom(view);cam.enabled=false;
            cam.stereoTargetEye=StereoTargetEyeMask.None;
            void Picture(string name,Vector3 from,Vector3 aim,float lens){
                cam.transform.position=from;cam.transform.LookAt(aim);cam.fieldOfView=lens;CaptureCamera(cam,root,name,"weather-review");
            }
            foreach(var item in new[]{(2299f,3.8f,"windfall"),(2579f,7f,"bypass-tooth"),(2630f,-1f,"corduroy"),(2938f,-2f,"ice-bend"),(3240f,-8.7f,"station")}){
                float z=item.Item1;
                Vector3 target=AlaskaWorld.Point(z,item.Item2+(item.Item3=="bypass-tooth"?FinalRoad.Bypass(z):0));
                var light=new GameObject("Inspection light").AddComponent<Light>();light.type=LightType.Directional;light.intensity=.93f;light.transform.rotation=Quaternion.Euler(43,-22,0);
                Picture(item.Item3,target+new Vector3(8,5,-12),target+Vector3.up*1.1f,61);light.enabled=false;Destroy(light.gameObject);
            }
            Destroy(cam.gameObject);
        }
    }
}
