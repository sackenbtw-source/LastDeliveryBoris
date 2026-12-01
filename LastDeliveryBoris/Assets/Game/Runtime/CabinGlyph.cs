using UnityEngine;
using UnityEngine.UI;
namespace Boris
{
    [ExecuteAlways,RequireComponent(typeof(CanvasRenderer))] public sealed class CabinGlyph:MaskableGraphic
    {
        public string Glyph;
        void Line(VertexHelper vh,Vector2 a,Vector2 b,float width=5)
        {
            float scale=Mathf.Min(rectTransform.rect.width,rectTransform.rect.height)/100; a*=scale;b*=scale;
            Vector2 n=new Vector2(-(b-a).y,(b-a).x).normalized*width*scale*.5f;int k=vh.currentVertCount;
            foreach(var p in new[]{a-n,a+n,b+n,b-n})vh.AddVert(p,color,Vector2.zero);vh.AddTriangle(k,k+1,k+2);vh.AddTriangle(k,k+2,k+3);
        }
        void L(VertexHelper v,float x,float y,float a,float b)=>Line(v,new Vector2(x,y),new Vector2(a,b));
        void Arc(VertexHelper v,float start,float end,float radius=29)
        {for(int i=0;i<32;i++){float a=Mathf.Lerp(start,end,i/32f)*Mathf.Deg2Rad,b=Mathf.Lerp(start,end,(i+1)/32f)*Mathf.Deg2Rad;Line(v,new Vector2(Mathf.Sin(a),Mathf.Cos(a))*radius,new Vector2(Mathf.Sin(b),Mathf.Cos(b))*radius);}}
        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();switch(Glyph)
            {
                case "power":Arc(v,45,315);L(v,0,38,0,4);break;
                case "park":Arc(v,0,360);L(v,-9,-16,-9,17);L(v,-9,17,11,17);L(v,11,17,15,9);L(v,15,9,11,1);L(v,11,1,-9,1);L(v,-39,-20,-39,20);L(v,39,-20,39,20);break;
                case "crane":L(v,-31,-28,-16,-28);L(v,-23,-28,-23,20);L(v,-23,20,25,20);L(v,-23,8,11,20);L(v,25,20,25,-11);L(v,25,-11,17,-20);L(v,17,-20,9,-14);break;
                case "clamp":L(v,-27,-26,27,-26);L(v,-27,-26,-27,7);L(v,-27,7,27,7);L(v,27,7,27,-26);L(v,-15,7,-15,24);L(v,-15,24,15,24);L(v,15,24,15,7);L(v,0,-5,0,-15);break;
                case "magnet":L(v,-26,29,-26,-12);L(v,-26,-12,-14,-27);L(v,-14,-27,14,-27);L(v,14,-27,26,-12);L(v,26,-12,26,29);L(v,-26,16,-11,16);L(v,11,16,26,16);L(v,-11,29,-11,-7);L(v,-11,-7,11,-7);L(v,11,-7,11,29);break;
                case "seat":L(v,-34,18,-34,34);L(v,-34,34,-18,34);L(v,18,34,34,34);L(v,34,34,34,18);L(v,-34,-18,-34,-34);L(v,-34,-34,-18,-34);L(v,18,-34,34,-34);L(v,34,-34,34,-18);Arc(v,0,360,10);L(v,0,-20,0,20);L(v,-20,0,20,0);break;
                default:L(v,-23,-8,0,18);L(v,0,18,23,-8);L(v,0,18,0,-27);break;
            }
        }
    }
}
