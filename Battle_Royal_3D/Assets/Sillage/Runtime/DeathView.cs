using UnityEngine;

namespace Sillage
{
    public sealed partial class SillageGame
    {
        Pilot observer;
        Quaternion deathRotation;
        Vector3 deathPosition;
        bool skipDeath, waitingForRoom, attenuated;
        float savedVolume;
        const float SequenceSeconds = 1.15f;
        static readonly string[] Sectors = { "N", "NE", "E", "SE", "S", "SO", "O", "NO" };
        static string Compass(float yaw) => Sectors[Mathf.RoundToInt(yaw / 45) & 7];

        void NextObserver()
        {
            int count = roster.Count;
            int first = observer ? observer.index : human.index;
            observer = null;
            for (int step = 1; step <= count; step++)
            {
                Pilot candidate = roster[(first + step) % count];
                if (candidate == human || !candidate.alive) continue;
                observer = candidate;
                break;
            }
        }

        // L'arc autour du point d'impact utilise uniquement l'azimut figé.
        // On ne suit jamais la position courante du tireur pendant la séquence.
        void CameraBoom(Vector3 pivot, Quaternion rotation, float reach)
        {
            Vector3 axis = rotation * Vector3.back;
            if (Physics.SphereCast(pivot, .19f, axis, out var obstacle, reach, 513,
                QueryTriggerInteraction.Ignore))
                reach = Mathf.Max(.025f, obstacle.distance - .06f);
            lens.transform.SetPositionAndRotation(pivot + axis * reach, rotation);
        }

        void DeathCamera()
        {
            if (!human) return;
            if (Online) sessionPilot = human;
            var death = DeathOf(human);
            float age = death == null ? 0 : Time.unscaledTime - death.shownAt;
            if (attenuated)
            {
                bool full = mode == ScreenMode.Spectate || skipDeath || age >= SequenceSeconds;
                AudioListener.volume = full ? savedVolume : savedVolume * Mathf.Lerp(.27f,.72f,age);
                if (full) attenuated = false;
            }
            if (mode == ScreenMode.Spectate && (death == null || skipDeath || age >= SequenceSeconds))
            {
                if (human.alive || Finished) return;
                if (!observer || !observer.alive) NextObserver();
                if (!observer) return;
                Quaternion view = Quaternion.Euler(Mathf.Clamp(observer.pitch + 6, -32, 60),
                    observer.transform.eulerAngles.y, 0);
                if (!reducedMotion) view = Quaternion.Slerp(lens.transform.rotation, view,
                    1 - Mathf.Exp(-14 * Time.unscaledDeltaTime));
                Vector3 shoulder = observer.pos + Vector3.up * (observer.Air ? 2.45f : observer.body.height);
                lens.fieldOfView = 67;
                CameraBoom(shoulder, view, observer.Air ? 7.5f : 3.8f);
                return;
            }
            if (death == null || skipDeath || reducedMotion) return;
            float t = Mathf.SmoothStep(0, 1, age / SequenceSeconds);
            float bearing = death.killer >= 0 ? death.bearing : deathRotation.eulerAngles.y;
            Quaternion look = Quaternion.Slerp(deathRotation, Quaternion.Euler(12, bearing, 0), t);
            lens.fieldOfView = Mathf.Lerp(lens.fieldOfView, 64, t);
            CameraBoom(deathPosition + Vector3.up * Mathf.Lerp(1.51f, 1.07f, t), look, 3.6f);
        }

        string PilotName(int index) => NameOf(roster[index]);
        string FeedName(int index)
        {
            string label = PilotName(index);
            if (label.Length > 16) label = label.Substring(0, 15) + "…";
            return index >= humans ? label + " [BOT]" : label;
        }

        string CauseName(DeathRecord d)
        {
            bool self = d.killer == d.victim;
            return d.cause switch
            {
                Cause.Shot when d.weapon >= 0 && d.weapon < rules.weapons.Length => rules.weapons[d.weapon].title,
                Cause.Shot => "Tir",
                Cause.Frag => self ? "Votre propre grenade à fragmentation" : "Grenade à fragmentation",
                Cause.Storm => "Brume électrique",
                Cause.Sea => "Chute en mer",
                Cause.Fall => "Chute",
                Cause.Impulse => self ? "Chute après votre propre impulsion" : "Chute provoquée par impulsion",
                Cause.Disconnect => "Déconnexion",
                _ => "Élimination"
            };
        }

        string Detail(DeathRecord d)
        {
            string text = CauseName(d);
            if (d.cause == Cause.Shot || d.cause == Cause.Fall || d.cause == Cause.Impulse)
                text += "   ·   " + Mathf.RoundToInt(d.distance) + " m";
            if (d.head) text += "   ·   Tir à la tête";
            if (d.killer >= 0 && d.killer != d.victim) text += "   ·   " + Compass(d.bearing);
            return text;
        }

        void CombatFeed()
        {
            int lines = 0;
            for (int i = history.Count - 1; i >= 0 && lines < 3; i--)
            {
                var d = history[i];
                float age = Time.unscaledTime - d.shownAt;
                if (age >= 5.3f) break;
                string msg;
                if (d.killer >= 0 && d.killer != d.victim)
                    msg = FeedName(d.killer) + "   ›   " + FeedName(d.victim) + "    ·    " + CauseName(d);
                else
                {
                    string reason = d.cause == Cause.Frag ? "Sa propre grenade" :
                        d.cause == Cause.Impulse ? "Sa propre impulsion" : CauseName(d);
                    msg = FeedName(d.victim) + "   ·   " + reason;
                }
                bool compact=Mobile && mode==ScreenMode.Play;
                if(compact && lines==2) break;
                float y = (compact?232:81) + lines++ * 30;
                bool local = human && human.index == d.killer;
                SetTypeface(14,FontStyle.Bold);
                caption.text = msg;
                float w = Mathf.Min(compact?320:448, style.CalcSize(caption).x + 25);
                Box(26,y,w,26,Ink);
                Box(26,y,3,26,local ? Gold : Red);
                Label(msg,37,y,w-17,14,local ? Gold : Paper,TextAnchor.MiddleLeft,FontStyle.Bold,26);
            }
        }

        void SpectatePanel()
        {
            if (!human || human.alive || !Online) return;
            if (observer && SmokeBetween(observer.Eye, lens.transform.position))
                Box(0,-400,width,1520,new Color(.42f,.52f,.59f,1));
            if (Event.current.type == EventType.Repaint) CombatFeed();
            Box(cx-176,19,352,55,Ink);
            Center("OBSERVATION    /    " + survivors + " EN VIE",cx-176,31,352,18,Ice);
            Box(cx-382,621,764,73,Ink);
            Label(observer ? FeedName(observer.index) : "Fin de manche",cx-359,633,280,21,Paper);
            if (observer)
                Label($"{Mathf.CeilToInt(observer.hp)} PV     {Mathf.CeilToInt(observer.shield)} BOUCLIER",cx-359,664,280,13,Ice);
            if (Button("Pilote suivant",cx-82,635,196,true,45)) NextObserver();
            if (Button("Retour au bilan",cx+126,635,238,false,45))
            {
                skipDeath = true;
                waitingForRoom = false;
                SetMode(ScreenMode.Result);
            }
        }

        void ResultsBoard(float x)
        {
            const float panelWidth = 383;
            Box(x,82,panelWidth,534,Ink);
            Box(x,82,panelWidth,3,Ice);
            Label("CLASSEMENT",x+21,97,240,23,Paper);
            Label("ÉLIM.",x+272,104,88,14,Dim,TextAnchor.MiddleRight);
            int row = 0;
            for (int place = 1; place <= roster.Count; place++)
            {
                foreach (var p in roster)
                {
                    if (Placement(p) != place) continue;
                    float h = Mathf.Min(35,454f / roster.Count);
                    float y = 145 + row++ * h;
                    Color c = p == human ? Gold : p.alive && survivors == 1 ? Ice : Paper;
                    if (p == human) Box(x+8,y,panelWidth-16,h,new Color(1,.74f,.17f,.12f));
                    string number = p.alive && survivors > 1 ? "—" : place.ToString("00");
                    int size = Mathf.Clamp(Mathf.FloorToInt(h*.5f),11,16);
                    Label(number,x+21,y,46,size,c,TextAnchor.MiddleLeft,FontStyle.Bold,h);
                    Label(PilotName(p.index),x+65,y,203,size,c,TextAnchor.MiddleLeft,FontStyle.Bold,h);
                    if (p.index >= humans)
                        Label("BOT",x+266,y,42,12,Dim,TextAnchor.MiddleCenter,FontStyle.Bold,h);
                    Label(p.kills.ToString(),x+312,y,48,size,c,TextAnchor.MiddleRight,FontStyle.Bold,h);
                }
            }
        }

        void ResultStat(string caption, string value, float x, float y, Color color)
        {
            Label(caption,x,y,155,13,Dim);
            Label(value,x,y+18,158,24,color);
        }

        void DeathPanel()
        {
            if (!human) return;
            var death = DeathOf(human);
            bool playing = death != null && !skipDeath && !reducedMotion &&
                Time.unscaledTime - death.shownAt < SequenceSeconds;
            bool opponent = death != null && death.killer >= 0 && death.killer != human.index;
            bool victory = human.alive && survivors == 1;
            float x = 56;
            var accent = victory ? Gold : Red;
            if (!playing) Box(0,-400,width,1520,new Color(.024f,.064f,.113f,.52f));
            Box(0,-400,width*.81f,1520,Color.white,fade);
            Box(x,80,54,4,accent);
            string kicker = victory ? "DERNIER PILOTE EN VIE" : opponent ? "ÉLIMINÉ PAR" : "FIN DE PARCOURS";
            Label(kicker,x,102,420,17,accent);
            if (opponent && death.killer >= humans)
            {
                Box(x+142,103,49,22,Ink);
                Center("BOT",x+142,104,49,13,Dim);
            }
            string title = victory ? "VICTOIRE" : opponent ? PilotName(death.killer).ToUpperInvariant() :
                death != null ? CauseName(death).ToUpperInvariant() : "BILAN";
            int titleSize = title.Length < 17 ? 53 : title.Length < 26 ? 38 : 28;
            Label(title,x-3,131,580,titleSize,Paper,TextAnchor.MiddleLeft,FontStyle.BoldAndItalic,72);
            if (death != null && opponent)
                Label(Detail(death),x,207,578,18,Ice);
            else if (death != null && death.distance > 0)
                Label("Hauteur de chute   ·   " + Mathf.RoundToInt(death.distance) + " m",x,207,578,18,Ice);
            string place = (rank > 0 ? rank : Placement(human)).ToString();
            string standing = place + (place == "1" ? "er" : "e") + " sur " + roster.Count;
            if (survivors == 0) standing = "Égalité   ·   " + standing;
            Label(standing,x,246,575,30,Gold);
            if (DuelMode)
            {
                string duel = SeriesWon ? "FIN DE SÉRIE" : "DUEL EXPRESS";
                Label(duel + "    /    " + DuelScore,x+177,248,434,22,Ice);
            }
            ResultStat("ÉLIMINATIONS",human.kills.ToString(),x,314,Paper);
            ResultStat("SURVIE",Timer(death?.time ?? elapsed),x+170,314,Paper);
            ResultStat("DÉGÂTS INFLIGÉS",Mathf.RoundToInt(DamageDealt(human)).ToString(),x+317,314,Paper);
            if (BestShot(human) > 0) ResultStat("TIR LE PLUS LOIN",Mathf.RoundToInt(BestShot(human))+" m",x+487,314,Paper);

            if (opponent)
            {
                Box(x,395,560,1,Dim);
                Label("ÉCHANGE AVEC L’ADVERSAIRE    /    10 DERNIÈRES SECONDES",x,411,610,14,Paper);
                Label($"{Mathf.RoundToInt(death.dealt)} infligés",x,440,188,23,Ice);
                Label($"{Mathf.RoundToInt(death.received)} reçus",x+202,440,200,23,Red);
            }
            if (playing)
            {
                if (Button("Passer",width-197,637,162,false,44)) skipDeath = true;
            }
            else if (Finished) ResultsBoard(width-439);
            if (!Online)
            {
                if (Button("Rejouer",x,565,242,true)) { StartRound(); return; }
                if (Button("Menu",x+254,565,189)) Home();
                return;
            }
            int total = sessionKills + human.kills;
            int damage = Mathf.RoundToInt(sessionDamage + DamageDealt(human));
            Label($"CUMUL DU SALON    /    {total} élim.    ·    {damage} dégâts",x,501,600,15,Dim);
            if (Finished)
            {
                bool more = DuelMode && !SeriesWon;
                if (Host)
                {
                    if (Button(more ? "Manche suivante" : "Retour au salon",x,565,285,true))
                    {
                        if (more) Rematch(); else BackToRoom();
                        return;
                    }
                }
                else Label(more ? "L’hôte lance la prochaine manche" : "En attente du retour au salon par l’hôte",
                    x,570,430,19,Ice);
                if (Button(Host ? "Fermer le salon" : "Quitter",x,625,236,false,43)) LeaveRoom();
            }
            else
            {
                if (playing) return;
                if (Button("Observer",x,565,200,true))
                {
                    skipDeath = true;
                    NextObserver();
                    SetMode(ScreenMode.Spectate);
                    return;
                }
                if (!waitingForRoom)
                {
                    if (Button("Attendre la prochaine manche",x+213,565,334)) waitingForRoom = true;
                }
                else Label("En attente de la prochaine manche",x+219,573,386,17,Ice);
                Label($"{survivors} pilotes encore en vie",x,636,286,17,Dim);
                if (!Host && Button("Quitter le salon",x+309,628,238,false,41)) LeaveRoom();
            }
        }
    }
}
