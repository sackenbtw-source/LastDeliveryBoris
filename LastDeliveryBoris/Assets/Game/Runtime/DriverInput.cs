using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using CommonUsages=UnityEngine.XR.CommonUsages;

namespace Boris
{
    [DefaultExecutionOrder(-100)]
    public sealed class DriverInput:MonoBehaviour
    {
        public float DriveLeft,DriveRight,CraneHorizontal,CraneVertical;
        public float Steer,Gas,Brake; // Telemetry display compatibility.
        public Vector2 Stick;
        public bool ActionPressed,PausePressed,CalibratePressed,BrakePressed,RecoverPressed,PowerPressed,ClampPressed,CranePressed;
        public bool LeftGrip,RightGrip,LeftTriggerPressed,RightTriggerPressed;
        public bool HeadsetActive=>XRSettings.isDeviceActive;
        public Camera view;
        public bool BackPressed;
        public Vector2 MenuStick {get;private set;}
        public bool RightTriggerHeld=>lastRT;
        bool lastAction,lastPause,lastCalibrate,lastBrake,lastLT,lastRT,lastBack;
        float yaw,pitch;
        public void SetLook(float angle){yaw=0;pitch=angle;if(!HeadsetActive)view.transform.localRotation=Quaternion.Euler(angle,0,0);}
        public void ResetLook()=>SetLook(0);
        void Update()
        {
            var k=Keyboard.current;
            float throttle=(k?.wKey.isPressed==true?1:0)-(k?.sKey.isPressed==true?1:0);
            float turn=(k?.dKey.isPressed==true?1:0)-(k?.aKey.isPressed==true?1:0);
            DriveLeft=Mathf.Clamp(throttle+turn*.7f,-1,1);DriveRight=Mathf.Clamp(throttle-turn*.7f,-1,1);
            CraneHorizontal=turn;CraneVertical=throttle;
            var left=InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);var right=InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            bool a=false,p=false,c=false,b=false,lt=false,rt=false,back=false;LeftGrip=RightGrip=false;
            MenuStick=Vector2.zero;
            if(HeadsetActive)
            {
                left.TryGetFeatureValue(CommonUsages.primary2DAxis,out Vector2 ls);right.TryGetFeatureValue(CommonUsages.primary2DAxis,out Vector2 rs);
                MenuStick=ls;
                DriveLeft=ls.y;DriveRight=rs.y;CraneHorizontal=ls.x;CraneVertical=rs.y;
                left.TryGetFeatureValue(CommonUsages.gripButton,out LeftGrip);right.TryGetFeatureValue(CommonUsages.gripButton,out RightGrip);
                left.TryGetFeatureValue(CommonUsages.triggerButton,out lt);right.TryGetFeatureValue(CommonUsages.triggerButton,out rt);
                right.TryGetFeatureValue(CommonUsages.primaryButton,out a);left.TryGetFeatureValue(CommonUsages.menuButton,out p);
                right.TryGetFeatureValue(CommonUsages.secondaryButton,out back);
                left.TryGetFeatureValue(CommonUsages.primaryButton,out c);left.TryGetFeatureValue(CommonUsages.secondaryButton,out b);
            }
            ActionPressed=(a&&!lastAction)||k?.enterKey.wasPressedThisFrame==true;
            BackPressed=back&&!lastBack;lastBack=back;
            PausePressed=(p&&!lastPause)||k?.escapeKey.wasPressedThisFrame==true;
            CalibratePressed=(c&&!lastCalibrate)||k?.cKey.wasPressedThisFrame==true;
            BrakePressed=(b&&!lastBrake)||k?.spaceKey.wasPressedThisFrame==true;
            LeftTriggerPressed=lt&&!lastLT;RightTriggerPressed=rt&&!lastRT;
            lastAction=a;lastPause=p;lastCalibrate=c;lastBrake=b;lastLT=lt;lastRT=rt;
            RecoverPressed=k?.rKey.wasPressedThisFrame==true;PowerPressed=k?.pKey.wasPressedThisFrame==true;
            ClampPressed=k?.fKey.wasPressedThisFrame==true;CranePressed=k?.gKey.wasPressedThisFrame==true;
            Steer=(DriveLeft-DriveRight)*.5f;Gas=Mathf.Max(0,(DriveLeft+DriveRight)*.5f);Brake=Mathf.Max(0,-(DriveLeft+DriveRight)*.5f);Stick=new Vector2(Steer,Gas-Brake);
            if(!HeadsetActive && view!=null && Mouse.current?.rightButton.isPressed==true)
            {
                Vector2 delta=Mouse.current.delta.ReadValue();yaw=Mathf.Clamp(yaw+delta.x*.1f,-155,155);pitch=Mathf.Clamp(pitch-delta.y*.1f,-55,55);
                view.transform.localRotation=Quaternion.Euler(pitch,yaw,0);
            }
        }
    }
}
