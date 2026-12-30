#if UNITY_INCLUDE_TESTS
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using NUnit.Framework;

namespace Sillage.Tests
{
    public sealed class WireTests
    {
        [Test]
        public void AdresseLocaleAccepteLesPlagesPriveesEtRefuseLaDiffusion()
        {
            foreach (string value in new[] { "127.0.0.1", "10.0.0.5", "172.16.0.1", "172.31.254.1",
                "169.254.9.4", "192.168.1.24" })
            {
                Assert.IsTrue(Wire.Address(" " + value + " ", out var address), value);
                Assert.AreEqual(value, address.ToString());
            }
            foreach (string value in new[] { "172.15.0.1", "172.32.0.1", "192.168.1.255", "8.8.8.8",
                "127.1", "192.168.9.256", "hôte", "::1", "10.1.a.1", "" })
                Assert.IsFalse(Wire.Address(value, out _), value);
        }

        [Test]
        public void PseudoConserveLesAccentsEtRespecteLaLongueur()
        {
            Assert.AreEqual("Éloïse -42_", Wire.Clean("  Élo\nïse |-42_!  ", 24));
            Assert.AreEqual("Écume du Levant.", Wire.Clean("Écume du Levant.123", 16));
            Assert.IsEmpty(Wire.Clean(" <>|\t\n", 16));
        }

        // Une seule connexion locale par essai, sans écoute sur le réseau physique.
        static void BoucleLocale(Action<TcpClient, Peer> test)
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            try
            {
                listener.Start(1);
                int port = ((IPEndPoint)listener.LocalEndpoint).Port;
                using var client = new TcpClient(AddressFamily.InterNetwork)
                    { NoDelay = true, ReceiveTimeout = 2000, SendTimeout = 2000 };
                Assert.IsTrue(client.ConnectAsync(IPAddress.Loopback, port).Wait(2000), "Connexion locale");
                Assert.IsTrue(listener.Server.Poll(2000000, SelectMode.SelectRead), "Acceptation locale");
                using var peer = new Peer(listener.AcceptTcpClient());
                peer.socket.SendTimeout = 2000;
                test(client, peer);
            }
            finally { listener.Stop(); }
        }

        [Test]
        public void UneTrameScindeePuisDeuxTramesGroupeesArriventUneSeuleFoisDansLOrdre()
        {
            BoucleLocale((client, peer) =>
            {
                byte[] hello = Wire.Frame(Message.Hello, w => w.Write("Île du Levant"));
                byte[] ready = Wire.Frame(Message.Ready, w => w.Write(true));
                byte[] quit = Wire.Frame(Message.Quit);
                var delivered = new List<Message>();
                void Receive(Peer sender, Message kind, BinaryReader payload)
                {
                    delivered.Add(kind);
                    if (kind == Message.Hello) Assert.AreEqual("Île du Levant", payload.ReadString());
                    if (kind == Message.Ready) Assert.IsTrue(payload.ReadBoolean());
                    Assert.AreEqual(payload.BaseStream.Length, payload.BaseStream.Position);
                }
                void Transfer(byte[] bytes)
                {
                    client.GetStream().Write(bytes, 0, bytes.Length);
                    Assert.IsTrue(SpinWait.SpinUntil(() => peer.socket.Available >= bytes.Length, 2000));
                    peer.Read(true, Receive);
                }
                Transfer(hello.Take(2).ToArray());
                Assert.IsEmpty(delivered);
                Transfer(hello.Skip(2).Take(hello.Length - 3).ToArray());
                Assert.IsEmpty(delivered);
                Transfer(hello.Skip(hello.Length - 1).Concat(ready).Concat(quit).ToArray());
                peer.Read(true, Receive);
                CollectionAssert.AreEqual(new[] { Message.Hello, Message.Ready, Message.Quit }, delivered);
            });
        }

        [Test]
        public void HoteRefuseUneCommandeTropGrandeSansAttendreSonContenu()
        {
            BoucleLocale((client, peer) =>
            {
                byte[] header = BitConverter.GetBytes(513);
                client.GetStream().Write(header, 0, header.Length);
                Assert.IsTrue(SpinWait.SpinUntil(() => peer.socket.Available >= header.Length, 2000));
                Assert.Throws<InvalidDataException>(() =>
                    peer.Read(true, (sender, kind, payload) => Assert.Fail("Commande invalide délivrée")));
            });
        }

        [Test]
        public void FermetureDuSalonTransmetLavertissementAvantLaFinDuFlux()
        {
            BoucleLocale((client, peer) =>
            {
                byte[] quit = Wire.Frame(Message.Quit);
                peer.Finish(quit);
                using var reader = new BinaryReader(client.GetStream());
                CollectionAssert.AreEqual(quit, reader.ReadBytes(quit.Length));
                Assert.AreEqual(-1, reader.BaseStream.ReadByte());
            });
        }
    }
}
#endif
