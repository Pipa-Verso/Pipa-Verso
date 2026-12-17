# t32 (12/11/2026): sol e lua fixos no céu. Edição pontual (troca de trechos exatos) no arquivo ATUAL do disco.
# Uso: python aplicar_t32.py [--desfazer]
import sys, io
R = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/"
CS = R + "Scripts/Mundo/CicloDiaNoite.cs"
SH = R + "Shaders/CeuNublado.shader"

CS_TROCAS = [
("""        const float ELEVACAO_MAX = 62f, ELEVACAO_LUA = 38f;
""",
"""        // 12/11/2026 (t32, Eduardo: "o sol e a lua precisam ser fixos no céu e só ir sumindo conforme passa o dia e a noite"):
        // o sol fica parado num lugar e a lua noutro (elevação e giro em graus, giro somado ao do sol original da cena). A luz
        // direcional não anda mais: de dia aponta do sol, de noite da lua; só troca às 6h e às 18h, quando as duas estão apagadas.
        const float SOL_ELEVACAO = 50f, SOL_GIRO = -20f, LUA_ELEVACAO = 38f, LUA_GIRO = 28f;
        /// <summary>Quanto o sol/lua aparece (0–1). Sol: nasce 06h–07h30, some 16h30–18h. Lua: nasce 18h–19h30, some 04h30–06h.</summary>
        public static float VisSol(float h) => h >= 6f && h < 18f ? Suave(6f, 7.5f, h) * (1f - Suave(16.5f, 18f, h)) : 0f;
        public static float VisLua(float h) => h >= 18f ? Suave(18f, 19.5f, h) : h < 6f ? 1f - Suave(4.5f, 6f, h) : 0f;
"""),
("""                bool dia = h >= 6f && h < 18f;
                // de dia o sol cruza o céu de leste a oeste; de noite a lua faz o mesmo caminho
                float f = dia ? (h - 6f) / 12f : Mathf.Repeat(h - 18f, 24f) / 12f;
                float elev = Mathf.Sin(f * Mathf.PI) * (dia ? ELEVACAO_MAX : ELEVACAO_LUA);
                float yaw = solYaw0 + (f - 0.5f) * 150f;
                // 20/10/2026 (sombras piscando): girar o sol um pouquinho a cada quadro refaz o mapa de sombras num ângulo novo todo
                // quadro e a borda das sombras treme. O sol anda em passos de 0,3° (a cada ~3–4 s): a sombra fica parada entre os passos.
                var alvoSol = Quaternion.Euler(Mathf.Max(elev, 8f), yaw, 0f);   // 03/11/2026: sol rasante (2°) dava acne/faixas na sombra das lajes
                if (Quaternion.Angle(sol.transform.rotation, alvoSol) > 0.3f) sol.transform.rotation = alvoSol;
                // perto do horizonte a luz some (troca sol ↔ lua sem salto)
                float horizonte = Mathf.Clamp01(elev / 8f);
                sol.color = e.sol;
                sol.intensity = e.forcaSol * horizonte;
                sol.shadowStrength = Mathf.Lerp(0.4f, 1f, 1f - Noite) * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01((elev - 6f) / 14f));   // 03/11: lua mais suave; sol baixo, sombra mais fraca
                // 03/11/2026: o céu (CeuNublado) desenha o sol de dia e a lua de noite na direção desta mesma luz
                Shader.SetGlobalVector("_PV_AstroDir", -sol.transform.forward);
                Shader.SetGlobalFloat("_PV_Noite", Noite);
""",
"""                // 12/11/2026 (t32): sol e lua parados; a luz aponta do sol de dia e da lua de noite (troca só com as duas apagadas)
                bool dia = h >= 6f && h < 18f;
                var rotSol = Quaternion.Euler(SOL_ELEVACAO, solYaw0 + SOL_GIRO, 0f);
                var rotLua = Quaternion.Euler(LUA_ELEVACAO, solYaw0 + LUA_GIRO, 0f);
                var alvoSol = dia ? rotSol : rotLua;
                if (Quaternion.Angle(sol.transform.rotation, alvoSol) > 0.3f) sol.transform.rotation = alvoSol;
                float vis = dia ? VisSol(h) : VisLua(h);   // a luz some e volta junto com o astro (sem salto na troca)
                sol.color = e.sol;
                sol.intensity = e.forcaSol * vis;
                sol.shadowStrength = Mathf.Lerp(0.4f, 1f, 1f - Noite);   // 03/11: lua mais suave
                Shader.SetGlobalVector("_PV_AstroDir", -sol.transform.forward);
                Shader.SetGlobalFloat("_PV_Noite", Noite);
                // o céu (CeuNublado) desenha o sol e a lua cada um no seu lugar, sumindo e aparecendo aos poucos (w = 1: valores postos)
                Shader.SetGlobalVector("_PV_SolDir", (Vector4)(rotSol * Vector3.back) + new Vector4(0f, 0f, 0f, 1f));
                Shader.SetGlobalVector("_PV_LuaDir", (Vector4)(rotLua * Vector3.back) + new Vector4(0f, 0f, 0f, 1f));
                Shader.SetGlobalFloat("_PV_SolVis", VisSol(h));
                Shader.SetGlobalFloat("_PV_LuaVis", VisLua(h));
"""),
]

SH_TROCAS = [
("""            float4 _PV_AstroDir;
            half _PV_Noite;
""",
"""            float4 _PV_AstroDir;
            half _PV_Noite;
            // 12/11/2026 (t32): sol e lua fixos, cada um no seu lugar (w = 1 quando o CicloDiaNoite pôs) e quanto cada um aparece
            float4 _PV_SolDir, _PV_LuaDir;
            half _PV_SolVis, _PV_LuaVis;
"""),
("""                float mu = dot(dm, normalize(_PV_AstroDir.xyz));
                half noite = saturate(_PV_Noite);
""",
"""                float mu = dot(dm, normalize(_PV_AstroDir.xyz));
                half noite = saturate(_PV_Noite);
                bool fixos = _PV_SolDir.w > 0.5;
                float muSol = fixos ? dot(dm, normalize(_PV_SolDir.xyz)) : mu;
                float muLua = fixos ? dot(dm, normalize(_PV_LuaDir.xyz)) : mu;
                half visSol = fixos ? saturate(_PV_SolVis) : 1.0 - noite;
                half visLua = fixos ? saturate(_PV_LuaVis) : noite;
"""),
("""                half luaDisco = smoothstep(0.99955, 0.99972, mu), luaHalo = pow(saturate(mu), 400.0);
                foto += noite * (luaDisco * 1.8 + luaHalo * 0.12) * half3(0.85, 0.9, 1.0) * (1.0 - cob * 0.7);
""",
"""                half luaDisco = smoothstep(0.99955, 0.99972, muLua), luaHalo = pow(saturate(muLua), 400.0);
                foto += visLua * (luaDisco * 1.8 + luaHalo * 0.12) * half3(0.85, 0.9, 1.0) * (1.0 - cob * 0.7);
"""),
("""                half solDisco = smoothstep(0.99965, 0.99985, mu), solHalo = pow(saturate(mu), 900.0);
                foto += (1.0 - noite) * (solDisco * 9.0 + solHalo * 0.7) * half3(1.0, 0.93, 0.78) * acima;
""",
"""                half solDisco = smoothstep(0.99965, 0.99985, muSol), solHalo = pow(saturate(muSol), 900.0);
                foto += visSol * (solDisco * 9.0 + solHalo * 0.7) * half3(1.0, 0.93, 0.78) * acima;
"""),
]

def aplicar(caminho, trocas, desfazer):
    t = io.open(caminho, encoding="utf-8", newline="").read()
    crlf = "\r\n" in t
    for a, b in trocas:
        if crlf: a, b = a.replace("\n", "\r\n"), b.replace("\n", "\r\n")
        if desfazer: a, b = b, a
        n = t.count(a)
        if n != 1: raise SystemExit(f"ERRO {caminho}: trecho achado {n}x: {a[:70]!r}")
        t = t.replace(a, b)
    io.open(caminho, "w", encoding="utf-8", newline="").write(t)
    print("ok", caminho, len(trocas), "trocas", "(desfeito)" if desfazer else "")

d = "--desfazer" in sys.argv
# confere tudo antes de gravar qualquer um
for c, tr in ((CS, CS_TROCAS), (SH, SH_TROCAS)):
    t = io.open(c, encoding="utf-8", newline="").read(); crlf = "\r\n" in t
    for a, b in tr:
        x = (b if d else a); x = x.replace("\n", "\r\n") if crlf else x
        if t.count(x) != 1: raise SystemExit(f"ERRO (nada gravado) {c}: {x[:70]!r} achado {t.count(x)}x")
aplicar(CS, CS_TROCAS, d); aplicar(SH, SH_TROCAS, d)
