using UnityEditor;
using UnityEngine;
namespace Boris.Editor
{
    public static class StationFinishArt
    {
        public static void Generate()
        {
            WorkGloveAuthoring.Generate();
            foreach(var pair in new[]{("CabGlass","Boris/CabGlass"),("TeaSteam","Boris/TeaSteam")}){
                string path="Assets/Resources/Art/"+pair.Item1+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!mat){mat=new Material(Shader.Find(pair.Item2));AssetDatabase.CreateAsset(mat,path);}
                if(pair.Item1=="CabGlass")mat.SetTexture("_Noise",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/WeatherRoute/Cloud density.asset"));
                EditorUtility.SetDirty(mat);
            }
            foreach(var pair in new[]{("Pine",new Color(.49f,.335f,.218f)),("Birch",new Color(.62f,.47f,.31f)),("Endgrain",new Color(.34f,.23f,.16f))}){
                string path="Assets/Resources/Art/Station"+pair.Item1+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!mat){mat=new Material(Shader.Find("Boris/StationTimber"));AssetDatabase.CreateAsset(mat,path);}
                mat.color=pair.Item2;mat.SetTexture("_Grain",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/WeatherRoute/Cloud density.asset"));EditorUtility.SetDirty(mat);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
