using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using Futurift;
using Futurift.DataSenders;
using Futurift.Options;
using UnityEngine;

namespace Boris
{
    // The university FutuRiftController remains unchanged and owns packet encoding.
    // This sender adds lifecycle/error reporting, not another wire protocol.
    public sealed class MotionLink : MonoBehaviour
    {
        [Serializable] public class Settings
        {
            public string ip = "127.0.0.1";
            public int port = 6065;
            public float maxAngle = 5f;
            public float degreesPerSecond = 8f;
            public bool invertPitch, invertRoll;
            public bool friendPlugin;
        }
        public Settings config = new Settings();
        public enum Mode { Vehicle, StickExample }
        public Mode mode;
        public Vector2 Requested { get; private set; }
        public Vector2 Output { get; private set; }
        public bool Sending => sender != null;
        public int Packets => sender?.Count ?? 0;
        public string Status => sender == null ? "UDP выключен" : sender.Error != null ? "Ошибка UDP: " + sender.Error : "UDP отправляется • получение НЕ подтверждено";
        public string ConfigPath => Path.Combine(Application.persistentDataPath, "motion-settings.json");
        FutuRiftController controller;
        FutuRIFT.FutuRIFTController friendController;
        GuardedSender sender;
        Vector2 stickTarget;
        public void Awake()
        {
            try { if (File.Exists(ConfigPath)) config = JsonUtility.FromJson<Settings>(File.ReadAllText(ConfigPath)) ?? new Settings(); }
            catch (Exception e) { Debug.LogWarning("Motion settings: " + e.Message); }
            config.maxAngle = Mathf.Clamp(config.maxAngle, 0, 10);
            config.degreesPerSecond = Mathf.Clamp(config.degreesPerSecond, 1, 15);
        }
        public void Save()
        {
            try { File.WriteAllText(ConfigPath, JsonUtility.ToJson(config, true)); }
            catch (Exception e) { Debug.LogWarning(e.Message); }
        }
        public void SetMotion(float pitch, float roll, Vector2 stick, bool active, float dt)
        {
            if (mode == Mode.StickExample && active)
            {
                stickTarget += new Vector2(stick.y, -stick.x) * (30f * dt);
                stickTarget.x = Mathf.Clamp(stickTarget.x, -config.maxAngle, config.maxAngle);
                stickTarget.y = Mathf.Clamp(stickTarget.y, -config.maxAngle, config.maxAngle);
            }
            Requested = !active ? Vector2.zero : mode == Mode.Vehicle ? new Vector2(pitch, roll) : stickTarget;
            Vector2 target = new Vector2(Mathf.Clamp(Requested.x, -config.maxAngle, config.maxAngle), Mathf.Clamp(Requested.y, -config.maxAngle, config.maxAngle));
            if (config.invertPitch) target.x = -target.x;
            if (config.invertRoll) target.y = -target.y;
            Output = Vector2.MoveTowards(Output, target, config.degreesPerSecond * dt);
            if (controller != null) { controller.Pitch = Output.x; controller.Roll = Output.y; }
            if(friendController!=null){friendController.Pitch=Output.x;friendController.Roll=Output.y;}
        }
        public void StartSending()
        {
            if (Sending) return;
            try
            {
                sender = new GuardedSender(config.ip, config.port);
                if(config.friendPlugin)
                {
                    sender.Start();friendController=new FutuRIFT.FutuRIFTController(sender);
                    friendController.Pitch=Output.x;friendController.Roll=Output.y;friendController.Start();
                }
                else
                {
                    controller = new FutuRiftController(sender, new FutuRiftOptions { interval = 100 });
                    controller.Pitch = Output.x; controller.Roll = Output.y;controller.Start();
                }
                Debug.Log($"MOTION START {config.ip}:{config.port}; university protocol; limits {config.maxAngle}");
            }
            catch (Exception e) { StopSending(); Debug.LogError("Motion start: " + e.Message); }
        }
        public void StopSending()
        {
            controller?.Stop(); controller = null;
            friendController?.Stop();friendController=null;
            sender?.Stop(); sender = null;
            Debug.Log("MOTION STOP. Receiver timeout behaviour is controlled by the emulator, not this game.");
        }
        public void ResetTarget() { stickTarget = Vector2.zero; }
        void OnApplicationFocus(bool focused) { if (!focused && !Array.Exists(Environment.GetCommandLineArgs(),s=>s=="--home-emulator-review")) StopSending(); }
        void OnApplicationPause(bool paused) { if (paused) StopSending(); }
        void OnDisable() { StopSending(); }
        sealed class GuardedSender : IDataSender, FutuRIFT.ISender
        {
            readonly object gate = new object();
            UdpClient client;
            readonly IPEndPoint endpoint;
            public bool IsConnected { get; private set; }
            public string Error { get; private set; }
            public int Count;
            public GuardedSender(string ip, int port) { endpoint = new IPEndPoint(IPAddress.Parse(ip), port); }
            public void Start() { lock (gate) { client = new UdpClient(); IsConnected = true; } }
            public void Stop() { lock (gate) { IsConnected = false; client?.Dispose(); client = null; } }
            public void Connect()=>Start();
            public void Disconnect()=>Stop();
            public void Send(byte[] data)=>SendData(data);
            public void SendData(byte[] data)
            {
                lock (gate)
                {
                    if (!IsConnected) return;
                    try { client.Send(data, data.Length, endpoint); Interlocked.Increment(ref Count); }
                    catch (Exception e) { Error = e.Message; }
                }
            }
        }
    }
}
