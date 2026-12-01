using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Boris
{
    public sealed partial class DeliveryGame
    {
        StationEnding ending;
        ShiftMenu ledger;
        GameObject mainMenu;
        Image viewCurtain;
        bool changingSeat,endingPreview;
        void CreateScreens()
        {
            ledger=new ShiftMenu(vehicle,sound,()=>{
                foley.SetEffects(sound.EffectsGain);
                clickSound.Play();
            });
            mainMenu=ledger.Root;
            mainMenu.SetActive(false);
            // A stereo world-space curtain covers both eyes while the seated origin changes.
            var layer=CabinUI.Canvas("Seat change fade",view.transform,new Vector3(0,0,.12f),1.7f,64,64);
            layer.GetComponent<Canvas>().sortingOrder=32000;
            viewCurtain=CabinUI.Rect("Fade",layer,0,0,64,64).gameObject.AddComponent<Image>();viewCurtain.raycastTarget=false;
            viewCurtain.gameObject.SetActive(false);
        }
        void RunMenuCommand(ShiftMenu.Command command)
        {
            if(command==ShiftMenu.Command.Start){
                sound.Save();mainMenu.SetActive(false);phase=Phase.Briefing;
            }else if(command==ShiftMenu.Command.Quit){
                sound.Save();Application.Quit();
            }
        }
        IEnumerator SwitchSeats(Action atBlack)
        {
            changingSeat=true;viewCurtain.gameObject.SetActive(true);
            for(float t=0;t<1;t+=Time.unscaledDeltaTime/.21f){viewCurtain.color=new Color(0,0,0,t);yield return null;}
            viewCurtain.color=Color.black;atBlack();yield return null;
            for(float t=1;t>0;t-=Time.unscaledDeltaTime/.35f){viewCurtain.color=new Color(0,0,0,t);yield return null;}
            viewCurtain.gameObject.SetActive(false);changingSeat=false;
        }
        void EndShift()
        {
            StartCoroutine(SwitchSeats(()=>{
                ending??=new StationEnding();
                ending.Enter(seat,endingPreview?0:3-firstLeg,score,Clock(elapsed));
                squall.SetRoom(ending.Room);input.SetLook(11);
            }));
        }
        void ReturnToMenu()
        {
            StartCoroutine(SwitchSeats(()=>{
                squall.SetRoom(null);ending.Leave(seat,vehicle);input.ResetLook();
                endingPreview=false;firstLeg=leg=0;elapsed=score=0;recoveries=0;radioPlayed.Clear();dialogue.Clear();
                freight.ClearDelivered();AlaskaWorld.SetSitePowered(1,false);AlaskaWorld.SetSitePowered(2,false);
                ResetLeg();phase=Phase.Menu;ledger.Reset();mainMenu.SetActive(true);
            }));
        }
        IEnumerator CheckEndingPreview()
        {
            while(changingSeat)yield return null;
            bool seated=phase==Phase.Won && seat.Origin.parent==ending.SeatMount && At(DestinationZ);
            Interact();while(changingSeat)yield return null;
            bool valid=seated && phase==Phase.Menu && !endingPreview && seat.Origin.parent==vehicle;
            Debug.Log("ENDING PREVIEW "+(valid?"PASS":"FAIL"));Application.Quit(valid?0:1);
        }
    }
}
