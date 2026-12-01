using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace Boris
{
    public sealed partial class DeliveryGame
    {
        bool testOK=true;
        readonly StringBuilder testReport=new();
        void Check(bool valid,string detail)
        {
            testOK&=valid;testReport.AppendLine((valid?"PASS: ":"FAIL: ")+detail);Debug.Log((valid?"CAMPAIGN PASS: ":"CAMPAIGN FAIL: ")+detail);
        }
        bool CraneTo(float x,float height)
        {
            for(int i=0;i<1600;i++)
            {
                float dx=x-freight.Carriage,dy=height-freight.Height;
                if(Mathf.Abs(dx)<.018f && Mathf.Abs(dy)<.018f)return true;
                float horizontal=0,vertical=0;
                if(freight.Attached && Mathf.Abs(dx)>.018f && freight.Height<2.65f)vertical=1;
                else if(Mathf.Abs(dx)>.018f)horizontal=Mathf.Clamp(dx/(1.05f*.05f),-1,1);
                else vertical=Mathf.Clamp(dy/(.8f*.05f),-1,1);
                Simulate(.05f,0,0,horizontal,vertical);
            }
            return false;
        }
        void CheckCockpit()
        {
            // Synthetic tracked poses exercise the same grabs and ray/button code as real hands.
            seat.LeftTracked=true;seat.RightTracked=false;input.LeftGrip=true;input.DriveLeft=input.DriveRight=0;
            seat.LeftHand.position=vehicle.TransformPoint(new Vector3(-.42f,1.26f,-.12f));controls.Tick(input,true);
            seat.LeftHand.position+=vehicle.forward*.18f;controls.Tick(input,true);
            Check(controls.Left>.95f && Mathf.Abs(controls.Right)<.001f,"grabbing and pushing left lever drives only its track");
            input.LeftGrip=false;controls.Tick(input,true);Check(Mathf.Abs(controls.Left)<.001f,"released hand lever returns to neutral");
            seat.LeftTracked=false;seat.RightTracked=true;seat.RightHand.position=vehicle.TransformPoint(new Vector3(-.40f,.99f,-.2f));
            seat.RightHand.rotation=vehicle.rotation;input.RightTriggerPressed=true;controls.Tick(input,true);
            Check(power,"controller ray and trigger operate the physical power button");
            input.RightTriggerPressed=false;seat.RightHand.position=vehicle.TransformPoint(new Vector3(-.40f,.99f,.285f));controls.Tick(input,true);
            Check(!power,"direct controller touch operates the same physical button");controls.Tick(input,true);Check(!power,"held touch does not retrigger a toggle");
            seat.RightTracked=false;controls.Tick(input,false);input.RightTriggerPressed=false;
        }
        void CheckCabinUI()
        {
            var v=hud.View;bool noOverlap=true;var original=v.BoardAnchor.localPosition;
            v.BoardAnchor.localPosition+=new Vector3(.12f,.03f,0);var authored=v.BoardAnchor.localPosition;
            int font=v.Speed.fontSize;v.Speed.fontSize=61;
            var label=v.transform.Find("Instrument LCD/Serial").gameObject;label.SetActive(false);
            for(int i=0;i<200;i++)
            {
                hud.Tick((i/37)%2==0,"Preview","Hint "+(i/19),.016f);
                noOverlap&=v.BoardGroup.alpha<=.001f||v.HintGroup.alpha<=.001f;
            }
            hud.Instruments(2,90,0,500,true,true,2,1.5f,"Test","00:00");
            Check(noOverlap,"briefing and hint never overlap during rapid transitions");
            Check(v.BoardAnchor.localPosition==authored && v.Speed.fontSize==61 && !label.activeSelf,"authored anchor, font size and hidden label survive runtime updates");
            Check(v.Buttons.Count==6 && v.Buttons.TrueForAll(b=>b.icon!=null&&b.root.GetComponent<Collider>()!=null),"prefab binds all six interactive control icons and colliders");
            var bar=v.CargoBar.rectTransform;var corners=new Vector3[4];
            hud.Instruments(0,100,0,500,true,false,0,0,"","");bar.GetWorldCorners(corners);
            var left=corners[0];float full=Vector3.Distance(left,corners[3]);bool drains=full>.025f;
            foreach(float percent in new[]{71f,33f,0f,100f}){
                hud.Instruments(0,percent,0,500,true,false,0,0,"","");bar.GetWorldCorners(corners);
                drains&=Vector3.Distance(left,corners[0])<.00001f && Mathf.Abs(Vector3.Distance(left,corners[3])-full*percent/100)<.00001f;
            }
            Check(drains,"cargo gauge left edge stays fixed through damage, empty and refill");
            v.BoardAnchor.localPosition=original;v.Speed.fontSize=font;label.SetActive(true);
        }
        IEnumerator CampaignSmoke()
        {
            yield return new WaitForSeconds(2);
            string root=Path.GetFullPath(Path.Combine(Application.dataPath,".."));
            bool relayPhotos=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--relay-photos")>=0;
            bool winterPhotos=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--winter-photos")>=0;
            Check(RouteCheck.Run(Path.Combine(root,"route-check.txt")),"world geometry and tree clearances");
            CheckWinterRoad(root,winterPhotos);
            Check(phase==Phase.Menu && mainMenu.activeSelf,"full launch shows main menu");
            CheckShiftLedger(root);Interact();
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--sound-check")>=0)yield return CheckCabAudio();
            yield return Screenshot(root,"campaign-briefing.png");
            Check(CabinUI.Sans!=null && CabinUI.Sans.HasCharacter('Я') && CabinUI.Mono.HasCharacter('0'),"bundled instrument fonts include Cyrillic and digits");
            var instrumentSpeed=hud.View.Speed;
            Check(instrumentSpeed.cachedTextGenerator.vertexCount>4 && dashboard.cachedTextGenerator.vertexCount>4,"speed and distance have visible generated text geometry");
            Interact();Check(phase==Phase.Active,"briefing starts the shift");
            hud.Tick(false,BoardText(),"",.08f);float cardAlpha=boardRoot.GetComponent<CanvasGroup>().alpha;
            Check(cardAlpha>0 && cardAlpha<1,"dispatch card fades through intermediate opacity");
            CheckCabinUI();CheckCockpit();
            yield return HardwareSoftwareChecks();
            yield return SignLightingCheck(root);
            Control("power");Control("park");Simulate(1,1,1);
            Check(park && motor.Position.sqrMagnitude<.01f,"unloaded vehicle cannot leave the depot");
            float drivingSeconds=0,handlingSeconds=0;bool failedDrive=false;
            for(int mission=0;mission<3;mission++)
            {
                if(!power)Control("power");Control("crane");Check(freight.Active,$"leg {mission+1}: deploy crane in parked bay");
                Control("magnet");Check(!freight.Attached,"magnet cannot pick up a distant crate");
                if(mission==0)
                {
                    freight.Step(1,0,10);Check(Mathf.Abs(freight.Carriage-FreightRig.TravelLimit)<.001f,"crane stops inside right rail end");
                    freight.Step(-1,0,20);Check(Mathf.Abs(freight.Carriage+FreightRig.TravelLimit)<.001f,"crane stops inside left rail end");
                    Check(CraneTo(4,2.5f),"align free magnet above source for contact check");freight.Step(0,-1,5);
                    Check(freight.MovementBlocked && freight.Height>.66f+.48f,"free magnet cannot descend through the crate lid");
                    Check(CraneTo(4,2.5f),"free magnet can lift away after contact");
                }
                float handleStart=elapsed;
                Check(CraneTo(4,.66f+FreightRig.AttachOffset),"position hook above source cargo");Control("magnet");Check(freight.Attached,"magnet attaches at the cargo contact point");
                Control("crane");Check(freight.Active,"cannot fold crane with suspended cargo");
                if(mission==0)
                {
                    Check(CraneTo(4,2.65f),"raise cargo before sweep collision check");
                    var blocker=GameObject.CreatePrimitive(PrimitiveType.Cube);blocker.name="Temporary cargo collision test";blocker.layer=9;
                    blocker.transform.position=vehicle.TransformPoint(new Vector3(2.4f,2.2f,2.3f));blocker.transform.localScale=new Vector3(.15f,2,.9f);
                    Physics.SyncTransforms();Simulate(2,0,0,-1,0);
                    Check(freight.Carriage>3.01f && freight.MovementBlocked,"suspended cargo stops at a solid obstacle instead of passing through it");
                    Destroy(blocker);yield return null;
                }
                if(mission==0)yield return Screenshot(root,"campaign-crane.png");
                Check(CraneTo(0,FreightRig.Deck.y+FreightRig.AttachOffset),"raise, transfer and lower cargo onto deck");Control("magnet");
                Check(freight.State==FreightRig.Location.Deck,"cargo is physically placed on deck");
                if(mission==0)
                {
                    seat.RightTracked=true;input.RightTriggerPressed=false;
                    seat.RightHand.position=vehicle.TransformPoint(new Vector3(.08f,.99f,.285f));seat.RightHand.rotation=vehicle.rotation;
                    controls.Tick(input,true);Check(!freight.Clamped,"incidental hand contact cannot toggle cargo clamps");
                    input.RightTriggerPressed=true;controls.Tick(input,true);Check(freight.Clamped,"deliberate trigger press closes cargo clamps");
                    input.RightTriggerPressed=false;seat.RightTracked=false;controls.Tick(input,true);Control("clamp");
                }
                Control("park");Check(park,"unsecured cargo blocks departure");Control("clamp");Control("crane");Control("park");
                Check(CanDrive,$"leg {mission+1}: secured cargo and folded crane permit travel");
                Control("clamp");Check(freight.Clamped,"clamps cannot open while travelling / crane is folded");
                handlingSeconds+=elapsed-handleStart;
                if(mission==0){yield return Screenshot(root,"campaign-cockpit.png");Check(!boardRoot.activeSelf,"dispatch card clears the driving view after fade-out");}
                if(mission==0 && System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--cab-photos")>=0)
                    yield return PhotographCabin(root);
                float legStart=elapsed;int steps=0,photoIndex=0;
                if(mission==1){
                    Check(freight.Cargo.Find("RelayBattery(Clone)")!=null,"relay mission loads the specific 180 kg battery model");
                    Check(!AlaskaWorld.SitePowered(2),"relay equipment remains unpowered before battery delivery");
                }
                while(motor.Position.y<DestinationZ-.3f && elapsed-legStart<1200 && phase==Phase.Active)
                {
                    float cruise=Mathf.Lerp(.22f,.84f,Mathf.Clamp01((DestinationZ-motor.Position.y-2)/16));
                    if(motor.Position.y>1380 && motor.Position.y<1490)cruise=Mathf.Min(cruise,.5f);
                    if(mission==2 && (FinalRoad.Ice(motor.Position)>.1f || motor.Position.y>2510 && motor.Position.y<2800))cruise=Mathf.Min(cruise,.67f);
                    var command=RouteCheck.Pilot(motor,cruise);
                    Simulate(.05f,command.x,command.y);steps++;
                    if(relayPhotos && mission==1 && steps%6==0)UpdatePresentation(.30f);
                    if(relayPhotos && mission==1 && photoIndex<RelayViews.Length && motor.Position.y>=RelayViews[photoIndex]){
                        UpdatePose();UpdatePresentation(.05f);yield return null;
                        CaptureCamera(view,root,$"drive-{RelayViews[photoIndex++]:0000}");
                    }
                    if(winterPhotos && mission==2 && steps%5==0){UpdatePose();UpdatePresentation(.25f);}
                    if(winterPhotos && mission==2 && photoIndex<WeatherViews.Length && motor.Position.y>=WeatherViews[photoIndex]){
                        UpdatePose();yield return null;CaptureCamera(view,root,$"drive-{WeatherViews[photoIndex++]:0000}","weather-review");
                    }
                    if(winterPhotos && mission==2 && motor.Position.y>=2933 && motor.Position.y<2946 && steps%3==0){
                        UpdatePose();UpdatePresentation(0);CaptureCamera(view,root,$"gust-{steps:00000}","weather-motion");
                    }
                    if(motor.CollisionSpeed>.15f)
                    {Check(false,$"route collision at z={motor.Position.y:F1}, x={motor.Position.x:F1}: {motor.CollisionName}");failedDrive=true;break;}
                    if(!VehicleMotor.FootprintSupported(motor.Position,motor.Heading) || recoveries>0)
                    {Check(false,$"unexpected recovery at z={motor.Position.y:F1}");failedDrive=true;break;}
                    if(steps%200==0){UpdatePose();yield return null;}
                }
                float driven=elapsed-legStart;drivingSeconds+=driven;
                Check(At(DestinationZ) && phase==Phase.Active,$"leg {mission+1}: reached destination, drive {driven:F1}s, cargo {integrity:F1}%");
                if(failedDrive || phase!=Phase.Active || !At(DestinationZ))break;
                Control("park");for(int i=0;i<30;i++)Simulate(.05f,0,0);
                Check(freight.Clamped,"arrival does not automatically release cargo clamps");
                Control("crane");Check(freight.Active,"deploy crane at the actual destination");
                Control("clamp");handleStart=elapsed;
                Check(CraneTo(0,FreightRig.Deck.y+FreightRig.AttachOffset),"align magnet with deck cargo");Control("magnet");Check(freight.Attached,"lift cargo for unloading");
                Check(CraneTo(-4,.66f+FreightRig.AttachOffset),"move cargo to the left receiving rack");
                Simulate(1,0,0,0,-1);
                Check(vehicle.InverseTransformPoint(freight.Cargo.position).y-.375f>=.283f,"receiving pallet physically prevents downward penetration");
                Control("magnet");Check(phase==Phase.Active && freight.State==FreightRig.Location.Delivered,"delivery waits for manual crane stowing");
                if(relayPhotos && mission==1)PhotographRelay(root,false);
                Control("crane");
                if(mission==1){
                    Check(GameObject.Find("Restored red beacon")!=null,"relay mast beacon energized on cargo acceptance");
                    if(relayPhotos)PhotographRelay(root,true);
                }
                handlingSeconds+=elapsed-handleStart;
                Check(phase==(mission==2?Phase.Won:Phase.Debrief),$"leg {mission+1}: delivery acknowledged after unloading");
                Check(AlaskaWorld.SitePowered(mission+1),$"leg {mission+1}: destination has visible power after delivery");
                yield return Screenshot(root,mission==2?"campaign-ending.png":$"campaign-delivery-{mission+1}.png");
                if(mission<2)Interact();
            }
            Check(phase==Phase.Won,"all three freight missions reach the ending");
            testReport.AppendLine($"TIMING: driving={drivingSeconds:F1}s; handling={handlingSeconds:F1}s; simulated shift={elapsed:F1}s ({elapsed/60:F2} min). No reading / learning time included.");
            if(phase==Phase.Won)
            {
                while(changingSeat)yield return null;
                Check(ending!=null && ending.Room.gameObject.activeSelf && seat.Origin.parent==ending.SeatMount,"finish moves the calibrated seated rig into the station");
                float windTime=squall.WeatherTime;float stoppedAt=finalClock;
                yield return new WaitForSeconds(.45f);
                Check(squall.WeatherTime>windTime+.2f && stoppedAt==finalClock,"weather keeps advancing in the room while delivery time is final");
                CaptureCamera(view,root,"seated-finish","station-review");
                var roomCamera=new GameObject("Room details inspection").AddComponent<Camera>();roomCamera.CopyFrom(view);roomCamera.enabled=false;
                roomCamera.transform.position=ending.Room.TransformPoint(new Vector3(.10f,1.30f,-.41f));
                roomCamera.transform.LookAt(ending.Room.TransformPoint(new Vector3(-.06f,.94f,.29f)),ending.Room.up);roomCamera.fieldOfView=49;
                CaptureCamera(roomCamera,root,"tea-and-preserves","station-review");
                roomCamera.transform.position=ending.Room.TransformPoint(new Vector3(-.12f,1.63f,1.02f));
                roomCamera.transform.LookAt(ending.Room.TransformPoint(new Vector3(1.05f,1.61f,1.55f)),ending.Room.up);
                roomCamera.fieldOfView=53;
                CaptureCamera(roomCamera,root,"record-by-window","station-review");
                roomCamera.transform.position=ending.Room.TransformPoint(new Vector3(.26f,1.47f,.54f));
                roomCamera.transform.LookAt(ending.Room.TransformPoint(new Vector3(-.66f,1.22f,-1.69f)),ending.Room.up);
                roomCamera.fieldOfView=76;
                CaptureCamera(roomCamera,root,"chair-and-shelves","station-review");
                roomCamera.transform.position=view.transform.position;
                roomCamera.transform.LookAt(ending.Room.TransformPoint(new Vector3(-.97f,1.08f,-1.92f)),ending.Room.up);
                roomCamera.fieldOfView=77;
                CaptureCamera(roomCamera,root,"door-from-chair","station-review");
                roomCamera.transform.position=ending.Room.TransformPoint(new Vector3(-.97f,1.07f,.65f));
                roomCamera.transform.LookAt(ending.Room.TransformPoint(new Vector3(-.97f,1.07f,-1.92f)),ending.Room.up);
                roomCamera.fieldOfView=53;
                CaptureCamera(roomCamera,root,"door-front","station-review");
                roomCamera.transform.position=ending.Room.TransformPoint(new Vector3(.20f,1.29f,-1.27f));
                roomCamera.transform.LookAt(ending.Room.TransformPoint(new Vector3(-.73f,1.04f,-1.92f)),ending.Room.up);
                roomCamera.fieldOfView=55;
                CaptureCamera(roomCamera,root,"door-latch-and-reveal","station-review");Destroy(roomCamera.gameObject);
                Interact();while(changingSeat)yield return null;
                Check(phase==Phase.Menu && mainMenu.activeSelf && seat.Origin.parent==vehicle && !ending.Room.gameObject.activeSelf,"finale returns to main menu and restores cockpit space");
                CaptureCamera(view,root,"main-menu","station-review");Interact();
                Check(phase==Phase.Briefing && leg==0 && score==0,"new shift resets completed campaign");Interact();
                leg=1;score=87;ResetLeg();phase=Phase.Active;integrity=0;Simulate(.05f,0,0);Check(phase==Phase.Lost,"destroyed cargo fails the current mission");
                Interact();Check(leg==1 && score==87 && integrity==100 && At(SourceZ),"retry preserves earlier deliveries and restarts only this mission");
                float before=elapsed;phase=Phase.Paused;Simulate(10,1,1);Check(elapsed==before && motor.Speed==0,"pause freezes mission and movement");
                phase=Phase.Active;leg=2;ResetLeg();finalClock=0;Simulate(.05f,0,0);Check(phase==Phase.Lost,"final delivery deadline fails cleanly");
            }
            yield return ReviewShots(root);
            yield return ModelReviewShots(root);
            testReport.AppendLine("RESULT="+(testOK?"PASS":"FAIL"));File.WriteAllText(Path.Combine(root,"campaign-check.txt"),testReport.ToString());
            Debug.Log("CAMPAIGN RESULT "+testOK);yield return new WaitForSeconds(.5f);Application.Quit(testOK?0:1);
        }
        IEnumerator Screenshot(string root,string file)
        {
            UpdatePose();UpdatePresentation(0);yield return new WaitForSeconds(.4f);yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(root,file));yield return new WaitForEndOfFrame();yield return null;
        }
        IEnumerator ReviewShots(string root)
        {
            phase=Phase.Paused;reviewCapture=true;hud.HideAll();view.enabled=false;vehicle.gameObject.SetActive(false);
            var camera=new GameObject("Campaign review camera").AddComponent<Camera>();camera.fieldOfView=68;camera.farClipPlane=650;
            float[] sites={0,110,330,565,620,880,1150,1395,1452,1550,1760,2030,2300,2490,2630,2805,2980,3240};
            RenderSettings.fogDensity=.0038f;
            foreach(float z in sites)
            {
                camera.transform.position=AlaskaWorld.Point(z-27,30)+Vector3.up*19;camera.transform.LookAt(AlaskaWorld.Point(z)+Vector3.up*1);
                yield return null;yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(root,$"review-{z:0000}-outside.png"));yield return new WaitForEndOfFrame();yield return null;
            }
            camera.enabled=false;vehicle.gameObject.SetActive(true);view.enabled=true;leg=0;ResetLeg();power=true;UpdatePresentation(0);RenderSettings.fogDensity=.008f;
            freight.Cargo.SetParent(vehicle,false);freight.Cargo.localPosition=FreightRig.Deck;
            foreach(float z in new[]{72f,95,305,450,532,565,610,675,795,850,1115,1388,1500,1740,1960,2270,2460,2590,2940,3180})
            {
                Warp(z);motor.Position=RouteCheck.Path(z);UpdatePose();hud.HideAll();radio.text="";
                yield return null;yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(root,$"review-{z:0000}-driver.png"));yield return new WaitForEndOfFrame();yield return null;
            }
            Warp(2750);motor.Position=RouteCheck.Path(2750);UpdatePose();RenderSettings.fog=false;
            yield return null;yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(root,"weather-clear.png"));yield return new WaitForEndOfFrame();yield return null;
            RenderSettings.fog=true;RenderSettings.fogDensity=.008f;
            yield return null;yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(root,"weather-snow-haze.png"));yield return new WaitForEndOfFrame();yield return null;
            Debug.Log($"FOG REVIEW enabled={RenderSettings.fog}, density={RenderSettings.fogDensity}, exp2Keyword={Shader.IsKeywordEnabled("FOG_EXP2")}");
            view.enabled=false;camera.enabled=true;leg=0;ResetLeg();Warp(0);power=true;UpdatePresentation(0);hud.HideAll();radio.text="";
            yield return ArtShot(camera,root,"art-depot",new Vector3(17,8,-18),new Vector3(-3,1,3),60);
            yield return ArtShot(camera,root,"art-cargo-support",vehicle.TransformPoint(new Vector3(5.9f,1.15f,-.3f)),vehicle.TransformPoint(new Vector3(4,.6f,2.3f)),48);
            yield return ArtShot(camera,root,"art-cockpit-close",vehicle.TransformPoint(new Vector3(0,1.72f,-.5f)),vehicle.TransformPoint(new Vector3(0,1.15f,.7f)),85);
            yield return ArtShot(camera,root,"art-cabin-side",vehicle.TransformPoint(new Vector3(-3.7f,2,-2)),vehicle.TransformPoint(new Vector3(0,1.1f,.9f)),65);
            freight.Toggle(true,true);
            yield return ArtShot(camera,root,"art-crane",new Vector3(7,4,8),new Vector3(0,1.8f,2.6f),65);
            var sign=GameObject.Find("Sign / КОРДОН →").transform;
            yield return ArtShot(camera,root,"art-sign-front",sign.TransformPoint(new Vector3(1.1f,.2f,-4)),sign.position,48);
            yield return ArtShot(camera,root,"art-sign-back",sign.TransformPoint(new Vector3(-1.8f,.1f,3)),sign.position,48);
            freight.Toggle(true,true);Warp(92);power=true;UpdatePresentation(0);hud.HideAll();
            yield return ArtShot(camera,root,"art-night-driving",vehicle.TransformPoint(SeatedRig.EyeAnchor),AlaskaWorld.Point(125)+Vector3.up*1.3f,80);
            yield return CabinDetailShots(camera,root);
            vehicle.gameObject.SetActive(false);
            yield return ArtShot(camera,root,"art-first-bend",AlaskaWorld.Point(96,-7)+Vector3.up*1.75f,AlaskaWorld.Point(125)+Vector3.up*1.4f,70);
            yield return DaylightRouteShots(camera,root);
            Destroy(camera.gameObject);reviewCapture=false;
        }
        IEnumerator ArtShot(Camera camera,string root,string name,Vector3 position,Vector3 target,float fov)
        {
            camera.transform.position=position;camera.transform.LookAt(target);camera.fieldOfView=fov;
            yield return null;yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(root,name+".png"));yield return new WaitForEndOfFrame();yield return null;
        }
    }
}
