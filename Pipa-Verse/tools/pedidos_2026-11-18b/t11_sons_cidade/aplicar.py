# T11 (18/11/2026): aplica as edições PONTUAIS nos .cs compartilhados (SonsCidade, VozNpc, BancoSonsGerar) relendo o arquivo do
# disco na hora (T9/T13 também mexem em som). Cada troca tem âncora exata; se a âncora sumiu (outro agente mudou a linha), a troca
# é PULADA e listada — nunca sobrescreve o arquivo com versão velha. Usar com tools/.trava_codigo e tools/.trava_unity.
# Uso: python aplicar.py            -> aplica
#      python aplicar.py --conferir -> só diz o que acharia
import os, sys, shutil, datetime
R = "D:/Pipa Verse/Pipa-Verse/"
S = R + "PipaVerse-Unity63/Assets/PipaVerse/"
AQUI = os.path.dirname(os.path.abspath(__file__))
SECO = "--conferir" in sys.argv

T = {}
T["Scripts/Audio/SonsCidade.cs"] = [
 # grupos dos laços de ambiente
 ("            for (int i = 0; i < trovoes.Length; i++) { trovoes[i] = Fonte(\"trovao_\" + i, false); fTrovoes[i] = Filtro(trovoes[i]); }\n",
  "            for (int i = 0; i < trovoes.Length; i++) { trovoes[i] = Fonte(\"trovao_\" + i, false); fTrovoes[i] = Filtro(trovoes[i]); }\n"
  "            // 18/11/2026 (T11): grupos do mixer (MixSom); volumes em Resources/ajustes_som.json\n"
  "            foreach (var s in new[] { dia, passaros, noite, grilos, vento, agua, chuvaFraca, chuvaForte, chuvaTelhado, trovoada }) MixSom.Por(s, MixSom.Grupo.Ambiente);\n"
  "            foreach (var s in trovoes) MixSom.Por(s, MixSom.Grupo.Ambiente);\n"),
 # crianças: rolloff que some longe
 ("                s.minDistance = 8f; s.maxDistance = 70f; s.rolloffMode = AudioRolloffMode.Linear;\n",
  "                MixSom.Rolloff(s, AjustesSom.Atual.criancasMin, AjustesSom.Atual.criancasMax); MixSom.Por(s, MixSom.Grupo.Ambiente);   // T11: 8–70 m linear → some em 40 m\n"),
 # motores: só o grupo (volume/rolloff são da T13)
 ("                motores[i] = s;\n",
  "                MixSom.Por(s, MixSom.Grupo.Veiculos);   // T11: grupo Veiculos (volumes do trânsito = T13)\n"
  "                motores[i] = s;\n"),
 # Tocar: rolloff realista + grupo
 ("        AudioSource Tocar(AudioClip c, Vector3 onde, float vol, float min = 2f, float max = 35f, float tom = 1f, float atraso = 0f)\n",
  "        AudioSource Tocar(AudioClip c, Vector3 onde, float vol, float min = 2f, float max = 35f, float tom = 1f, float atraso = 0f, MixSom.Grupo grupo = MixSom.Grupo.Efeitos)\n"),
 ("            s.clip = c; s.volume = vol; s.minDistance = min; s.maxDistance = max; s.pitch = tom;\n",
  "            s.clip = c; s.volume = vol; s.pitch = tom;\n"
  "            MixSom.Rolloff(s, min, max); MixSom.Por(s, grupo);   // T11: some em max (o Logarithmic ficava a −20 dB em qualquer distância)\n"),
 # ouvinte: limitador de pico na saída
 ("            if (tOuvinte <= 0f) { tOuvinte = 3f; if (Object.FindAnyObjectByType<AudioListener>() == null && Camera.main != null) Camera.main.gameObject.AddComponent<AudioListener>(); }\n",
  "            if (tOuvinte <= 0f)\n"
  "            {\n"
  "                tOuvinte = 3f;\n"
  "                var ouv = Object.FindAnyObjectByType<AudioListener>();\n"
  "                if (ouv == null && Camera.main != null) ouv = Camera.main.gameObject.AddComponent<AudioListener>();\n"
  "                if (ouv != null && ouv.GetComponent<LimitadorSaida>() == null) ouv.gameObject.AddComponent<LimitadorSaida>();   // T11: teto −1,5 dBFS na saída\n"
  "            }\n"),
 # ambiente: volumes
 ("            float k = 1f - Mathf.Exp(-dt * 1.5f);\n            dia.volume = Mathf.Lerp(dia.volume, 0.32f * (1f - n) * fora, k);\n",
  "            float k = 1f - Mathf.Exp(-dt * 1.5f);\n            var aj = AjustesSom.Atual;   // T11 (18/11): ruído bem mais baixo — era dia .32, pássaros .22, grilos .22, crianças .55\n"
  "            dia.volume = Mathf.Lerp(dia.volume, aj.ambienteDia * (1f - n) * fora, k);\n"),
 ("            passaros.volume = Mathf.Lerp(passaros.volume, 0.22f * (1f - n) * fora",
  "            passaros.volume = Mathf.Lerp(passaros.volume, aj.passaros * (1f - n) * fora"),
 ("            noite.volume = Mathf.Lerp(noite.volume, 0.35f * n * fora, k);\n            grilos.volume = Mathf.Lerp(grilos.volume, 0.22f * n * fora, k);\n",
  "            noite.volume = Mathf.Lerp(noite.volume, aj.ambienteNoite * n * fora, k);\n            grilos.volume = Mathf.Lerp(grilos.volume, aj.grilos * n * fora, k);\n"),
 ("            foreach (var c in criancas) c.volume = Mathf.Lerp(c.volume, 0.55f * (1f - n)",
  "            foreach (var c in criancas) c.volume = Mathf.Lerp(c.volume, aj.criancas * (1f - n)"),
 # bichos e moradores
 ("            if (tCao <= 0f) { tCao = Random.Range(9f, 22f); Bicho(caes, p, 40f, b.cao, 0.7f, 6f, 70f); }\n"
  "            if (tGato <= 0f) { tGato = Random.Range(14f, 30f); Bicho(gatos, p, 25f, b.gato, 0.5f, 2f, 25f); }\n"
  "            if (tGalinha <= 0f) { tGalinha = Random.Range(4f, 10f); Bicho(galinhas, p, 25f, b.galinha, 0.45f, 2f, 22f); }\n"
  "            tMorador -= dt;\n"
  "            if (tMorador <= 0f) { tMorador = Random.Range(10f, 22f); Morador(p); }\n",
  "            var aj = AjustesSom.Atual;   // T11 (18/11): bichos/moradores mais baixos e mais espaçados (cão era .7 a cada 9–22 s, galinha .45 a cada 4–10 s)\n"
  "            if (tCao <= 0f) { tCao = Random.Range(aj.caoIntervaloMin, aj.caoIntervaloMax); Bicho(caes, p, aj.caoMax, b.cao, aj.cao, 4f, aj.caoMax); }\n"
  "            if (tGato <= 0f) { tGato = Random.Range(14f, 30f); Bicho(gatos, p, 25f, b.gato, aj.gato, 2f, 25f); }\n"
  "            if (tGalinha <= 0f) { tGalinha = Random.Range(aj.galinhaIntervaloMin, aj.galinhaIntervaloMax); Bicho(galinhas, p, 25f, b.galinha, aj.galinha, 2f, 22f); }\n"
  "            tMorador -= dt;\n"
  "            if (tMorador <= 0f) { tMorador = Random.Range(aj.moradorIntervaloMin, aj.moradorIntervaloMax); Morador(p); }\n"),
 ("                if (v == null || !v.isActiveAndEnabled || (v.transform.position - p).sqrMagnitude > 18f * 18f) continue;\n",
  "                if (v == null || !v.isActiveAndEnabled || (v.transform.position - p).sqrMagnitude > AjustesSom.Atual.moradorRaio * AjustesSom.Atual.moradorRaio) continue;\n"),
 ("            Tocar(BancoSons.Um(sons), escolhido.transform.position + Vector3.up * 1.6f, 0.5f, 2f, 20f, Random.Range(0.96f, 1.04f));\n",
  "            var clip = BancoSons.Um(sons); var boca = escolhido.transform.position + Vector3.up * 1.6f;\n"
  "            if (clip == null || !MixSom.PodeGente(boca, clip.length)) return;   // T11: no máximo 2 vozes de gente juntas\n"
  "            Tocar(clip, boca, AjustesSom.Atual.morador, 2f, 16f, Random.Range(0.96f, 1.04f), grupo: MixSom.Grupo.Vozes);\n"),
 ("            if (melhor != null) Tocar(BancoSons.Um(sons), melhor.position + Vector3.up * 0.4f, vol, min, max, Random.Range(0.93f, 1.07f));\n",
  "            if (melhor != null) Tocar(BancoSons.Um(sons), melhor.position + Vector3.up * 0.4f, vol, min, max, Random.Range(0.93f, 1.07f), grupo: MixSom.Grupo.Animais);\n"),
 # água (o arquivo de sair da água está saturado)
 ("            if (!nadando && estavaNadando) Tocar(BancoSons.Um(b.sairDaAgua), jogador.Posicao, 0.6f, 3f, 30f);\n",
  "            if (!nadando && estavaNadando) Tocar(BancoSons.Um(b.sairDaAgua), jogador.Posicao, AjustesSom.Atual.sairDaAgua, 3f, 30f);   // T11: 2 dos clipes vêm saturados\n"),
 # briga
 ("            if (Random.value < 0.6f)\n                inst.Tocar(BancoSons.Um(inst.b.vozHomem?.ataque), onde + Vector3.up * 1.6f, 0.6f, 2f, 25f, Random.Range(0.97f, 1.03f), Mathf.Max(0f, atraso - 0.12f));\n",
  "            if (Random.value < AjustesSom.Atual.golpeGritoChance)   // T11: era 60%, volume .6\n"
  "                inst.Tocar(BancoSons.Um(inst.b.vozHomem?.ataque), onde + Vector3.up * 1.6f, AjustesSom.Atual.golpeGrito, 2f, 25f, Random.Range(0.97f, 1.03f), Mathf.Max(0f, atraso - 0.12f), MixSom.Grupo.Vozes);\n"),
 ("            if (voz != null) inst.Tocar(BancoSons.Um(Random.value < 0.75f ? voz.apanhar : voz.dor), quemApanhou.transform.position + Vector3.up * 1.6f, 0.75f, 2f, 30f, Random.Range(0.97f, 1.03f), 0.06f);\n",
  "            if (voz != null) inst.Tocar(BancoSons.Um(Random.value < 0.75f ? voz.apanhar : voz.dor), quemApanhou.transform.position + Vector3.up * 1.6f, AjustesSom.Atual.apanhar, 2f, 30f, Random.Range(0.97f, 1.03f), 0.06f, MixSom.Grupo.Vozes);   // T11: era .75\n"),
 ("            if (voz != null) inst.Tocar(BancoSons.Um(voz.susto), quem.transform.position + Vector3.up * 1.6f, 0.5f, 2f, 18f, Random.Range(0.97f, 1.03f), Random.Range(0.1f, 0.5f));\n",
  "            var clip = voz != null ? BancoSons.Um(voz.susto) : null; var boca = quem.transform.position + Vector3.up * 1.6f;\n"
  "            if (clip == null || !MixSom.PodeGente(boca, clip.length + 0.5f)) return;   // T11: a plateia inteira não puxa o ar junta\n"
  "            inst.Tocar(clip, boca, AjustesSom.Atual.susto, 2f, 18f, Random.Range(0.97f, 1.03f), Random.Range(0.1f, 0.5f), MixSom.Grupo.Vozes);\n"),
 # buzina (Veiculos) — linhas da T13: se ela mudou, pula
 ("                    if (m != null && m.v < 1f) { Tocar(BancoSons.Um(b.buzina), m.transform.position + Vector3.up, 0.6f, 5f, 80f, Random.Range(0.92f, 1.08f)); break; }\n",
  "                    if (m != null && m.v < 1f) { Tocar(BancoSons.Um(b.buzina), m.transform.position + Vector3.up, 0.6f, 5f, 80f, Random.Range(0.92f, 1.08f), grupo: MixSom.Grupo.Veiculos); break; }\n"),
 ("            inst.Tocar(BancoSons.Um(inst.b.buzina), onde + Vector3.up, 0.6f, 5f, 80f, Random.Range(0.92f, 1.08f));\n",
  "            inst.Tocar(BancoSons.Um(inst.b.buzina), onde + Vector3.up, 0.6f, 5f, 80f, Random.Range(0.92f, 1.08f), grupo: MixSom.Grupo.Veiculos);\n"),
 # moedas = UI
 ("            var s = inst.Tocar(BancoSons.Um(inst.b.moedas), Ouvido, 0.7f);\n",
  "            var s = inst.Tocar(BancoSons.Um(inst.b.moedas), Ouvido, 0.7f, grupo: MixSom.Grupo.UI);\n"),
]

T["Scripts/Audio/VozNpc.cs"] = [
 ("            var clip = Resources.Load<AudioClip>(\"VozNpcs/\" + arq);\n            if (clip == null) return 0f;\n",
  "            var clip = Resources.Load<AudioClip>(\"VozNpcs/\" + arq);\n            if (clip == null) return 0f;\n"
  "            // 18/11/2026 (T11): no máximo 2 moradores falando juntos (perto do jogador sempre fala); barrado = só o balão\n"
  "            float duracao = clip.length / Mathf.Max(0.1f, n.tom);\n"
  "            if (!MixSom.PodeGente(dono.position + Vector3.up * 1.6f, duracao)) return 0f;\n"
  "            var aj = AjustesSom.Atual;\n"),
 ("                s.rolloffMode = AudioRolloffMode.Logarithmic;\n                s.minDistance = 2.5f;\n                s.maxDistance = 30f;\n                s.dopplerLevel = 0f;\n                s.volume = 0.9f;\n",
  "                MixSom.Rolloff(s, aj.vozNpcMin, aj.vozNpcMax);   // T11: era Logarithmic 2,5–30 m (a −22 dB em qualquer distância) e volume .9\n"
  "                MixSom.Por(s, MixSom.Grupo.Vozes);\n"
  "                s.dopplerLevel = 0f;\n"),
 ("            s.pitch = n.tom;\n            s.Play();\n            return clip.length / Mathf.Max(0.1f, n.tom);\n",
  "            s.pitch = n.tom;\n            s.volume = aj.vozNpc * (n.tom > 1.1f ? aj.vozCrianca : 1f);\n            s.Play();\n            return duracao;\n"),
]

T["Editor/BancoSonsGerar.cs"] = [
 ("            AudioClip[] Varios(string pasta, string filtro = null, bool longo = false)\n",
  "            AudioClip[] Varios(string pasta, string filtro = null, bool longo = false, bool normalizar = true)\n"),
 ("                foreach (var p in l) Importacao(p, longo);\n",
  "                foreach (var p in l) Importacao(p, longo, normalizar);\n"),
 ("            b.ambienteDia = Um(Achar(G, \"City Ambience - Park - Spring - With birds, cars, and planes.wav\"), true);\n"
  "            b.passarosDia = Um(Achar(N, \"Ambiance_Forest_Birds_Loop_Stereo.wav\"), true);\n",
  "            // 18/11/2026 (T11, \"pássaro estourando\"): versões tratadas (agudos −6 dB, picos comprimidos, mesmo RMS) — tools/pedidos_2026-11-18b/t11_sons_cidade/tratar_ambiente.py\n"
  "            b.ambienteDia = Um(\"PipaVerse/Audio/Ambiente/cidade_dia_eq.ogg\", true);\n"
  "            b.passarosDia = Um(\"PipaVerse/Audio/Ambiente/passaros_eq.ogg\", true);\n"),
 ("            b.criancasBrincando = Um(Achar(G, \"Crowd - School excursion.wav\"), true);\n",
  "            b.criancasBrincando = Um(\"PipaVerse/Audio/Ambiente/criancas_eq.ogg\", true);   // T11: gritaria tratada\n"),
 ("            b.cao = Varios(\"DogBarks 1.0\", \"_M_\");\n"
  "            b.gato = Varios(\"Animals!/Wavs/Cat\", \"meow|affirmative|interogative\");\n"
  "            b.galinha = Varios(\"Animals!/Wavs/Chicken\");\n"
  "            b.pombo = Varios(\"Animals!/Wavs/Pidgeon\");\n",
  "            // T11 (18/11): bichos SEM normalizar — o Normalize do Unity (no Force To Mono de clipe estéreo) jogava o pico a 0 dBFS\n"
  "            // (medido no Play: miado de −19 dBFS saía a −3, galinha de −8 a −3)\n"
  "            b.cao = Varios(\"DogBarks 1.0\", \"_M_\", normalizar: false);\n"
  "            b.gato = Varios(\"Animals!/Wavs/Cat\", \"meow|affirmative|interogative\", normalizar: false);\n"
  "            b.galinha = Varios(\"Animals!/Wavs/Chicken\", normalizar: false);\n"
  "            b.pombo = Varios(\"Animals!/Wavs/Pidgeon\", normalizar: false);\n"),
 ("        static void Importacao(string caminho, bool longo)\n",
  "        static void Importacao(string caminho, bool longo, bool normalizar = true)\n"),
 ("            if (antes != (s.loadType, s.compressionFormat, s.quality, imp.forceToMono, imp.loadInBackground)) imp.SaveAndReimport();\n",
  "            // T11 (18/11): Normalize (só age com Force To Mono) = pico a 0 dBFS; desligado nos bichos (nível natural da gravação)\n"
  "            var so = new SerializedObject(imp); var pn = so.FindProperty(\"normalize\") ?? so.FindProperty(\"m_Normalize\");\n"
  "            bool mudouNorm = false;\n"
  "            if (pn != null && pn.boolValue != (normalizar || longo)) { pn.boolValue = normalizar || longo; so.ApplyModifiedPropertiesWithoutUndo(); mudouNorm = true; }\n"
  "            if (mudouNorm || antes != (s.loadType, s.compressionFormat, s.quality, imp.forceToMono, imp.loadInBackground)) imp.SaveAndReimport();\n"),
]

data = datetime.datetime.now().strftime("%Y-%m-%d_%H%M")
falhas = []
for rel, trocas in T.items():
    p = S + rel
    txt = open(p, encoding="utf-8", newline="").read()
    crlf = "\r\n" in txt
    t = txt.replace("\r\n", "\n")
    feitas = 0
    for i, (a, b) in enumerate(trocas):
        if b in t and a not in t: print(f"  [{rel} #{i}] já aplicada"); continue
        n = t.count(a)
        if n != 1: falhas.append(f"{rel} #{i}: âncora achada {n}x — PULADA: {a.strip()[:90]}"); continue
        t = t.replace(a, b); feitas += 1
    print(f"{rel}: {feitas}/{len(trocas)} trocas")
    if not SECO and feitas:
        os.makedirs(AQUI + "/antes", exist_ok=True)
        shutil.copy2(p, f"{AQUI}/antes/{os.path.basename(rel)}.{data}")
        if crlf: t = t.replace("\n", "\r\n")
        open(p, "w", encoding="utf-8", newline="").write(t)
for f in falhas: print("FALHA", f)
if not SECO:
    # arquivos novos
    novos = {"novos/MixSom.cs": "Scripts/Audio/MixSom.cs", "novos/LimitadorSaida.cs": "Scripts/Audio/LimitadorSaida.cs",
             "novos/ajustes_som.json": "Resources/ajustes_som.json",
             "ambiente/cidade_dia_eq.ogg": "Audio/Ambiente/cidade_dia_eq.ogg", "ambiente/passaros_eq.ogg": "Audio/Ambiente/passaros_eq.ogg",
             "ambiente/criancas_eq.ogg": "Audio/Ambiente/criancas_eq.ogg"}
    for a, b in novos.items():
        os.makedirs(os.path.dirname(S + b), exist_ok=True)
        shutil.copy2(f"{AQUI}/{a}", S + b); print("novo", b)
sys.exit(1 if falhas else 0)
