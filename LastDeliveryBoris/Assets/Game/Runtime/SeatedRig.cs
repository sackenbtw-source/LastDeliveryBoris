using UnityEngine;
using UnityEngine.XR;

namespace Boris
{
    [DefaultExecutionOrder(-200)]
    public sealed class SeatedRig : MonoBehaviour
    {
        public static readonly Vector3 EyeAnchor=new Vector3(0,1.72f,-.5f);
        public Transform Origin,LeftHand,RightHand;
        public Camera View;
        public bool LeftTracked,RightTracked,Calibrated;
        public bool Active=>XRSettings.isDeviceActive;
        public int CalibrationCount {get;private set;}
        bool hadTracking;
        SkinnedMeshRenderer leftGlove, rightGlove;
        public void Configure(Transform vehicle,Camera camera)
        {
            View=camera;Origin=new GameObject("Calibrated seated space").transform;Origin.SetParent(vehicle,false);
            Origin.localPosition=EyeAnchor;View.transform.SetParent(Origin,false);
            LeftHand=Hand("Left",out leftGlove);RightHand=Hand("Right",out rightGlove);
        }
        Transform Hand(string side,out SkinnedMeshRenderer skin)
        {
            var hand=new GameObject(side+" controller").transform;
            hand.SetParent(Origin,false);
            var glove=Instantiate(Resources.Load<GameObject>("Art/Gloves/"+side),hand,false);
            glove.transform.localPosition=new Vector3(side=="Left"?-.013f:.013f,.018f,-.013f);
            skin=glove.GetComponent<SkinnedMeshRenderer>();
            hand.gameObject.SetActive(false);return hand;
        }
        public static void Correction(Vector3 headPosition,Quaternion headRotation,out Vector3 position,out Quaternion rotation)
        {
            rotation=Quaternion.Euler(0,-headRotation.eulerAngles.y,0);position=EyeAnchor-rotation*headPosition;
        }
        bool Head(out Vector3 position,out Quaternion rotation)
        {
            var head=InputDevices.GetDeviceAtXRNode(XRNode.Head);rotation=Quaternion.identity;position=Vector3.zero;
            if(!Active || !head.isValid)return false;
            if(head.TryGetFeatureValue(CommonUsages.isTracked,out bool tracked) && !tracked)return false;
            return head.TryGetFeatureValue(CommonUsages.devicePosition,out position) && head.TryGetFeatureValue(CommonUsages.deviceRotation,out rotation);
        }
        public bool Calibrate()
        {
            if(!Head(out var position,out var rotation))return false;
            Correction(position,rotation,out var offset,out var yaw);Origin.localPosition=offset;Origin.localRotation=yaw;
            Calibrated=true;CalibrationCount++;Debug.Log($"SEAT CALIBRATED rawHeight={position.y:F3}; count={CalibrationCount}");ApplyPose();return true;
        }
        void OnEnable(){Application.onBeforeRender+=ApplyPose;}
        void OnDisable(){Application.onBeforeRender-=ApplyPose;}
        void Update(){ApplyPose();}
        void ApplyPose()
        {
            if(Origin==null)return;
            if(Head(out var p,out var q))
            {
                if(!hadTracking)
                {
                    Correction(p,q,out var offset,out var yaw);Origin.localPosition=offset;Origin.localRotation=yaw;
                    Calibrated=true;CalibrationCount++;Debug.Log($"SEAT AUTO rawHeight={p.y:F3}");
                }
                hadTracking=true;View.transform.localPosition=p;View.transform.localRotation=q;
            }
            else if(!Active)
            {
                hadTracking=false;Origin.localPosition=EyeAnchor;Origin.localRotation=Quaternion.identity;View.transform.localPosition=Vector3.zero;
            }
            LeftTracked=UpdateHand(XRNode.LeftHand,LeftHand,leftGlove);RightTracked=UpdateHand(XRNode.RightHand,RightHand,rightGlove);
        }
        static float Pressure(InputDevice device,InputFeatureUsage<float> analog,InputFeatureUsage<bool> button)
        {
            if(device.TryGetFeatureValue(analog,out float pressure))return Mathf.Clamp01(pressure);
            return device.TryGetFeatureValue(button,out bool pressed) && pressed?1:0;
        }
        internal static void PoseGlove(SkinnedMeshRenderer skin,float grip,float trigger)
        {
            skin.SetBlendShapeWeight(0,grip*100);
            skin.SetBlendShapeWeight(1,trigger*100);
        }
        bool UpdateHand(XRNode node,Transform hand,SkinnedMeshRenderer skin)
        {
            var device=InputDevices.GetDeviceAtXRNode(node);bool valid=Active && device.isValid;
            if(device.TryGetFeatureValue(CommonUsages.isTracked,out bool tracked))valid&=tracked;
            valid &= device.TryGetFeatureValue(CommonUsages.devicePosition,out Vector3 position);
            valid &= device.TryGetFeatureValue(CommonUsages.deviceRotation,out Quaternion rotation);
            hand.gameObject.SetActive(valid);
            if(valid)
            {
                hand.localPosition=position;hand.localRotation=rotation;
                PoseGlove(skin,Pressure(device,CommonUsages.grip,CommonUsages.gripButton),
                    Pressure(device,CommonUsages.trigger,CommonUsages.triggerButton));
            }
            return valid;
        }
    }
}
