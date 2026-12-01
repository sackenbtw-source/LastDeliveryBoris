using UnityEngine;

namespace Boris
{
    public sealed partial class DeliveryGame
    {
        void CheckShiftLedger(string root)
        {
            int originalMusic=sound.Music,originalEffects=sound.Effects;
            var music=System.Array.Find(GetComponents<AudioSource>(),s=>s.clip && s.clip.name=="NightShift");
            Check(music && music.isPlaying && music.loop && music.clip.length>40,"original stereo score loaded and playing in menu");
            Canvas.ForceUpdateCanvases();CaptureCamera(view,root,"journal","menu-review");
            ledger.Navigate(Vector2Int.down);Interact();
            Check(phase==Phase.Menu && ledger.InSettings,"settings open without starting the vehicle");
            ledger.Pointer(new Vector2(59,29),true,true,true);
            ledger.Pointer(new Vector2(59,29),false,false,false);
            UpdatePresentation(.05f);
            Check(sound.Music==0 && music && music.volume==0 && sound.Effects==originalEffects,"music fader mutes only the score");
            ledger.Navigate(Vector2Int.right);
            Check(sound.Music==5,"horizontal menu navigation adjusts level in five percent steps");
            ledger.Pointer(new Vector2(415,29),true,true,true);
            ledger.Pointer(new Vector2(415,29),false,false,false);
            ledger.Pointer(new Vector2(59,-78),true,true,true);
            ledger.Pointer(new Vector2(59,-78),false,false,false);
            UpdatePresentation(.05f);
            Check(sound.Music==100 && music && music.volume>0 && engine.volume==0 && clickSound.volume==0,"effects mute leaves music audible and mutes diesel and console");
            ledger.Pointer(new Vector2(290,29),true,true,true);ledger.Pointer(Vector2.zero,false,false,false);
            ledger.Pointer(new Vector2(326,-78),true,true,true);ledger.Pointer(Vector2.zero,false,false,false);
            Canvas.ForceUpdateCanvases();CaptureCamera(view,root,"sound-settings","menu-review");
            ledger.Back();
            Check(!ledger.InSettings && PlayerPrefs.GetInt("Boris.QA.Audio.Music")==65 && PlayerPrefs.GetInt("Boris.QA.Audio.Effects")==75,"back returns to journal and saves both chosen levels");
            void Aim(float x,float y,bool press,bool held){
                Vector3 target=mainMenu.transform.TransformPoint(new Vector3(x,y,0));
                Vector3 origin=view.transform.position+view.transform.right*.18f;
                ledger.HandPointer(new Ray(origin,target-origin),press,held);
            }
            Aim(392,254,true,true);Aim(59,29,true,true);Aim(415,29,false,true);Aim(415,29,false,false);
            Check(ledger.InSettings && sound.Music==100,"controller ray opens the sound bookmark and drags the same fader to maximum");
            Aim(281,254,true,true);
            Check(!ledger.InSettings && phase==Phase.Menu,"shift bookmark returns to menu without starting a shift");
            sound.SetLevel(true,originalMusic);sound.SetLevel(false,originalEffects);sound.Save();
            ledger.Reset();
        }
    }
}
