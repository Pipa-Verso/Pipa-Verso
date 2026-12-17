    const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
    static readonly System.Collections.Generic.List<PipaVerse.Pipa> criadas = new System.Collections.Generic.List<PipaVerse.Pipa>();
    // linha sintética reta (mão = a, pipa = b), parada (sem vento: Pipa.Update não roda)
    static PipaVerse.Pipa K(string nome, Vector3 a, Vector3 b, bool corta, bool cortavel, bool leve, float rate = 0f)
    {
        var p = new PipaVerse.Pipa(null, Color.white) { state = PipaVerse.EstadoPipa.Voando, position = b, lineRate = rate, slack = false, taut = 1f, owner = nome, leve = leve, canCutLines = corta, canBeCut = cortavel };
        p.requiresActivePull = !leve;
        typeof(PipaVerse.Pipa).GetField("anchor", F).SetValue(p, a);
        p.lineLength = Vector3.Distance(a, b);
        Linha(p, a, b);
        criadas.Add(p); return p;
    }
    static void Linha(PipaVerse.Pipa p, Vector3 a, Vector3 b)
    {
        var pts = (Vector3[])typeof(PipaVerse.Pipa).GetField("linePts", F).GetValue(p);
        for (int i = 0; i < pts.Length; i++) pts[i] = Vector3.Lerp(a, b, i / (float)(pts.Length - 1));
        p.position = b; typeof(PipaVerse.Pipa).GetField("anchor", F).SetValue(p, a);
    }
    static void Limpar()
    {
        foreach (var p in criadas) { var r = typeof(PipaVerse.Pipa).GetField("raiz", F).GetValue(p) as GameObject; if (r != null) Object.DestroyImmediate(r); }
        criadas.Clear();
    }
    // A: (-10,10,0)->(10,12,0) e B: (0,9,-10)->(0,13,10) se cruzam em (0,11,0)
    static readonly Vector3 A0 = new Vector3(-10, 10, 0), A1 = new Vector3(10, 12, 0), B0 = new Vector3(0, 9, -10), B1 = new Vector3(0, 13, 10);
    static readonly Vector3 C0 = new Vector3(-8, 9, -8), C1 = new Vector3(8, 13, 8);
