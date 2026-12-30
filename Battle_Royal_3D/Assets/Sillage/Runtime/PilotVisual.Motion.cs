using UnityEngine;

namespace Sillage
{
    public sealed partial class PilotVisual
    {
        // Les actions sont chronométrées par Pose. La pause de la simulation
        // gèle aussi la chorégraphie et le déploiement.
        static readonly float[] Durations = { 2.35f, 4.6f, 3.1f, 2.8f };
        int gesture = -1;
        float age, weight;
        float heading, opening, turn;
        Vector3 steering;
        public bool Performing => gesture >= 0;
        public int CurrentGesture => gesture;
        float Rhythm => age * (2 * Mathf.PI / 1.05f);

        public void Gesture(int emote)
        {
            age = weight = 0;
            gesture = emote >= 0 && emote < Durations.Length ? emote : -1;
            if (Performing && equipment)
            {
                previous = -1;
                equipment.gameObject.SetActive(false);
            }
        }

        static float Ease(float value) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(value));

        void AdvanceGesture(bool airborne, float dt)
        {
            if (!Performing) return;
            age += dt;
            float remaining = Durations[gesture] - age;
            if (airborne || remaining <= 0) Gesture(-1);
            else weight = Ease(age / .29f) * Ease(remaining / .31f);
        }

        void GestureBody(ref Vector3 hips, ref Quaternion pelvis, ref Quaternion torso, ref Quaternion head)
        {
            float sway = Mathf.Sin(Rhythm);
            switch (gesture)
            {
                case 0: // Salut
                    hips.x -= .045f * weight;
                    torso *= Quaternion.Euler(0, -13 * weight, 7 * weight);
                    head = Quaternion.Slerp(head, Quaternion.Euler(-5, 6, 8 + 4 * sway), weight);
                    break;
                case 1: // Pas du Levant. La jambe allégée démarre sur le contretemps.
                    float pulse = Mathf.Cos(Rhythm * 2);
                    hips += weight * new Vector3(.105f * sway, -.076f - .046f * pulse, -.033f);
                    pelvis *= Quaternion.Euler(0, -22 * weight * sway, -8 * weight * sway);
                    torso *= Quaternion.Euler(weight * (4 + 8 * pulse), 26 * weight * sway, 13 * weight * sway);
                    head = Quaternion.Slerp(head, Quaternion.Euler(9 * pulse, -12 * sway, -8 * sway), weight);
                    break;
                case 2: // Capitaine
                    float scan = Mathf.Lerp(-24, 21, Ease((age - .56f) / 1.76f));
                    hips += new Vector3(-.074f, -.031f, .022f) * weight;
                    pelvis *= Quaternion.Euler(0, -11 * weight, 0);
                    torso *= Quaternion.Euler(7 * weight, scan * .47f * weight, -5 * weight);
                    head = Quaternion.Slerp(head, Quaternion.Euler(-7 + 4 * sway, scan, 0), weight);
                    break;
                case 3: // Ovation
                    float tap = 1 - ClapGap();
                    hips.y -= .028f * tap * weight;
                    torso *= Quaternion.Euler(weight * (7 * tap - 5), 3 * weight * sway, 0);
                    head = Quaternion.Slerp(head, Quaternion.Euler(11 * tap - 4, 0, 0), weight);
                    break;
            }
        }

        float ClapGap() => Mathf.Abs(Mathf.Cos(3 * Mathf.PI * Mathf.Clamp01((age - .14f) / 2.52f)));

        void GestureStep(ref Vector3 foot, float side)
        {
            if (gesture == 1)
            {
                float raise = Mathf.Max(0, -side * Mathf.Sin(Rhythm));
                foot += weight * new Vector3(side * (.056f + .11f * raise), .19f * raise,
                    raise * (.12f + .14f * Mathf.Cos(Rhythm)));
            }
            if (gesture == 2) foot += weight * new Vector3(.074f * side, 0, .107f * side);
        }

        void GestureArm(ref Vector3 grip, ref Vector3 pole, ref Quaternion glove,
            float side, Vector3 shoulder, Vector3 neck, Quaternion head)
        {
            Vector3 handle = shoulder + new Vector3(.027f * side, -.335f, .113f);
            Vector3 bend = new(side, -.28f, -.41f);
            Quaternion hand = Quaternion.Euler(-12, 0, -27 * side);
            switch (gesture)
            {
                case 0:
                    if (side > 0)
                    {
                        float wave = Mathf.Sin(10.2f * age);
                        handle = shoulder + new Vector3(.228f + .148f * wave, .37f - .038f * wave * wave, .132f);
                        hand = Quaternion.Euler(177, -17, -34 * wave);
                    }
                    break;
                case 1:
                    float swing = side * Mathf.Sin(Rhythm);
                    handle = shoulder + new Vector3(side * (.19f + .183f * swing),
                        .35f * swing, .23f + .094f * Mathf.Cos(2 * Rhythm));
                    bend = new Vector3(.75f * side, -.52f, -.36f);
                    hand = Quaternion.Euler(-94 - 66 * swing, 28 * side, 0);
                    break;
                case 2:
                    if (side > 0)
                    {
                        handle = neck + head * new Vector3(.14f, .184f, .17f);
                        hand = head * Quaternion.Euler(0, 0, -83);
                        bend = new Vector3(.94f, -.17f, .26f);
                    }
                    break;
                case 3:
                    float gap = ClapGap();
                    handle = new Vector3(side * (.036f + .31f * gap), 1.414f - .06f * gap, .415f - .11f * gap);
                    bend = new Vector3(.48f * side, -1, -.2f);
                    hand = Quaternion.Euler(-143, side * 4, -5 * side);
                    break;
            }
            grip = Vector3.Lerp(grip, handle, weight);
            pole = Vector3.Lerp(pole, bend, weight);
            glove = Quaternion.Slerp(glove, hand, weight);
        }

        // L'accélération locale est déduite des déplacements réels du moteur
        // pour conserver les mêmes animations sur les bots et sur le pilote.
        void AdvanceAir(Vector3 delta, bool diving, bool gliding, float dt)
        {
            flight = Follow(flight, diving, dt, gliding ? 2.85f : 3.8f);
            opening = Follow(opening, gliding, dt, gliding ? 2.23f : 6);
            float yaw = transform.eulerAngles.y;
            float yawDelta = Mathf.DeltaAngle(heading, yaw);
            heading = yaw;
            float filter = 1 - Mathf.Exp(-8 * dt);
            bool flying = diving || gliding;
            float span = Mathf.Max(.0001f, dt);
            turn = Mathf.Lerp(turn, flying ? Mathf.Clamp(yawDelta / (span * 145), -1, 1) : 0, filter);
            var wind = flying ? Vector3.ClampMagnitude(delta / (span * (diving ? 22 : 14)), 1) : Vector3.zero;
            steering = Vector3.Lerp(steering, wind, filter);
        }

        float Bank => Mathf.Clamp(steering.x + turn * .65f, -1, 1);
        float CanopyRoll => 3 * Mathf.Cos(breath) - 13 * Bank;
        float Pull => Mathf.Sin(Mathf.PI * opening);

        void AirBody(ref Vector3 hips, ref Quaternion pelvis, ref Quaternion chest, ref Quaternion head)
        {
            float drift = Mathf.Sin(breath * 1.91f);
            float tilt = 69 + steering.z * 15 + drift * 3;
            float roll = -26 * Bank + Mathf.Sin(breath) * 4;
            hips += flight * new Vector3(-.052f * Bank, .066f + .037f * drift, -.133f);
            hips += opening * new Vector3(.05f * Bank, .025f * drift, -.06f * steering.z);
            hips.y += .08f * Pull;
            pelvis *= Quaternion.Euler(tilt * .84f * flight, -14 * turn * flight, roll * flight);
            chest *= Quaternion.Euler(tilt * flight - 10 * Pull + 5 * opening * steering.z,
                12 * turn * flight, roll * flight + .74f * CanopyRoll * opening);
            head = Quaternion.Slerp(head, Quaternion.Euler(tilt - 28, 17 * turn, roll * .64f), flight);
            head *= Quaternion.Euler(-10 * Pull, 7 * turn * opening, .56f * CanopyRoll * opening);
        }

        void Deploy(Vector3 chest, Quaternion body)
        {
            bool visible = opening > 0;
            if (sail.gameObject.activeSelf != visible) sail.gameObject.SetActive(visible);
            if (!visible) return;
            // Extraction du sac, puis extension horizontale des longerons
            // et léger dépassement lors de la mise en tension.
            float rise = Ease(opening / .72f);
            float spread = Ease((opening - .17f) / .78f);
            float spring = .08f * Mathf.Sin(spread * Mathf.PI);
            Quaternion rotation = Quaternion.Euler(2 * Mathf.Sin(breath) + 6 * steering.z,
                -4 * turn, CanopyRoll);
            Vector3 hinge = chest + body * new Vector3(0, .35f, -.29f);
            Vector3 above = new Vector3(0, 1.34f, 0) + rotation *
                new Vector3(0, .898f + Mathf.Sin(breath) * .022f, -.026f);
            sail.SetLocalPositionAndRotation(Vector3.Lerp(hinge, above, rise) + .088f * Pull * Vector3.up,
                Quaternion.Slerp(body * Quaternion.Euler(-54, 0, 0), rotation, rise));
            sail.localScale = new Vector3(.05f + .95f * spread + spring, .25f + .75f * rise, .19f + .81f * rise);
        }

        void AirLeg(ref Vector3 foot, Vector3 hip, float side)
        {
            float kick = Mathf.Sin(breath * 2.87f + side * 1.61f);
            var trail = new Vector3(side * (.222f + .066f * kick) - .108f * Bank,
                -.067f + .126f * steering.z + .104f * kick, -.704f + .046f * kick);
            foot = Vector3.Lerp(foot, hip + trail, flight);
            foot += opening * new Vector3(.059f * side - .073f * Bank,
                .102f + .044f * kick + .123f * Pull, -.21f - .116f * steering.z + .097f * kick);
        }

        void AirArm(ref Vector3 grip, ref Vector3 pole, ref Quaternion glove, float side, Vector3 shoulder)
        {
            float ripple = Mathf.Sin(breath * 3.2f + side);
            Vector3 sweep = new Vector3(side * (.55f - .05f * steering.z),
                -.041f + .055f * ripple - .21f * side * Bank, -.065f - .18f * steering.z);
            grip = Vector3.Lerp(grip, shoulder + sweep, flight);
            pole = Vector3.Lerp(pole, new Vector3(.31f * side, -.33f, -.81f), flight);
            glove = Quaternion.Slerp(glove, Quaternion.Euler(37, 0, 83 * side), flight);
            if (opening <= 0) return;
            float reach = Ease((opening - .19f) / .69f);
            Vector3 handle = Vector3.Scale(sail.localScale, new Vector3(.46f * side, -.39f, .16f));
            grip = Vector3.Lerp(grip, sail.localPosition + sail.localRotation * handle, reach);
            glove = Quaternion.Slerp(glove, sail.localRotation * Quaternion.Euler(155, 12 * side, 0), reach);
        }

        internal void Defeat()
        {
            Gesture(-1);
            equipment.gameObject.SetActive(false);
            if (isActiveAndEnabled) StartCoroutine(Unravel());
        }

        // Le chronomètre local continue pendant l'arrêt de la simulation solo.
        // Le corps n'a plus de collision, chaque ruban reprend un point de l'aile.
        System.Collections.IEnumerator Unravel()
        {
            var strands = new LineRenderer[14];
            var glow = Resources.Load<Material>("Unlit");
            var tint = new MaterialPropertyBlock();
            for (int i = 0; i < strands.Length; i++)
            {
                var line = new GameObject("Fil de voile").AddComponent<LineRenderer>();
                line.transform.SetParent(transform, false);
                line.useWorldSpace = false;
                line.sharedMaterial = glow;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
                tint.SetColor("_BaseColor", i%3 == 0 ? new Color(2,1.15f,.24f) : new Color(.29f,1.65f,2));
                line.SetPropertyBlock(tint);
                line.positionCount = 8;
                strands[i] = line;
            }
            var start = Time.unscaledTime;
            while (Time.unscaledTime - start < 1.18f)
            {
                float t = Time.unscaledTime - start;
                float fall = Ease(t / .41f);
                float release = Ease((t - .39f) / .77f);
                float vanish = Ease((t - .61f) / .40f);
                Vector3 hips = new(0, .89f - .54f * fall, -.036f * fall);
                Quaternion body = Quaternion.Euler(6 + 31*fall, -8*fall, -4*fall);
                Vector3 chest = hips + Vector3.up*.03f;
                bones[0].SetLocalPositionAndRotation(hips, Quaternion.Euler(12*fall,0,0));
                bones[1].SetLocalPositionAndRotation(chest, body);
                bones[2].SetLocalPositionAndRotation(chest + body * Vector3.up * .544f,
                    Quaternion.Euler(7 + 56*fall, -12*fall, 0));
                bones[3].SetLocalPositionAndRotation(chest + body * new Vector3(-.097f,.523f,-.115f),
                    Quaternion.Euler(-22 + 105*release, 20, -8));
                for (int side = 0; side < 2; side++)
                {
                    int i = 4 + side * 6;
                    float sign = side == 0 ? 1 : -1;
                    Vector3 hip = hips + Vector3.right*(.103f*sign);
                    var knee = Vector3.Lerp(hip + new Vector3(.012f*sign,-.406f,.032f),
                        new Vector3(.157f*sign,.105f,.288f), fall);
                    var toe = Vector3.Lerp(new Vector3(.126f*sign,.09f,.047f*sign),
                        new Vector3(.194f*sign,.152f,-.121f),fall);
                    bones[i].SetLocalPositionAndRotation(hip,Quaternion.FromToRotation(Vector3.down,knee-hip));
                    bones[i+1].SetLocalPositionAndRotation(knee,Quaternion.FromToRotation(Vector3.down,toe-knee));
                    bones[i+2].SetLocalPositionAndRotation(toe, Quaternion.Euler(72*fall,8*sign,0));
                    var shoulder = chest + body*new Vector3(.225f*sign,.415f,0);
                    var wrist = Bend(i+3,shoulder,shoulder + new Vector3(.087f*sign,-.562f,.078f+.09f*fall),
                        new Vector3(.58f*sign,-.65f,-.73f),.306f,.287f);
                    bones[i+5].SetLocalPositionAndRotation(wrist, Quaternion.Euler(-24,12*sign,0));
                }
                for (int i=0;i<bones.Length;i++)
                    bones[i].localScale = Vector3.one * Mathf.Max(.001f, 1-vanish);
                sail.gameObject.SetActive(release < .91f);
                sail.SetLocalPositionAndRotation(chest + new Vector3(0,.63f+.49f*release,-.28f),
                    Quaternion.Euler(-24 + 26*release, 0, 0));
                float span = .08f + .56f*fall;
                sail.localScale = new Vector3(span, .49f, .52f) * Mathf.Max(.001f,1-1.6f*release);
                for (int i=0;i<strands.Length;i++)
                {
                    var line = strands[i];
                    float f = 2f*i/(strands.Length-1)-1;
                    float width = Mathf.Sin(release*Mathf.PI) * .067f;
                    line.startWidth = width;
                    line.endWidth = width*.04f;
                    for (int j=0;j<8;j++)
                    {
                        float lift = release * (.58f + .42f*j/7);
                        float drift = Mathf.Sin(11*lift + i);
                        line.SetPosition(j, new Vector3(f*(1.4f+.72f*lift)+lift*drift*.22f,
                            1.04f-.17f*f*f + lift*(1.85f+.25f*(i%4)), -.29f + .66f*lift*drift));
                    }
                }
                yield return null;
            }
            gameObject.SetActive(false);
        }
    }
}
