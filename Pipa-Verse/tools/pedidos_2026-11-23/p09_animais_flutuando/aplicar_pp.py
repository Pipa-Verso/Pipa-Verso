# -*- coding: utf-8 -*-
"""P09 (26/11) — PP: corpo pelo plano das PATAS DE APOIO (galinhas e gato; ordem do coordenador para o Play 12).
Rodada 1 do Play 11 (26/11 07:33): galinhas +1/−18 mm, gato +4/−14 mm — faixa maior que a régua, não se resolve com deslocamento.
Com PlanoPatas: cada pata de apoio (o vértice mais baixo da MALHA dela a até 3 cm do mais baixo de todas; pata no ar não conta) mede o
chão embaixo DELA; a altura do corpo vai pela pata de apoio mais baixa (como hoje) e o corpo inclina (pitch frente×trás, roll
esquerda×direita, ganho 0,5 por quadro, limite = InclinacaoMax ou ChaoMundo.INCLINACAO_MAX) para as outras ficarem na mesma folga.
Nenhuma junta muda (lei: nada torcido); patas continuam separadas. Chave estática ApoioNoChao.PLANO_PATAS_LIGADO (ligada × desligada).
  A = Mundo/ApoioNoChao.cs (campos + cálculo);  G = Animais/GalinhasMundo.cs;  T = Animais/GatosMundo.cs (liga SolaMalha + PlanoPatas)
Uso: python -I aplicar_pp.py A|G|T [--fonte DIR] [--copia DIR] | --desfazer A|G|T
"""
import os, sys, hashlib, json, shutil
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
AQUI = os.path.dirname(os.path.abspath(__file__)); REG = os.path.join(AQUI, "pp_aplicado.json"); M_ = "26/11/2026 (P09, PP: plano das patas)"
N = chr(10)
def A(t):
    tro = [
        ("        public bool SolaMalha; public float CorrecaoMax = -1f;" + N,
         "        public bool SolaMalha; public float CorrecaoMax = -1f;" + N +
         "        /// <summary>" + M_ + ": o corpo inclina pelo plano das patas de apoio (cada uma no chão embaixo dela).</summary>" + N +
         "        public bool PlanoPatas; public static bool PLANO_PATAS_LIGADO = true; float pitchP, rollP;" + N),
        ("            visual.localRotation = inclinacao * baseLocalRot;" + N,
         "            visual.localRotation = inclinacao * baseLocalRot;" + N +
         "            if (PlanoPatas && PLANO_PATAS_LIGADO) visual.localRotation = visual.localRotation * Quaternion.Euler(pitchP, 0f, -rollP);   // " + M_ + N),
        ("                for (int i = 0; i < patas.Length; i++)" + N +
         "                {" + N +
         "                    float my = float.MaxValue; Vector3 mw = Vector3.zero;" + N +
         "                    foreach (int k in idxPata[i]) { if (k >= vv.Length) continue; var w = MM.MultiplyPoint3x4(vv[k]); if (w.y < my) { my = w.y; mw = w; } }" + N +
         "                    if (my == float.MaxValue) continue;" + N +
         "                    if (ChaoMundo.Medir(mw + Vector3.up * 0.3f, transform, out var yc, out _, out _, 0.5f)) f = Mathf.Min(f, mw.y - yc);" + N +
         "                }" + N +
         "                return f;" + N,
         "                var pyP = new float[patas.Length]; var pwP = new Vector3[patas.Length]; var pcP = new float[patas.Length]; var ptP = new bool[patas.Length]; float minP = float.MaxValue;   // " + M_ + N +
         "                for (int i = 0; i < patas.Length; i++)" + N +
         "                {" + N +
         "                    float my = float.MaxValue; Vector3 mw = Vector3.zero;" + N +
         "                    foreach (int k in idxPata[i]) { if (k >= vv.Length) continue; var w = MM.MultiplyPoint3x4(vv[k]); if (w.y < my) { my = w.y; mw = w; } }" + N +
         "                    if (my == float.MaxValue) continue;" + N +
         "                    if (ChaoMundo.Medir(mw + Vector3.up * 0.3f, transform, out var yc, out _, out _, 0.5f)) { f = Mathf.Min(f, mw.y - yc); pyP[i] = my; pwP[i] = mw; pcP[i] = yc; ptP[i] = true; minP = Mathf.Min(minP, my); }" + N +
         "                }" + N +
         "                if (PlanoPatas && PLANO_PATAS_LIGADO && minP < float.MaxValue)" + N +
         "                {" + N +
         "                    // só as patas de APOIO (a até 3 cm da mais baixa); a altura vai pela de apoio mais baixa; o corpo inclina para igualar as outras" + N +
         "                    f = float.MaxValue; float sF = 0f, sT = 0f, sR = 0f, sL = 0f, zF = 0f, zT = 0f, xR = 0f, xL = 0f; int nF = 0, nT = 0, nR = 0, nL = 0;" + N +
         "                    for (int i = 0; i < patas.Length; i++)" + N +
         "                    {" + N +
         "                        if (!ptP[i] || pyP[i] - minP > 0.03f) continue;" + N +
         "                        float fi = pyP[i] - pcP[i]; f = Mathf.Min(f, fi); var l = visual.InverseTransformPoint(pwP[i]);" + N +
         "                        if (l.z >= 0f) { sF += fi; zF += l.z; nF++; } else { sT += fi; zT += l.z; nT++; }" + N +
         "                        if (l.x >= 0f) { sR += fi; xR += l.x; nR++; } else { sL += fi; xL += l.x; nL++; }" + N +
         "                    }" + N +
         "                    float lim = InclinacaoMax > 0f ? InclinacaoMax : ChaoMundo.INCLINACAO_MAX;" + N +
         "                    if (nF > 0 && nT > 0 && zF / nF - zT / nT > 0.02f) pitchP = Mathf.Clamp(pitchP + 0.5f * Mathf.Atan2(sF / nF - sT / nT, zF / nF - zT / nT) * Mathf.Rad2Deg, -lim, lim);" + N +
         "                    if (nR > 0 && nL > 0 && xR / nR - xL / nL > 0.02f) rollP = Mathf.Clamp(rollP + 0.5f * Mathf.Atan2(sR / nR - sL / nL, xR / nR - xL / nL) * Mathf.Rad2Deg, -lim, lim);" + N +
         "                }" + N +
         "                return f;" + N),
    ]
    for a, b in tro:
        if t.count(a) != 1: return None, f"âncora {t.count(a)}x: {a.strip()[:70]!r}"
        t = t.replace(a, b)
    if "public float InclinacaoMax" not in t:   # sem a T no arquivo: o campo vem daqui (padrão 0 = limite do ChaoMundo)
        t = t.replace("        public bool PlanoPatas;", "        public float InclinacaoMax;" + N + "        public bool PlanoPatas;", 1)
    return t, ""
def liga(ancora):
    def f(t):
        ls = t.split(N); idx = [i for i, l in enumerate(ls) if ancora in l]
        if len(idx) != 1: return None, f"âncora {len(idx)}x: {ancora[:60]!r}"
        ind = ls[idx[0]][:len(ls[idx[0]]) - len(ls[idx[0]].lstrip())]
        ls.insert(idx[0] + 1, ind + "{ var apoioP = GetComponent<ApoioNoChao>(); if (apoioP != null) { apoioP.SolaMalha = true; apoioP.PlanoPatas = true; } }   // " + M_)
        return N.join(ls), ""
    return f
ALVO = {"A": ("Mundo/ApoioNoChao.cs", A),
        "G": ("Animais/GalinhasMundo.cs", liga("gameObject.AddComponent<ApoioNoChao>().Usar(anim.transform, false, 0.3f)")),
        "T": ("Animais/GatosMundo.cs", liga("gameObject.AddComponent<ApoioNoChao>().Usar(anim.transform, true, 0.45f)"))}
def md5(b): return hashlib.md5(b).hexdigest()
def arg(n): return sys.argv[sys.argv.index(n) + 1] if n in sys.argv else None
def reg(): return json.load(open(REG, encoding="utf-8")) if os.path.exists(REG) else {}
def main():
    if "--desfazer" in sys.argv:
        k = arg("--desfazer"); r = reg(); rel = ALVO[k][0]
        if k not in r: print("nada aplicado:", k); return 1
        if md5(open(os.path.join(RAIZ, rel), "rb").read()) != r[k]: print("FALHA:", rel, "mudou depois do P09"); return 1
        shutil.copyfile(os.path.join(AQUI, f"antes/PP_{k}_2026-11-26.cs"), os.path.join(RAIZ, rel)); del r[k]
        json.dump(r, open(REG, "w", encoding="utf-8")); print("devolvido", rel); return 0
    k = sys.argv[1]; rel, fn = ALVO[k]; fonte = arg("--fonte") or RAIZ; destino = arg("--copia") or RAIZ
    if destino == RAIZ:
        t_ = r"D:/Pipa Verse/Pipa-Verse/tools"
        if not (os.path.isdir(os.path.join(t_, ".trava_unity")) and os.path.isdir(os.path.join(t_, ".trava_codigo"))): print("FALHA: exige as travas"); return 1
    b = open(os.path.join(fonte, rel), "rb").read(); t = b.decode("utf-8-sig")
    if M_ in t: print("já aplicado:", k); return 0
    crlf = "\r\n" in t; novo, erro = fn(t.replace("\r\n", "\n"))
    if novo is None: print(f"FALHA {k}: {erro}"); return 1
    if crlf: novo = novo.replace("\n", "\r\n")
    dados = (b"\xef\xbb\xbf" if b.startswith(b"\xef\xbb\xbf") else b"") + novo.encode("utf-8")
    if destino == RAIZ: shutil.copyfile(os.path.join(RAIZ, rel), os.path.join(AQUI, f"antes/PP_{k}_2026-11-26.cs"))
    d = os.path.join(destino, rel); open(d, "wb").write(dados); print("gravado", d)
    if destino == RAIZ: r = reg(); r[k] = md5(dados); json.dump(r, open(REG, "w", encoding="utf-8"))
    return 0
if __name__ == "__main__": sys.exit(main())
