using System;
using System.Net;
using System.Net.Sockets;
using System.IO;
using Futurift;
using Futurift.DataSenders;
using Futurift.Options;
using UnityEngine;

namespace Boris.Editor
{
    public static class ProtocolCheck
    {
        public static void HomeEmulatorDemo()
        {
            // Explicit localhost-only test. Run only with the HOME_NO_SERIAL emulator.
            var controller=new FutuRiftController(new UdpPortSender(new UdpOptions{ip="127.0.0.1",port=6065}));
            try
            {
                controller.Pitch=5;controller.Roll=-4;controller.Start();
                Debug.Log("HOME DEMO: pitch 5 roll -4");System.Threading.Thread.Sleep(20000);
                controller.Pitch=-3;controller.Roll=4;
                Debug.Log("HOME DEMO: pitch -3 roll 4");System.Threading.Thread.Sleep(20000);
                controller.Pitch=0;controller.Roll=0;System.Threading.Thread.Sleep(500);
            }
            finally {controller.Stop();}
        }
        public static void Run()
        {
            using(var receiver=new UdpClient(new IPEndPoint(IPAddress.Loopback,0)))
            {
                receiver.Client.ReceiveTimeout=2000;
                int port=((IPEndPoint)receiver.Client.LocalEndPoint).Port;
                var sender=new UdpPortSender(new UdpOptions{ip="127.0.0.1",port=port});
                var controller=new FutuRiftController(sender,new FutuRiftOptions{interval=40});
                var cases=new[]{new Vector2(0,0),new Vector2(-5,3),new Vector2(4,-2),new Vector2(1.9999f,-1.9999f)};
                try
                {
                    foreach(var pair in cases)
                    {
                        controller.Pitch=pair.x;controller.Roll=pair.y;controller.Start();
                        IPEndPoint from=new IPEndPoint(IPAddress.Any,0);
                        var packet=receiver.Receive(ref from);controller.Stop();
                        if(packet.Length!=33||packet[0]!=255)throw new Exception("Unexpected university frame");
                        var payload=new System.Collections.Generic.List<byte>();int j=1;
                        for(;j<packet.Length;j++) {byte b=packet[j];if(b==254)break;if(b==253)b=(byte)(packet[++j]+253);payload.Add(b);}
                        var raw=payload.ToArray();if(raw.Length!=17)throw new Exception("Unexpected payload size "+raw.Length);
                        float pitch=BitConverter.ToSingle(raw,3),roll=BitConverter.ToSingle(raw,7);
                        if(Math.Abs(pitch-pair.x)>.0001||Math.Abs(roll-pair.y)>.0001)throw new Exception("Angle round trip failed");
                        ushort crc=58005;for(int i=0;i<15;i++){int a=((crc>>8)^raw[i])&255;int b=a^(a>>4);crc=(ushort)(((crc^(b<<4)^(b>>3))<<8)^((b^(b<<5))&255));}
                        if(crc!=BitConverter.ToUInt16(raw,15))throw new Exception("CRC mismatch");
                        Debug.Log($"PROTOCOL PASS pitch={pitch} roll={roll} frame={packet.Length} crc={crc}");
                    }
                }
                finally {controller.Stop();}
                File.WriteAllText("../protocol-check.txt","PASS: original university encoder -> localhost UDP -> decoded pitch/roll + CRC. Four cases, including escaped bytes.\nNot a physical platform test.\n");
            }
        }
    }
}
