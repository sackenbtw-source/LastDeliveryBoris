using System;
using System.Collections;
using System.IO;
using System.Net;
using System.Net.Sockets;
using UnityEngine;

namespace Boris
{
    public sealed partial class DeliveryGame
    {
        // Opt-in HOME-only review, never entered by normal gameplay or campaign tests.
        IEnumerator HomeMotionReview()
        {
            var cfg=motion.config;var mode=motion.mode;
            motion.config=new MotionLink.Settings{ip="127.0.0.1",port=6065,maxAngle=5,degreesPerSecond=8};motion.mode=MotionLink.Mode.Vehicle;
            yield return null;
            Interact();Control("power");Control("crane");CraneTo(4,.66f+FreightRig.AttachOffset);Control("magnet");
            CraneTo(0,FreightRig.Deck.y+FreightRig.AttachOffset);Control("magnet");Control("clamp");Control("crane");Control("park");
            if(!CanDrive){Debug.LogError("HOME REVIEW: loading failed");Application.Quit(2);yield break;}
            foreach(bool friend in new[]{false,true})
            {
                motion.StopSending();motion.config.friendPlugin=friend;motion.StartSending();
                // Hold both axes in opposite quadrants, giving time for visual inspection.
                foreach(var angles in new[]{new Vector2(4,-3),new Vector2(-3,4)})
                {
                    Debug.Log($"HOME REVIEW codec={(friend?"friend-4.0.2":"university-archive")} target={angles}");
                    float until=Time.realtimeSinceStartup+12;
                    while(Time.realtimeSinceStartup<until){motion.SetMotion(angles.x,angles.y,Vector2.zero,true,.02f);yield return null;}
                    Debug.Log($"HOME REVIEW actual={motion.Output}; packets={motion.Packets}");
                }
                // Full vehicle -> slope/inertia mapping -> MotionLink -> official encoder -> emulator.
                Warp(225);float end=Time.realtimeSinceStartup+12;float nextLog=0;
                while(Time.realtimeSinceStartup<end)
                {
                    var drive=RouteCheck.Pilot(motor,.65f);Simulate(.05f,drive.x,drive.y);UpdatePose();UpdatePresentation(.05f);
                    if(Time.realtimeSinceStartup>=nextLog){nextLog=Time.realtimeSinceStartup+2;Debug.Log($"HOME DRIVE codec={friend} z={motor.Position.y:F1} speed={motor.Speed:F1} pitch={motion.Output.x:F2} roll={motion.Output.y:F2} packets={motion.Packets}");}
                    yield return new WaitForSecondsRealtime(.05f);
                }
            }
            for(int i=0;i<70;i++){motion.SetMotion(0,0,Vector2.zero,false,.02f);yield return null;}
            motion.StopSending();motion.config=cfg;motion.mode=mode;Debug.Log("HOME REVIEW COMPLETE");Application.Quit(0);
        }
        IEnumerator HomeVestReview()
        {
            float deadline=Time.realtimeSinceStartup+20;
            while(!haptics.Connected && Time.realtimeSinceStartup<deadline)yield return null;
            if(!haptics.Connected || !haptics.config.vest || Array.Exists(haptics.detected,present=>present))
            {
                Debug.LogError("VEST REVIEW requires Player connected, vest selected, and no paired device online");
                Application.Quit(2);yield break;
            }
            haptics.PreviewVest=true;
            Interact();
            // Repeat the actual actions so their short pulses can be observed on Player.
            for(int i=0;i<24;i++)
            {
                Control("power");UpdatePresentation(.02f);
                yield return new WaitForSecondsRealtime(.32f);
                Control("power");UpdatePresentation(.02f);
                yield return new WaitForSecondsRealtime(.18f);
            }
            Control("power");Control("crane");CraneTo(4,.66f+FreightRig.AttachOffset);Control("magnet");
            CraneTo(0,FreightRig.Deck.y+FreightRig.AttachOffset);Control("magnet");Control("clamp");Control("crane");Control("park");
            if(!CanDrive){Debug.LogError("VEST REVIEW could not depart");Application.Quit(2);yield break;}
            Warp(551);
            deadline=Time.realtimeSinceStartup+16;
            while(Time.realtimeSinceStartup<deadline)
            {
                if(motor.Position.y>583)Warp(551);
                var drive=RouteCheck.Pilot(motor,.85f);
                Simulate(.05f,drive.x,drive.y);UpdatePose();UpdatePresentation(.05f);
                yield return new WaitForSecondsRealtime(.05f);
            }
            var rock=AlaskaWorld.Solids.Find(s=>s.name=="валун у колеи");
            if(rock.area.width<=0){Debug.LogError("VEST REVIEW missing roadside rock");Application.Quit(2);yield break;}
            for(int i=0;i<20;i++)
            {
                motor.Reset(new Vector2(rock.area.center.x,rock.area.yMin-12),0);
                for(int j=0;j<120 && motor.CollisionSpeed<=1;j++)Simulate(.05f,1,1);
                if(motor.CollisionSpeed<=1 || motor.CollisionName!=rock.name){Debug.LogError("VEST REVIEW missed roadside rock");Application.Quit(2);yield break;}
                UpdatePose();UpdatePresentation(.05f);
                integrity=100;
                yield return new WaitForSecondsRealtime(.62f);
            }
            Warp(DestinationZ);Control("park");Control("crane");Control("clamp");
            CraneTo(0,FreightRig.Deck.y+FreightRig.AttachOffset);Control("magnet");
            CraneTo(-4,.66f+FreightRig.AttachOffset);Control("magnet");
            Debug.Log("VEST REVIEW ready to confirm delivery");
            yield return new WaitForSecondsRealtime(2);
            int beforeDelivery=haptics.Submitted;
            Control("crane");UpdatePresentation(.02f);
            bool delivered=phase==Phase.Debrief && haptics.LastEvent=="delivery" && haptics.Submitted>beforeDelivery;
            yield return new WaitForSecondsRealtime(1);
            Debug.Log($"VEST REVIEW COMPLETE delivery={delivered} submitted={haptics.Submitted} rejected={haptics.Rejected}");
            Application.Quit(delivered && haptics.Rejected==0?0:2);
        }
        IEnumerator HardwareSoftwareChecks()
        {
            Check(!string.IsNullOrEmpty(haptics.NativeVersion)&&haptics.NativeVersion!="не загружен","official bHaptics native library loads in this Windows build");
            Check(!haptics.Connected,"no bHaptics connection is invented without Player and credentials");
            Check(HapticsLink.MotorCount(8)==8&&HapticsLink.MotorCount(4)==3,"TactGlove and Tactosy Hand use different addresses and motor layouts");
            var pattern=HapticsLink.Pattern(8,2);Check(Array.TrueForAll(pattern,v=>v<=80&&v>=0),"haptic intensity bounded for all motors");
            haptics.OnFeedback("impact",.5f);Check(haptics.Submitted==0,"absent tactile hardware produces no claimed successful effects");
            var saved=motion.config;var savedMode=motion.mode;motion.mode=MotionLink.Mode.Vehicle;
            bool wasReview=reviewCapture;reviewCapture=true;
            byte[] reference=null;
            foreach(bool friend in new[]{false,true})
            {
                using var receiver=new UdpClient(new IPEndPoint(IPAddress.Loopback,0));
                motion.config=new MotionLink.Settings{ip="127.0.0.1",port=((IPEndPoint)receiver.Client.LocalEndPoint).Port,friendPlugin=friend,maxAngle=5,degreesPerSecond=8};
                motion.SetMotion(-3,4,Vector2.zero,true,2);motion.StartSending();
                float deadline=Time.realtimeSinceStartup+3;
                while(receiver.Available==0&&Time.realtimeSinceStartup<deadline)yield return null;
                byte[] data=null;if(receiver.Available>0){IPEndPoint from=null;data=receiver.Receive(ref from);}
                motion.StopSending();Check(data!=null&&data.Length==33,$"MotionLink to loopback UDP, codec={(friend?"friend 4.0.2":"university archive")}");
                if(!friend)reference=data;
                else Check(data!=null&&reference!=null&&Convert.ToBase64String(data)==Convert.ToBase64String(reference),"both unchanged university codecs produce identical complete UDP frames for the same angles");
            }
            motion.config=saved;motion.mode=savedMode;motion.SetMotion(0,0,Vector2.zero,false,2);reviewCapture=wasReview;
        }
        IEnumerator SignLightingCheck(string folder)
        {
            var ambientMode=RenderSettings.ambientMode;var ambient=RenderSettings.ambientLight;bool fog=RenderSettings.fog;
            var lights=FindObjectsByType<Light>(FindObjectsSortMode.None);var enabled=new bool[lights.Length];
            for(int i=0;i<lights.Length;i++){enabled[i]=lights[i].enabled;lights[i].enabled=false;}
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=Color.black;RenderSettings.fog=false;
            var sample=Instantiate(AlaskaWorld.Scenery.GetComponentInChildren<TextMesh>().gameObject);
            sample.name="Sign lighting test";sample.layer=30;sample.transform.SetParent(null);sample.transform.position=new Vector3(0,-500,0);sample.transform.rotation=Quaternion.identity;sample.transform.localScale=Vector3.one;
            var tm=sample.GetComponent<TextMesh>();tm.text="ЛЕСНОЙ КОРДОН";tm.anchor=TextAnchor.MiddleCenter;tm.alignment=TextAlignment.Center;tm.characterSize=.08f;
            var camera=new GameObject("Sign test camera").AddComponent<Camera>();camera.cullingMask=1<<30;camera.transform.position=sample.transform.position+Vector3.back*2;camera.transform.rotation=Quaternion.identity;
            camera.orthographic=true;camera.orthographicSize=.65f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
            var rt=new RenderTexture(768,256,24);camera.targetTexture=rt;
            var light=new GameObject("Sign test spotlight").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1;light.transform.rotation=Quaternion.identity;light.cullingMask=1<<30;light.enabled=false;
            float[] luminance=new float[2];
            for(int pass=0;pass<2;pass++)
            {
                light.enabled=pass==1;yield return null;camera.Render();RenderTexture.active=rt;
                var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();
                foreach(var pixel in tex.GetPixels())luminance[pass]+=pixel.grayscale;
                File.WriteAllBytes(Path.Combine(folder,pass==0?"sign-unlit.png":"sign-lit.png"),tex.EncodeToPNG());Destroy(tex);RenderTexture.active=null;
            }
            Check(luminance[1]>5&&luminance[0]<luminance[1]*.02f,"sign paint receives external light and becomes dark without it");
            Check(tm.font.name.Contains("Signage")||tm.font.name.Contains("Oswald"),"world signs use the bundled condensed Cyrillic sign font");
            camera.targetTexture=null;rt.Release();Destroy(rt);Destroy(camera.gameObject);Destroy(light.gameObject);Destroy(sample);
            for(int i=0;i<lights.Length;i++)if(lights[i]!=null)lights[i].enabled=enabled[i];
            RenderSettings.ambientMode=ambientMode;RenderSettings.ambientLight=ambient;RenderSettings.fog=fog;
        }
    }
}
