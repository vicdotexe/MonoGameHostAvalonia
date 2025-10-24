using GameImpl.Components.Tubes;

using Microsoft.Xna.Framework;

static class TubeRandom
{
    static readonly Random Rng = new Random(); // or pass a seed for reproducibility

    public static List<Vector3> JitterControls(IReadOnlyList<Vector3> baseControls,
                                               float posJitter = 0.3f,
                                               float yBias = 0.0f)
    {
        // Add small random offsets; keep endpoints tighter so paths stay similar
        var list = new List<Vector3>(baseControls.Count);
        for (int i = 0; i < baseControls.Count; i++)
        {
            float edgeFactor = (i == 0 || i == baseControls.Count - 1) ? 0.3f : 1f;
            Vector3 jitter = new(
                RandRange(-posJitter, posJitter) * edgeFactor,
                RandRange(-posJitter, posJitter) * 0.5f + yBias,
                RandRange(-posJitter, posJitter) * edgeFactor
            );
            list.Add(baseControls[i] + jitter);
        }
        return list;
    }

    public static float RandRange(float min, float max) =>
        (float)(min + (max - min) * Rng.NextDouble());

    public static Vector3 RandColor(float min = 0.2f, float max = 1.0f)
    {
        // Slight bias toward saturated cyans/teals looks nice on “energy wires”
        var hueBias = RandRange(0f, 1f);
        Vector3 c;
        if (hueBias < 0.5f)
            c = new Vector3(RandRange(min, 0.5f), RandRange(0.6f, max), RandRange(0.8f, max)); // cyan/blue
        else
            c = new Vector3(RandRange(0.6f, max), RandRange(min, 0.5f), RandRange(0.8f, max)); // magenta-ish
        return Vector3.Normalize(c) * RandRange(0.6f, 1.0f);
    }

    public static TubePulseSettings RandomPulse(float radius)
    {
        // 1–3 pulses, random speed/width, slight offset
        int count = Rng.Next(1, 4);
        var s = TubePulseSettings.Default;
        s.GlowColor = RandColor();
        s.GlowIntensity = RandRange(2.2f, 4.2f);
        s.Speed = RandRange(0.25f, 0.9f);
        s.PulseWidth = RandRange(0.05f, 0.12f);
        s.Softness = s.PulseWidth * RandRange(0.15f, 0.35f);
        s.PulseCount = count;

        s.Offset0 = RandRange(0f, 1f);
        if (count > 1) s.Offset1 = RandRange(0f, 1f);
        if (count > 2) s.Offset2 = RandRange(0f, 1f);

        s.GlowShellOffset = MathF.Max(0.0025f, radius * RandRange(0.0075f, 0.02f)); // inflate slightly
        return s;
    }

    public static TubeMaterial RandomMaterial()
    {
        // Dark-ish cable with subtle variation
        return new TubeMaterial
        {
            DiffuseColor = new Vector3(RandRange(0.08f, 0.18f), RandRange(0.08f, 0.18f), RandRange(0.10f, 0.22f)),
            Alpha = 1.0f,
            AmbientLight = new Vector3(0.25f, 0.25f, 0.25f),
            DirectionalLightDir = Vector3.Normalize(new Vector3(-0.3f, -0.9f, -0.2f)),
            DirectionalLightColor = new Vector3(0.9f, 0.9f, 0.9f),
            SpecularPower = RandRange(24f, 48f)
        };
    }

    public static Matrix RandomWorld(float spread = 0.2f)
    {
        // Small translation/rotation so tubes aren’t coplanar
        var t = Matrix.CreateTranslation(
            RandRange(-spread, spread),
            RandRange(-spread, spread) * 0.3f,
            RandRange(-spread, spread));
        var r = Matrix.CreateFromYawPitchRoll(
            RandRange(-0.15f, 0.15f),
            RandRange(-0.15f, 0.15f),
            RandRange(-0.15f, 0.15f));
        return r * t;
    }
}