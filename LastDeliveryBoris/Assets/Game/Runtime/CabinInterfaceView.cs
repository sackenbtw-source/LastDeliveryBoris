using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace Boris
{
    // Authored prefab data only. Runtime animation is confined to the two Motion children.
    public sealed class CabinInterfaceView : MonoBehaviour
    {
        [Header("Popup animation")][Range(1,12)] public float FadeSpeed=5;
        [Range(0,50)] public float SlidePixels=22;
        [Header("Runtime bindings — keep references")]
        public Text Speed,Unit,Route,Cargo,Status,Clock,Distance,Board,Hint;
        public Image CargoBar;
        public RectTransform BoardAnchor,HintAnchor,BoardMotion,HintMotion;
        public CanvasGroup BoardGroup,HintGroup;
        public List<CockpitControls.Button> Buttons=new();
        public CockpitControls.Lever Left,Right;
    }
}
