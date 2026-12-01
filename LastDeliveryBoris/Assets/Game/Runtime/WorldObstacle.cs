using UnityEngine;
namespace Boris
{
    public sealed class WorldObstacle : MonoBehaviour
    {
        public Vector3 localCenter,localSize=Vector3.one;
        public Rect Footprint
        {
            get
            {
                var min=new Vector2(float.PositiveInfinity,float.PositiveInfinity);var max=new Vector2(float.NegativeInfinity,float.NegativeInfinity);
                for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)
                {var p=transform.TransformPoint(localCenter+new Vector3(x*localSize.x*.5f,0,z*localSize.z*.5f));min=Vector2.Min(min,new Vector2(p.x,p.z));max=Vector2.Max(max,new Vector2(p.x,p.z));}
                return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
            }
        }
    }
}
