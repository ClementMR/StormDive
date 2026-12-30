using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Sillage
{
    public enum Cause : byte { Unknown, Shot, Frag, Fall, Impulse, Storm, Sea, Disconnect }

    // Les indices correspondent à la liste immuable de la manche. Aucune
    // référence au projectile, au dernier opposant ou à son arme actuelle.
    public sealed class DeathRecord
    {
        public int victim, killer, weapon, place;
        public float time, distance, dealt, received, bearing;
        public bool head;
        public Cause cause;
        internal float shownAt;
    }

    public sealed partial class SillageGame
    {
        struct Hit
        {
            public int attacker, victim;
            public float amount, time;
        }

        struct Stats
        {
            public float damage, longest;
            public byte hits, fractures, direction;
            public int target, breaker;
            public bool head;
        }

        const int Capacity = 32;
        readonly Stats[] scores = new Stats[Capacity];
        readonly DeathRecord[] outcomes = new DeathRecord[Capacity];
        readonly List<DeathRecord> history = new();
        readonly Queue<Hit> recent = new();
        int lastDeathFrame = -1;
        float sessionDamage;
        int sessionKills;
        Pilot sessionPilot;
        AudioClip fracture;
        AudioSource cuePlayer;
        public bool reducedMotion;

        public DeathRecord DeathOf(Pilot p) => p ? outcomes[p.index] : null;
        public int Placement(Pilot p) => DeathOf(p)?.place ?? 1;
        public float DamageDealt(Pilot p) => scores[p.index].damage;
        public float BestShot(Pilot p) => scores[p.index].longest;

        public void ResetSessionStats()
        {
            sessionDamage = sessionKills = 0;
            sessionPilot = null;
        }

        void ResetDeaths()
        {
            if (sessionPilot && Online)
            {
                sessionKills += sessionPilot.kills;
                sessionDamage += DamageDealt(sessionPilot);
            }
            sessionPilot = null;
            recent.Clear();
            history.Clear();
            Array.Clear(outcomes, 0, outcomes.Length);
            Array.Clear(scores, 0, scores.Length);
            lastDeathFrame = -1;
            waitingForRoom = skipDeath = false;
            observer = null;
            if (attenuated) AudioListener.volume = savedVolume;
            attenuated = false;
        }

        void Fracture(Pilot victim, int by)
        {
            if (!human || !lens || (victim != human && human.index != by)) return;
            if (!fracture)
            {
                // Trois éclats de verre très courts sur un bruit amorti.
                const int hz = 24000;
                var samples = new float[7440];
                var random = new System.Random(87);
                for (int i = 0; i < samples.Length; i++)
                {
                    float t = (float)i / hz;
                    float tone = Mathf.Sin(15200*t) + .75f*Mathf.Sin(21630*t) + .4f*Mathf.Sin(33060*t);
                    samples[i] = .25f*tone*Mathf.Exp(-16*t) +
                        .36f*((float)random.NextDouble()*2-1)*Mathf.Exp(-22*t);
                }
                fracture = Keep(AudioClip.Create("Éclat du bouclier", samples.Length, 1, hz, false));
                fracture.SetData(samples, 0);
                cuePlayer = lens.gameObject.AddComponent<AudioSource>();
                cuePlayer.playOnAwake = false;
                cuePlayer.ignoreListenerPause = true;
            }
            cuePlayer.PlayOneShot(fracture);
        }

        internal void RecordImpact(Pilot victim, Pilot source, float damage, bool broke, Cause cause,
            int weapon, bool head, Vector3 origin, float descent)
        {
            int id = victim.index;
            int by = source ? source.index : -1;
            if (outcomes[id] != null) return;
            bool opponent = source && source != victim;
            float metres = cause == Cause.Shot ? Vector3.Distance(victim.pos, source.pos) : descent;
            float bearing = Mathf.Repeat(Mathf.Atan2(origin.x - victim.pos.x, origin.z - victim.pos.z)
                * Mathf.Rad2Deg, 360);
            while (recent.Count > 0 && (recent.Peek().time < elapsed - 10 || recent.Count >= 4096))
                recent.Dequeue();

            if (opponent)
            {
                ref Stats s = ref scores[by];
                s.damage += damage;
                if (cause == Cause.Shot) s.longest = Mathf.Max(s.longest, metres);
                s.hits++;
                s.target = id;
                s.head = head;
                s.direction = (byte)(bearing * (256f/360));
                recent.Enqueue(new Hit { attacker = by, victim = id, time = elapsed, amount = damage });
                if (source == human && cause != Cause.Shot) Confirm(false);
            }
            if (broke)
            {
                scores[id].fractures++;
                scores[id].breaker = by;
                Fracture(victim, by);
            }
            if (victim.alive) return;
            var death = new DeathRecord
            {
                victim = id, killer = by, cause = cause, time = elapsed, head = head,
                weapon = weapon, distance = metres, bearing = bearing,
                place = lastDeathFrame == Time.frameCount && history.Count > 0
                    ? history[history.Count - 1].place : Mathf.Max(2, survivors)
            };
            lastDeathFrame = Time.frameCount;
            if (opponent)
            {
                foreach (var hit in recent)
                {
                    if (hit.attacker == id && hit.victim == by) death.dealt += hit.amount;
                    if (hit.attacker == by && hit.victim == id) death.received += hit.amount;
                }
            }
            AcceptDeath(death);
        }

        void AcceptDeath(DeathRecord death)
        {
            if (outcomes[death.victim] != null) return;
            death.shownAt = Time.unscaledTime;
            outcomes[death.victim] = death;
            history.Add(death);
            var victim = roster[death.victim];
            victim.hp = victim.action = 0;
            victim.aiming = false;
            victim.body.enabled = false;
            if (victim.visual)
            {
                // Le rendu est autonome et reste enfant de la manche. Il ne
                // retarde ni le retrait du corps ni le dépôt du butin.
                var visual = victim.visual;
                visual.transform.SetParent(victim.transform.parent, true);
                visual.gameObject.SetActive(true);
                visual.Defeat();
            }
            victim.gameObject.SetActive(false);
            if (human == victim)
            {
                savedVolume = AudioListener.volume;
                attenuated = true;
                AudioListener.volume = savedVolume * .27f;
                deathRotation = lens.transform.rotation;
                deathPosition = victim.pos;
                skipDeath = reducedMotion;
            }
            else if (human && death.killer == human.index)
                Notify("ÉLIMINATION   /   " + NameOf(victim).ToUpperInvariant());
        }

        // Les événements sont rejouables après perte d'une trame. Une entrée
        // par victime au plus, sans chaîne de caractères et sans position en direct.
        static ushort Small(float f) => (ushort)Mathf.Clamp(Mathf.RoundToInt(f), 0, 65535);

        public void WriteDeaths(BinaryWriter w)
        {
            w.Write((byte)roster.Count);
            foreach (var p in roster)
            {
                Stats s = scores[p.index];
                w.Write(Small(s.damage));
                w.Write(Small(s.longest * 10));
                w.Write(s.fractures);
                w.Write((sbyte)s.breaker);
                w.Write(s.hits);
                w.Write((byte)(s.target | (s.head ? 128 : 0)));
                w.Write(s.direction);
            }
            w.Write((byte)history.Count);
            foreach (var d in history)
            {
                w.Write((byte)d.victim);
                w.Write((sbyte)d.killer);
                w.Write((byte)d.place);
                w.Write((byte)((int)d.cause | (d.head ? 128 : 0)));
                w.Write((short)d.weapon);
                w.Write(Small(d.time * 10));
                w.Write(Small(d.distance * 10));
                w.Write(Small(d.dealt));
                w.Write(Small(d.received));
                w.Write(Small(d.bearing * 10));
            }
        }

        public void ReadDeaths(BinaryReader r)
        {
            int n = r.ReadByte();
            if (n != roster.Count || n > Capacity) throw new InvalidDataException("Participants incohérents.");
            for (int i = 0; i < n; i++)
            {
                ref var s = ref scores[i];
                byte oldBreak = s.fractures, oldHit = s.hits;
                s.damage = r.ReadUInt16();
                s.longest = r.ReadUInt16() * .1f;
                s.fractures = r.ReadByte();
                s.breaker = r.ReadSByte();
                s.hits = r.ReadByte();
                int target = r.ReadByte();
                s.target = target & 127;
                s.head = target >= 128;
                s.direction = r.ReadByte();
                if (oldBreak != s.fractures) Fracture(roster[i], s.breaker);
                if (s.hits != oldHit && human)
                {
                    if (human.index == i) Confirm(s.head);
                    if (s.target == human.index)
                        Warn(human.pos + Quaternion.Euler(0, s.direction*(360f/256), 0)*Vector3.forward);
                }
            }
            int count = r.ReadByte();
            if (count > n) throw new InvalidDataException("Trop d'éliminations.");
            for (int i = 0; i < count; i++)
            {
                int id = r.ReadByte(), by = r.ReadSByte(), place = r.ReadByte(), flags = r.ReadByte();
                if (id >= n || by >= n || by < -1 || place < 1 || place > n || (flags & 127) > (int)Cause.Disconnect)
                    throw new InvalidDataException("Élimination invalide.");
                short weapon = r.ReadInt16();
                float time = r.ReadUInt16() * .1f, metres = r.ReadUInt16() * .1f;
                float dealt = r.ReadUInt16(), received = r.ReadUInt16(), bearing = r.ReadUInt16() * .1f;
                if (outcomes[id] != null) continue;
                AcceptDeath(new DeathRecord { victim = id, killer = by, place = place, weapon = weapon,
                    time = time, distance = metres, cause = (Cause)(flags & 127), head = flags >= 128,
                    dealt = dealt, received = received, bearing = bearing });
            }
        }
    }
}
