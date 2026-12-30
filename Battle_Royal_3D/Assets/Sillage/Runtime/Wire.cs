using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Collections.Generic;
using UnityEngine;

namespace Sillage
{
    internal enum Message : byte { Hello,Welcome,Error,Room,Ready,Ping,Pong,Begin,World,Input,Return,Quit }

    // One reliable ordered connection per participant. Length-prefixed packets are
    // decoded on the Unity thread, including when a read splits an input in two.
    internal static class Wire
    {
        public const int Version=2002, Limit=262144;
        public static byte[] Frame(Message kind,Action<BinaryWriter> payload=null)
        {
            using var stream=new MemoryStream();
            using var w=new BinaryWriter(stream,Encoding.UTF8,true);
            w.Write(0);w.Write((byte)kind);payload?.Invoke(w);
            if(stream.Length>Limit+4) throw new InvalidDataException();
            stream.Position=0;w.Write((int)stream.Length-4);return stream.ToArray();
        }
        public static void Put(BinaryWriter w,Vector3 p) { w.Write(p.x);w.Write(p.y);w.Write(p.z); }
        public static Vector3 Point(BinaryReader r)=>new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        public static bool Local(IPAddress ip)
        {
            if(ip==null || ip.AddressFamily!=AddressFamily.InterNetwork)return false;
            var a=ip.GetAddressBytes();
            return a[0]==10 || a[0]==127 || a[0]==172 && a[1]>=16 && a[1]<32 ||
                   a[0]==192 && a[1]==168 || a[0]==169 && a[1]==254;
        }
        public static bool Address(string value,out IPAddress ip)
        {
            ip=null;
            string[] parts=value.Trim().Split('.');
            if(parts.Length!=4)return false;
            var bytes=new byte[4];
            for(int i=0;i<4;i++)
                if(parts[i].Length>3 || !byte.TryParse(parts[i],out bytes[i]))return false;
            ip=new IPAddress(bytes);
            return Local(ip) && bytes[3]!=255;
        }
        public static string Clean(string value,int length)
        {
            var s=new StringBuilder();
            foreach(char c in value) {
                if(char.IsLetterOrDigit(c) || " -_.".IndexOf(c)>=0) s.Append(c);
                if(s.Length>=length) break;
            }
            return s.ToString().Trim();
        }
    }

    internal sealed class Peer : IDisposable
    {
        public readonly TcpClient socket;
        public int key=-1;
        public float seen, lastInput, second;
        public int received;
        readonly byte[] buffer=new byte[Wire.Limit+4];
        int used;
        readonly Queue<byte[]> queue=new();
        IAsyncResult pending;
        public Peer(TcpClient client) { socket=client; socket.NoDelay=true;seen=Time.realtimeSinceStartup; }

        void Flush()
        {
            var s=socket.GetStream();
            if(pending!=null) {
                if(!pending.IsCompleted) return;
                s.EndWrite(pending);pending=null;
            }
            if(queue.Count==0)return;
            var data=queue.Dequeue();
            pending=s.BeginWrite(data,0,data.Length,null,null);
        }
        public void Send(byte[] packet,bool replaceable=false)
        {
            try {
                Flush();
                if(replaceable && queue.Count>0) return;
                if(queue.Count>=64) { Dispose();return; }
                queue.Enqueue(packet);Flush();
            } catch(Exception) { Dispose(); }
        }
        public void Read(bool host,Action<Peer,Message,BinaryReader> handler)
        {
            Flush();
            if(Time.realtimeSinceStartup-seen>12) throw new TimeoutException();
            var connection=socket.Client;
            for(int pass=0;pass<8;pass++) {
                if(connection.Available==0) {
                    if(connection.Poll(0,SelectMode.SelectRead) && connection.Available==0)throw new EndOfStreamException();
                    break;
                }
                int read=connection.Receive(buffer,used,Math.Min(connection.Available,buffer.Length-used),SocketFlags.None);
                if(read<=0)throw new EndOfStreamException();
                used+=read;
                int offset=0;
                while(used-offset>=4) {
                    int n=BitConverter.ToInt32(buffer,offset);
                    if(n<1 || n>(host?512:Wire.Limit))throw new InvalidDataException();
                    if(used-offset<n+4)break;
                    seen=Time.realtimeSinceStartup;
                    if(seen-second>=1){received=0;second=seen;}
                    if(++received>300)throw new InvalidDataException();
                    using var r=new BinaryReader(new MemoryStream(buffer,offset+4,n,false));
                    handler(this,(Message)r.ReadByte(),r);
                    offset+=4+n;
                    if(!socket.Connected)return;
                }
                if(offset>0) {used-=offset;Buffer.BlockCopy(buffer,offset,buffer,0,used);}
            }
        }
        // Une fermeture ne doit pas abandonner l’avertissement dans BeginWrite.
        // Les états non envoyés sont caducs. Ne jamais bloquer sur un pair absent.
        public void Finish(byte[] last)
        {
            try {
                var stream=socket.GetStream();
                if(pending!=null) {
                    if(!pending.IsCompleted && !pending.AsyncWaitHandle.WaitOne(120))return;
                    stream.EndWrite(pending);
                    pending=null;
                }
                socket.SendTimeout=120;
                stream.Write(last,0,last.Length);
                socket.Client.Shutdown(SocketShutdown.Send);
            } catch(Exception e) when (e is IOException || e is SocketException ||
                e is InvalidOperationException || e is ObjectDisposedException) { }
            finally {Dispose();}
        }
        public void Dispose()=>socket.Close();
    }
}
