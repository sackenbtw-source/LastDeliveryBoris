using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Boris.Editor
{
    public static class VehicleCheck
    {
        static void Require(bool condition,string detail){if(!condition)throw new Exception("VEHICLE CHECK FAILED: "+detail);Debug.Log("VEHICLE PASS: "+detail);}
        public static void Run()
        {
            var previous=new List<AlaskaWorld.Solid>(AlaskaWorld.Solids);AlaskaWorld.Solids.Clear();
            try
            {
                var motor=new VehicleMotor();motor.Reset(Vector2.zero,0);
                for(int i=0;i<250;i++)motor.StepTracks(1,1,false,.02f);
                Require(Mathf.Abs(motor.Position.x)<.00001f && Mathf.Abs(motor.Heading)<.00001f && motor.Position.y>10,"equal tracks drive straight");
                for(int i=0;i<150;i++)motor.StepTracks(1,1,true,.02f);
                Require(motor.Speed==0 && motor.LeftSpeed==0 && motor.RightSpeed==0,"parking brake overrides both tracks");
                motor.Reset(Vector2.zero,0);for(int i=0;i<100;i++)motor.StepTracks(-1,-1,false,.02f);
                Require(motor.Speed< -1 && motor.Position.y< -1,"both tracks reverse");
                var light=new VehicleMotor();var loaded=new VehicleMotor{LoadFactor=.82f};
                light.Reset(Vector2.zero,0);loaded.Reset(Vector2.zero,0);
                for(int i=0;i<75;i++){light.StepTracks(1,1,false,.02f);loaded.StepTracks(1,1,false,.02f);}
                Require(loaded.Speed<light.Speed-.3f,"180 kg payload reduces acceleration");
                light.Reset(Vector2.zero,0);loaded.Reset(Vector2.zero,0);
                light.LeftSpeed=light.RightSpeed=loaded.LeftSpeed=loaded.RightSpeed=4.5f;
                for(int i=0;i<100;i++){light.StepTracks(0,0,true,.02f);loaded.StepTracks(0,0,true,.02f);}
                Require(loaded.Position.y>light.Position.y+.15f,"loaded braking distance is longer from the same speed");
                motor.Reset(Vector2.zero,0);float maxAngle=0;
                for(int i=0;i<250;i++){motor.StepTracks(1,-1,false,.02f);maxAngle=Mathf.Max(maxAngle,Mathf.Abs(motor.Heading));}
                Require(motor.Position.sqrMagnitude<.00001f && maxAngle>160,"opposing tracks pivot in place through 180 degrees");
                motor.Reset(Vector2.zero,0);AlaskaWorld.Solids.Add(new AlaskaWorld.Solid{name="test wall",area=new Rect(-3,12,6,2)});
                float impact=0;for(int i=0;i<50;i++){motor.StepTracks(1,1,false,.2f);impact=Mathf.Max(impact,motor.CollisionSpeed);}
                Require(motor.Position.y<9 && impact>0,"substeps block collisions at a large frame interval");
                float contact=motor.Position.y;for(int i=0;i<100;i++)motor.StepTracks(-1,-1,false,.02f);
                Require(motor.Position.y<contact-1,"reverse escapes an obstacle");
                foreach(Vector3 raw in new[]{new Vector3(0,1.15f,0),new Vector3(2,1.8f,-3),new Vector3(-1,.7f,2)})
                {
                    SeatedRig.Correction(raw,Quaternion.Euler(12,110,-4),out Vector3 offset,out Quaternion rotation);
                    Require(Vector3.Distance(offset+rotation*raw,SeatedRig.EyeAnchor)<.00001f,"seated calibration removes tracked physical height and offset");
                    Require(Mathf.Abs((offset+rotation*(raw+Vector3.up*.1f)).y-SeatedRig.EyeAnchor.y-.1f)<.00001f,"calibration preserves natural leaning");
                }
                File.WriteAllText("../vehicle-check.txt","PASS: equal tracks; parking brake; reverse; stationary pivot; collision; reverse escape; seated calibration at 3 heights; preserved leaning.\n");
            }
            finally{AlaskaWorld.Solids.Clear();AlaskaWorld.Solids.AddRange(previous);}
        }
    }
}
