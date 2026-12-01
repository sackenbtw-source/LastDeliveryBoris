using UnityEngine;

namespace Boris
{
    public sealed partial class DeliveryGame
    {
        GUIStyle heading,label,small,button;
        float mouseCraneX,mouseCraneY;
        bool hapticDiagnostics;
        Vector2 hapticScroll;
        float lastDiagnosticKey=-1;
        void ToggleDiagnostic(int kind)
        {
            // IMGUI and Input System can both see the same key; apply it only once.
            if(Time.unscaledTime-lastDiagnosticKey<.15f)return;lastDiagnosticKey=Time.unscaledTime;
            if(kind==1){diagnostic=!diagnostic;hapticDiagnostics=false;}
            else
            {
                hapticDiagnostics=!hapticDiagnostics;diagnostic=false;
                if(hapticDiagnostics&&phase==Phase.Active)TogglePause();
            }
        }
        string BoardText()
        {
            return phase switch
            {
                Phase.Briefing=>"БОРИС: ВАХТА НА ЧЕСТНОМ СЛОВЕ\nГусеничная капсула БОР-1\n\n"+dispatches[leg]+"\n\nX / C — настроить посадку сидя.\nA / Ввод — принять смену.",
                Phase.Paused=>"ПАУЗА\n\nX / C — заново настроить посадку.\nМеню / Esc / A — продолжить.",
                Phase.Debrief=>$"РЕЙС {leg+1}/3 ЗАКРЫТ • ГРУЗ {integrity:0}%\n\n"+(leg==0?"Петрович: генератор принял.\nСвет включился, насос снова работает.\n\nАккумулятор для связистов — справа.":"Связист: резервное питание восстановлено.\nРетранслятор снова в сети.\n\nПрипасы для метеостанции — справа.")+"\n\nA / Ввод — принять следующий груз.",
                Phase.Won=>"Игра пройдена\n\nA / Ввод — в главное меню.",
                Phase.Lost=>"РЕЙС НЕ ЗАВЕРШЁН\n\n"+(integrity<=0?"Груз повреждён и не подлежит приёмке.":"Диспетчер закрыл зимник из-за метели.")+"\n\nA / Ввод — повторить только этот рейс.\nПредыдущие доставки сохраняются.",
                _=>$"РЕЙС {leg+1}/3 • {CargoNames[leg]}\n\n"+Wrap(Objective(),48)+"\n\nСтики вверх / вниз — каждая гусеница.\nИли возьми рычаги боковыми кнопками.\nЗамки: наведи контроллер и нажми курок."
            };
        }
        void InitGUI()
        {
            if(label!=null)return;label=new GUIStyle(GUI.skin.label){font=CabinUI.Sans,fontSize=19,wordWrap=true};small=new GUIStyle(label){fontSize=15};
            heading=new GUIStyle(label){fontSize=28,fontStyle=FontStyle.Bold};button=new GUIStyle(GUI.skin.button){font=CabinUI.Sans,fontSize=17,wordWrap=true};
        }
        void Panel(Rect area){GUI.color=new Color(.025f,.07f,.09f,1);GUI.DrawTexture(area,Texture2D.whiteTexture);GUI.color=Color.white;}
        void OnGUI()
        {
            if(Event.current.type==EventType.KeyDown && (Event.current.keyCode==KeyCode.F1||Event.current.keyCode==KeyCode.F2))
            {ToggleDiagnostic(Event.current.keyCode==KeyCode.F1?1:2);Event.current.Use();}
            if(reviewCapture || (seat.Active && !diagnostic && !hapticDiagnostics))return;InitGUI();float scale=Mathf.Max(.65f,Screen.height/900f);GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float w=Screen.width/scale,h=Screen.height/scale;
            if(phase==Phase.Menu && !diagnostic && !hapticDiagnostics)return;
            if(phase==Phase.Won && !diagnostic && !hapticDiagnostics){
                if(!changingSeat && GUI.Button(new Rect((w-270)/2,h-55,270,39),"В главное меню",button))Interact();
                return;
            }
            Panel(new Rect(18,18,445,105));GUI.Label(new Rect(34,24,420,31),"БОР-1 / ВАХТА НА ЧЕСТНОМ СЛОВЕ",label);
            GUI.Label(new Rect(34,58,420,60),$"Рейс {leg+1}/3  •  {Mathf.Abs(motor.Speed)*3.6f:00} км/ч  •  груз {integrity:0}%\nC / X — посадка  •  Esc / Меню — пауза  •  F1 — связь",small);
            if(GUI.Button(new Rect(w-220,h-49,200,33),"FUTURIFT / F1",button))ToggleDiagnostic(1);
            if(phase!=Phase.Active)
            {
                if(GUI.Button(new Rect((w-390)/2,h-72,390,48),phase==Phase.Paused?"ПРОДОЛЖИТЬ":phase==Phase.Lost?"ПОВТОРИТЬ РЕЙС":"A / ВВОД — ПРИНЯТЬ",button))Interact();
                if(phase==Phase.Paused && GUI.Button(new Rect(18,140,280,36),"ЭВАКУАТОР [R] — 20 секунд",button))Recover();
            }
            else
            {
                bool fullPanel=park || freight.Active;
                if(fullPanel)
                {
                Panel(new Rect(18,h-210,w-36,142));
                GUI.Label(new Rect(34,h-203,w-68,52),Objective(),label);
                string[] ids={"power","park","crane","clamp","magnet","seat"};
                string[] captions={"ПИТАНИЕ [P]","ТОРМОЗ [Пробел]","КРАН [G]","ЗАМКИ [F]","МАГНИТ [Ввод]","ПОСАДКА [C]"};
                for(int i=0;i<ids.Length;i++)if(GUI.Button(new Rect(34+i*154,h-144,146,42),captions[i],button))Control(ids[i]);
                GUI.Label(new Rect(34,h-98,w-68,27),"Езда: W/S + A/D. В шлеме: два стика вверх/вниз, либо захват рычагов боковыми кнопками.",small);
                }
                else if(GUI.Button(new Rect(18,h-105,210,36),"ТОРМОЗ [Пробел / Y]",button))Control("park");
                mouseCraneX=mouseCraneY=0;
                if(freight.Active)
                {
                    Panel(new Rect(18,137,465,132));
                    GUI.Label(new Rect(34,142,435,44),$"КРАН   X {freight.Carriage:+0.0;-0.0;0.0}   H {freight.Height:0.0}\nA/D — каретка • W/S — высота",small);
                    if(GUI.RepeatButton(new Rect(34,195,95,48),"←",button))mouseCraneX=-1;
                    if(GUI.RepeatButton(new Rect(139,195,95,48),"→",button))mouseCraneX=1;
                    if(GUI.RepeatButton(new Rect(244,195,95,48),"ВВЕРХ",button))mouseCraneY=1;
                    if(GUI.RepeatButton(new Rect(349,195,95,48),"ВНИЗ",button))mouseCraneY=-1;
                }
                if(messageTime>0){Panel(new Rect(18,h-58,w-260,43));GUI.Label(new Rect(30,h-55,w-284,39),message.Replace('\n',' '),small);}
            }
            if(GUI.Button(new Rect(w-430,h-49,200,33),"bHAPTICS / F2",button))ToggleDiagnostic(2);
            if(diagnostic){hapticDiagnostics=false;Diagnostics(w);}
            if(hapticDiagnostics)HapticsDiagnostics(w,h);
        }
        void HapticsDiagnostics(float w,float h)
        {
            Panel(new Rect(w-550,18,530,h-85));
            GUILayout.BeginArea(new Rect(w-550,18,530,h-85),GUI.skin.box);
            hapticScroll=GUILayout.BeginScrollView(hapticScroll);
            GUILayout.Label("bHAPTICS / ОБОРУДОВАНИЕ",label);
            GUILayout.Label(haptics.Status+"\nSDK: "+haptics.NativeVersion+"\n"+haptics.Devices,small);
            GUILayout.Label("Идентификатор приложения",small);haptics.config.appId=GUILayout.TextField(haptics.config.appId);
            GUILayout.Label("Ключ приложения — сохраняется только на этом ПК",small);haptics.config.apiKey=GUILayout.PasswordField(haptics.config.apiKey,'•');
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("Сохранить / подключить",button))haptics.Connect();
            if(GUILayout.Button("Отключить",button)){haptics.config.enabled=false;haptics.Disconnect();haptics.Save();}
            GUILayout.EndHorizontal();
            haptics.config.vest=GUILayout.Toggle(haptics.config.vest,"Жилет (X16 / X40 / Pro)");
            haptics.PreviewVest=GUILayout.Toggle(haptics.PreviewVest,"Предпросмотр жилета в bHaptics Player без оборудования");
            haptics.config.arms=GUILayout.Toggle(haptics.config.arms,"Рукава / Tactosy for Arms");
            haptics.config.hands=GUILayout.Toggle(haptics.config.hands,"Кисти: Tactosy for Hands");
            haptics.config.gloves=GUILayout.Toggle(haptics.config.gloves,"Перчатки: TactGlove (отдельно от кистей)");
            haptics.config.feet=GUILayout.Toggle(haptics.config.feet,"Стопы: Tactosy for Feet");
            haptics.config.visor=GUILayout.Toggle(haptics.config.visor,"Накладка шлема: TactVisor");
            GUILayout.Label($"Интенсивность: {haptics.config.intensity:P0}",small);haptics.config.intensity=GUILayout.HorizontalSlider(haptics.config.intensity,.05f,.8f);
            if(GUILayout.Button("Сохранить устройства и интенсивность",button))haptics.Save();
            GUILayout.Label("Короткие тесты отдельных устройств:",small);
            for(int i=0;i<10;i++)
            {
                GUI.enabled=haptics.CanSend(i);
                string status=haptics.detected[i]?" • найдено":i==0 && haptics.PreviewVest?" • предпросмотр":" • нет связи";
                if(GUILayout.Button(HapticsLink.DeviceNames[i]+status,button))haptics.Test(i);
            }
            GUI.enabled=true;
            GUILayout.Label($"SDK принял: {haptics.Submitted} • отказ: {haptics.Rejected}\nСобытие: {haptics.LastEvent}\nПринятый вызов не подтверждает физическую вибрацию.\nF2 — закрыть. Данные приложения не включаются в сборку.",small);
            GUILayout.EndScrollView();GUILayout.EndArea();
        }
        void Diagnostics(float w)
        {
            Panel(new Rect(w-490,18,470,735));
            GUILayout.BeginArea(new Rect(w-490,18,470,735),GUI.skin.box);
            GUILayout.Label("FUTURIFT / КОНТРОЛЛЕРЫ / ПОСАДКА",label);
            GUILayout.Label(motion.Status,small);
            GUILayout.Label($"XR: {(seat.Active?"активен":"нет шлема")} • калибровок: {seat.CalibrationCount}\nРуки: левая {(seat.LeftTracked?"видна":"нет")} / правая {(seat.RightTracked?"видна":"нет")}\nГусеницы: левая {controls.Left:F2} / правая {controls.Right:F2}\nТангаж {motion.Output.x:F2}° / крен {motion.Output.y:F2}°\nПакеты: {motion.Packets}",small);
            GUI.enabled=!motion.Sending;
            GUILayout.Label("IP получателя",small);ip=GUILayout.TextField(ip);GUILayout.Label("UDP порт",small);port=GUILayout.TextField(port);
            motion.config.friendPlugin=GUILayout.Toggle(motion.config.friendPlugin,"Плагин 4.0.2 из примера друга (иначе архив вуза)");
            motion.config.invertPitch=GUILayout.Toggle(motion.config.invertPitch,"Инверсия тангажа");motion.config.invertRoll=GUILayout.Toggle(motion.config.invertRoll,"Инверсия крена");
            GUILayout.Label($"Ограничение команды: {motion.config.maxAngle:F1}°",small);motion.config.maxAngle=GUILayout.HorizontalSlider(motion.config.maxAngle,0,10);
            if(GUILayout.Button("Режим: "+(motion.mode==MotionLink.Mode.Vehicle?"от транспорта":"стик, как в примере"),button)){motion.mode=motion.mode==MotionLink.Mode.Vehicle?MotionLink.Mode.StickExample:MotionLink.Mode.Vehicle;motion.ResetTarget();}
            if(GUILayout.Button("Включить UDP",button))if(int.TryParse(port,out int p)&&p>0&&p<65536){motion.config.ip=ip;motion.config.port=p;motion.Save();motion.StartSending();}
            GUI.enabled=true;if(GUILayout.Button("Отключить UDP",button))motion.StopSending();
            if(GUILayout.Button("Настроить посадку сидя",button))Control("seat");
            GUILayout.Label("Тестовый старт с выбранного рейса:",small);GUILayout.BeginHorizontal();
            for(int i=0;i<3;i++)if(GUILayout.Button((i+1).ToString(),button)){leg=i;score=elapsed=0;recoveries=0;ResetLeg();phase=Phase.Active;diagnostic=false;}
            GUILayout.EndHorizontal();
            GUILayout.Label("Оригинальный кодировщик вуза. Отправка UDP не подтверждает приём.\nОтключение UDP не является аппаратным стопом: реакцию на потерю пакетов задаёт эмулятор.\nПри потере фокуса отправка отключается.",small);
            GUILayout.EndArea();
        }
    }
}
