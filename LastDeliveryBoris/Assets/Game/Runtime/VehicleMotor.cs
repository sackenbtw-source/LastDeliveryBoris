using UnityEngine;

namespace Boris
{
    // Differential tracks, including a true stationary pivot with opposing inputs.
    public sealed class VehicleMotor
    {
        public Vector2 Position;
        public float Heading,Speed,Steering,Acceleration,YawRate,LeftSpeed,RightSpeed,LoadFactor=1;
        public const float TopSpeed=9.75f,Radius=1.15f;
        public float CollisionSpeed {get;private set;}
        public string CollisionName {get;private set;}
        float yawVelocity;
        Vector2 iceVelocity;
        static readonly float[] Probes={-.65f,.7f,2f};
        public void Reset(Vector2 position,float heading){Position=position;Heading=heading;Stop();CollisionSpeed=0;CollisionName=null;}
        public void Stop(){Speed=LeftSpeed=RightSpeed=Steering=Acceleration=YawRate=yawVelocity=0;iceVelocity=Vector2.zero;}
        public void Step(float gas,float brake,float steer,bool handbrake,float dt)
        {
            float throttle=gas-brake;
            StepTracks(Mathf.Clamp(throttle+steer*.65f,-1,1),Mathf.Clamp(throttle-steer*.65f,-1,1),handbrake,dt);
        }
        public void StepTracks(float left,float right,bool brake,float dt)
        {
            CollisionSpeed=0;CollisionName=null;if(dt<=0)return;
            float beforeSpeed=Speed,beforeHeading=Heading;int n=Mathf.CeilToInt(dt/.02f);
            for(int i=0;i<n;i++)Tick(left,right,brake,dt/n);
            Acceleration=(Speed-beforeSpeed)/dt;YawRate=Mathf.DeltaAngle(beforeHeading,Heading)/dt;
        }
        void Tick(float left,float right,bool brake,float dt)
        {
            left=Mathf.Abs(left)<.08f?0:Mathf.Clamp(left,-1,1);right=Mathf.Abs(right)<.08f?0:Mathf.Clamp(right,-1,1);
            bool onRoad=AlaskaWorld.RoadDistance(Position)<=6.7f;
            float limit=(onRoad?TopSpeed:2.7f)*LoadFactor;
            float ice=FinalRoad.Ice(Position);
            float depth=FinalRoad.SnowDepth(Position);
            if(depth>0)limit*=Mathf.Lerp(1,.22f,Mathf.Clamp01(depth/.58f));
            if(Position.y>2475 && Position.y<2835 && AlaskaWorld.RoadDistance(Position)>5.5f)limit=Mathf.Min(limit,1.1f);
            bool pivot=left*right<0;
            if(onRoad && !pivot){
                if(left>0)left=ForwardLever(left);
                if(right>0)right=ForwardLever(right);
            }
            float l=brake?0:left*(left<0||pivot?3:limit),r=brake?0:right*(right<0||pivot?3:limit);
            float forward=Heading*Mathf.Deg2Rad;
            var facing=new Vector2(Mathf.Sin(forward),Mathf.Cos(forward));
            float grade=(AlaskaWorld.GroundY(Position.x+facing.x,Position.y+facing.y)-AlaskaWorld.GroundY(Position.x-facing.x,Position.y-facing.y))*.5f;
            // A loaded track drive has less acceleration / braking authority; grade changes its attainable speed.
            float gradeLoss=Mathf.Clamp(grade*1.6f,-.18f,.35f);
            if(l>0)l*=1-gradeLoss;if(r>0)r*=1-gradeLoss;
            if(l<0)l*=1+gradeLoss;if(r<0)r*=1+gradeLoss;
            float neutral=Mathf.Abs(left)+Mathf.Abs(right)<.01f?1.3f:2.3f;
            float response=(brake?8:neutral)*LoadFactor*Mathf.Lerp(1,brake?.19f:.54f,ice);
            LeftSpeed=Mathf.MoveTowards(LeftSpeed,l,response*dt);RightSpeed=Mathf.MoveTowards(RightSpeed,r,response*dt);
            Speed=(LeftSpeed+RightSpeed)*.5f;
            float maxYaw=Mathf.Lerp(42,27,Mathf.Abs(Speed)/TopSpeed);
            float wantedYaw=Mathf.Clamp((LeftSpeed-RightSpeed)/3*Mathf.Rad2Deg,-maxYaw,maxYaw);
            yawVelocity=Mathf.MoveTowards(yawVelocity,brake?0:wantedYaw,(brake?240:90)*dt);Steering=yawVelocity/42;
            float yaw=yawVelocity*dt,mid=(Heading+yaw*.5f)*Mathf.Deg2Rad;
            Vector2 velocity=new Vector2(Mathf.Sin(mid),Mathf.Cos(mid))*Speed;
            // Momentum carries the capsule toward the outside of an icy bend. A slow pivot still works.
            if(ice>0)iceVelocity=Vector2.MoveTowards(iceVelocity,velocity,Mathf.Lerp(24,1.3f,ice)*dt);
            else iceVelocity=velocity;
            Vector2 next=Position+iceVelocity*dt;
            if(ice>0)Speed=iceVelocity.magnitude*(Vector2.Dot(iceVelocity,facing)<0?-1:1);
            if(FootprintBlocked(next,Heading+yaw,out string obstacle))
            {
                CollisionSpeed=Mathf.Max(CollisionSpeed,Mathf.Max(Mathf.Abs(Speed),Mathf.Abs(yawVelocity)*.025f));
                CollisionName=obstacle;Stop();
            }
            else {Position=next;Heading=Mathf.Repeat(Heading+yaw+180,360)-180;}
        }
        static float ForwardLever(float axis)=>axis*Mathf.Lerp(2f/3f,1,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.4f,1,axis)));
        public static bool FootprintBlocked(Vector2 position,float heading,out string obstacle)
        {
            Vector2 forward=new Vector2(Mathf.Sin(heading*Mathf.Deg2Rad),Mathf.Cos(heading*Mathf.Deg2Rad));
            foreach(float offset in Probes)if(AlaskaWorld.Blocked(position+forward*offset,Radius,out obstacle))return true;
            obstacle=null;return false;
        }
        public static bool FootprintSupported(Vector2 position,float heading)
        {
            Vector2 forward=new Vector2(Mathf.Sin(heading*Mathf.Deg2Rad),Mathf.Cos(heading*Mathf.Deg2Rad));
            foreach(float offset in Probes)if(!AlaskaWorld.HasGround(position+forward*offset,Radius))return false;
            return true;
        }
    }
}
