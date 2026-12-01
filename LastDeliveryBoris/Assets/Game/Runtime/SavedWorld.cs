using System.Collections.Generic;
using UnityEngine;

namespace Boris
{
    [ExecuteAlways] public sealed class SavedWorld : MonoBehaviour
    {
        public Material snow,road,pine,wood,metal,orange,ink,lamp;
        public List<AlaskaWorld.TreeSite> trees=new();
        public List<Rect> clearings=new(),buildings=new();
        public List<AlaskaWorld.GroundContact> contacts=new();
        public GameObject[] powered=new GameObject[4];
        void OnEnable(){if(!Application.isPlaying && snow!=null)Bind();}
        public void Bind()=>AlaskaWorld.Restore(this);
    }
    public static partial class AlaskaWorld
    {
        public static Transform Scenery=>scenery;
        public static void Capture(SavedWorld w)
        {
            w.snow=snow;w.road=road;w.pine=pine;w.wood=wood;w.metal=metal;w.orange=orange;w.ink=ink;w.lamp=lamp;
            w.trees=new(Trees);w.clearings=new(Clearings);w.buildings=new(buildings);w.contacts=new(GroundContacts);
            foreach(var entry in PoweredSites)w.powered[entry.Key]=entry.Value;
        }
        public static void Restore(SavedWorld w)
        {
            scenery=w.transform;snow=w.snow;road=w.road;pine=w.pine;wood=w.wood;metal=w.metal;orange=w.orange;ink=w.ink;lamp=w.lamp;
            Trees.Clear();Trees.AddRange(w.trees);Clearings.Clear();Clearings.AddRange(w.clearings);buildings.Clear();buildings.AddRange(w.buildings);
            GroundContacts.Clear();GroundContacts.AddRange(w.contacts);PoweredSites.Clear();
            for(int i=0;i<w.powered.Length;i++)if(w.powered[i]!=null)PoweredSites[i]=w.powered[i];
            // Bind also runs during scene activation, before every child's OnEnable has run.
            // Check authored enable state and hierarchy directly, rather than activation callbacks.
            Solids.Clear();foreach(var shape in w.GetComponentsInChildren<WorldObstacle>(true))if(shape.enabled && shape.gameObject.activeInHierarchy)Solids.Add(new Solid{name=shape.name,area=shape.Footprint});
            Reindex();
            foreach(var tm in w.GetComponentsInChildren<TextMesh>(true))BindTextMaterial(tm);
        }
        static void Reindex()
        {
            collisionRows.Clear();
            foreach(var solid in Solids)
                for(int row=Mathf.FloorToInt(solid.area.yMin/32);row<=Mathf.FloorToInt(solid.area.yMax/32);row++)
                {if(!collisionRows.TryGetValue(row,out var list)){list=new List<Solid>();collisionRows[row]=list;}list.Add(solid);}
            indexedCount=Solids.Count;
        }
        static void BindTextMaterial(TextMesh tm)
        {
            if(textMaterial==null)
            {
                worldFont=Resources.Load<Font>("Fonts/Signage")??Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");textMaterial=new Material(Shader.Find("Boris/WorldText"));
                Font.textureRebuilt+=font=>{if(font==worldFont && textMaterial!=null)textMaterial.mainTexture=font.material.mainTexture;};
            }
            tm.font=worldFont;tm.fontStyle=FontStyle.Normal;textMaterial.mainTexture=worldFont.material.mainTexture;tm.GetComponent<MeshRenderer>().sharedMaterial=textMaterial;
        }
    }
}
