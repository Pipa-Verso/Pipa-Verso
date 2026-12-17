# P06 (25/11/2026), "nada flutua" — rodas do trânsito no chão (±8 mm). Regressão de 25/11 10:58: 632 de 4.896 rodas acima de 8 mm,
# pior +1,4 cm (CaminhaoBau_26, roda DE), quase só CaminhaoBau e Furgao92 (e um pouco o Hatch95).
# CAUSA (lida no .glb): o modelo tem a roda traseira ESQUERDA montada mais alta que a direita — centro y 0,3709 × 0,3579 m
# (CaminhaoBau, +1,3 cm), 0,3630 × 0,3510 (Furgao92, +1,2 cm), 0,2861 × 0,2775 (Hatch95, +0,86 cm); Fusca e Kia iguais. Com a carroceria
# nivelada pela roda mais baixa (alturaRoda), essa roda fica no ar exatamente esse tanto.
# CORREÇÃO (no Unity, sem Blender — LEI 24/11): no Motorista.Configurar, ANTES de medir o alturaRoda, cada roda cuja base (centro − raio,
# no espaço do carro) fica acima da base mais baixa desce até ela (a "suspensão" assenta as 4 rodas no mesmo plano). Só a posição da roda
# muda; o giro/esterço do VeiculoRodas (rotação local) continua igual. Também aplica a máscara do ChaoMundo no ChaoReal (aplicar_chao.py).
# Uso:  python -I aplicar_rodas.py <TrafegoCidade.cs> [--desfazer] [--ensaio]
import io, sys

ANCORA = ("            float baixo = float.MaxValue;\n"
          "            foreach (var rr in GetComponentsInChildren<Renderer>(true))\n")
NOVO = ("            // 25/11/2026 (P06, \"nada flutua\"): rodas no mesmo plano. O modelo do CaminhaoBau/Furgao92/Hatch95 tem a traseira esquerda\n"
        "            // 0,9–1,3 cm mais alta que a direita (centro no .glb): com a carroceria nivelada ela ficava no ar (até 1,4 cm medido). Cada roda\n"
        "            // cuja base (centro − raio, no espaço do carro) passa da mais baixa em mais de 2 mm desce até ela; giro e esterço não mudam.\n"
        "            NivelarRodas(vr);\n")
METODO_ANCORA = "        public void Configurar(TrafegoCidade r, TrafegoCidade.Trecho f, float s0, bool eOnibus, int semente)\n"
METODO = ("        /// <summary>25/11/2026 (P06): desce até a base da roda mais baixa cada roda montada mais alta no modelo (diferença &gt; 2 mm).</summary>\n"
          "        public static int RodasNiveladas;\n"
          "        void NivelarRodas(VeiculoRodas vr)\n"
          "        {\n"
          "            if (vr == null || vr.rodas == null || vr.rodas.Length < 2) return;\n"
          "            float ref0 = float.MaxValue;\n"
          "            foreach (var w in vr.rodas) if (w != null && w.roda != null) ref0 = Mathf.Min(ref0, transform.InverseTransformPoint(w.roda.position).y - w.raio);\n"
          "            if (ref0 == float.MaxValue) return;\n"
          "            foreach (var w in vr.rodas)\n"
          "            {\n"
          "                if (w == null || w.roda == null) continue;\n"
          "                float d = transform.InverseTransformPoint(w.roda.position).y - w.raio - ref0;\n"
          "                if (d > 0.002f && d < 0.05f) { w.roda.position -= transform.up * d; RodasNiveladas++; }\n"
          "            }\n"
          "        }\n\n")

def main():
    a = [x for x in sys.argv[1:] if not x.startswith("--")]
    if len(a) != 1: sys.exit("uso: aplicar_rodas.py <TrafegoCidade.cs> [--desfazer] [--ensaio]")
    p = a[0]; desfazer = "--desfazer" in sys.argv; ensaio = "--ensaio" in sys.argv
    raw = io.open(p, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; crlf = b"\r\n" in raw
    s = raw.decode("utf-8-sig").replace("\r\n", "\n")
    pares = [(ANCORA, NOVO + ANCORA), (METODO_ANCORA, METODO + METODO_ANCORA)]
    if desfazer: pares = [(b, a_) for a_, b in pares]
    if not desfazer and s.count("NivelarRodas(vr);") == 1: print("já aplicado: nada a fazer"); return
    if desfazer and s.count("NivelarRodas(vr);") == 0: print("já desfeito: nada a fazer"); return
    for de, para in pares:
        n = s.count(de)
        if n != 1: sys.exit(f"ÂNCORA encontrada {n} vezes (esperado 1): nada gravado — {de[:70]!r}")
        s = s.replace(de, para)
    if ensaio: print("ensaio ok: âncoras únicas, nada gravado"); return
    if crlf: s = s.replace("\n", "\r\n")
    io.open(p, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(s)
    print(("desfeito" if desfazer else "aplicado") + f" em {p}")

main()
