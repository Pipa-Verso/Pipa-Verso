# -*- coding: utf-8 -*-
"""
24/11/2026 (P10): patches REVERSÍVEIS da memória do Play, por âncora (troca de texto exata, cada âncora tem que existir 1 vez).
  A  StreamingSetores.cs  limpeza (UnloadUnusedAssets + soltar avatares sem uso) também por TEMPO (LimpezaPorTempoS, 60 s; 0 = só
     como antes, por descargas). Hoje só roda depois de 20 descargas de cena: jogador parado nunca limpa.
  C  StreamingSetores.cs  DIAGNÓSTICO desligado por padrão (DiagCargaLonge): escreve no log o motivo de toda cena de setor pedida
     a mais de 150 m do jogador (posição do jogador, da "frente", da câmera e os pinos) — para achar quem pede as cenas distantes.
  B  Missao.cs + Mundo/TesteLeve.cs (novo)  INTERRUPTOR DE TESTE desligado por padrão: com TesteLeve.RaioCriacao > 0 os empinadores
     além do raio do jogador não são criados na entrada. Desligado = o jogo de sempre.
Uso:
  python aplicar.py --conferir [--partes A,B,C] [--copia PASTA]     só diz o estado de cada âncora
  python aplicar.py --aplicar  [--partes A,B,C] [--copia PASTA]
  python aplicar.py --desfazer [--partes A,B,C] [--copia PASTA]
--copia PASTA = raiz que faz o papel de Assets/PipaVerse/Scripts (ensaio; nada do jogo é tocado).
SEM --copia grava no jogo: exige o Unity FORA do Play, tools/.trava_unity/dono.txt com "P10" e nenhum tools/.PARAR_MEMORIA; guarda
a cópia de antes em antes/<arquivo>_<data>_<hora>.cs. Código de saída: 0 ok, 2 uso, 3 recusado, 1 erro de âncora (nada gravado).
"""
import os, sys, io, shutil, datetime

RAIZ = r"D:\Pipa Verse\Pipa-Verse"
SCRIPTS = os.path.join(RAIZ, "PipaVerse-Unity63", "Assets", "PipaVerse", "Scripts")
AQUI = os.path.dirname(os.path.abspath(__file__))
SS = os.path.join("Mundo", "StreamingSetores.cs"); MI = os.path.join("Demo", "Missao.cs"); TL = os.path.join("Mundo", "TesteLeve.cs")

# (parte, arquivo, antes, depois) — "\n" vira a quebra de linha do próprio arquivo
TROCAS = [
    ("A", SS,
     "if (agora > proxLimpeza && (CenasSetores.TotalDescargas - descargasNaLimpeza >= (minimo ? 6 : 20) || limpezaPedida) && CenasSetores.EmAndamento == 0)",
     "if (agora > proxLimpeza && (CenasSetores.TotalDescargas - descargasNaLimpeza >= (minimo ? 6 : 20) || limpezaPedida || (LimpezaPorTempoS > 0f && agora - ultimaLimpeza > LimpezaPorTempoS)) && CenasSetores.EmAndamento == 0)   // P10 24/11: também por tempo"),
    ("A", SS,
     "proxLimpeza = agora + (minimo ? 20f : 45f); descargasNaLimpeza = CenasSetores.TotalDescargas; limpezaPedida = false;",
     "proxLimpeza = agora + (minimo ? 20f : 45f); descargasNaLimpeza = CenasSetores.TotalDescargas; limpezaPedida = false; ultimaLimpeza = agora; Limpezas++;   // P10"),
    ("A", SS,
     "        static bool limpezaPedida;\n",
     "        static bool limpezaPedida;\n"
     "        /// <summary>24/11/2026 (P10): a limpeza também roda por tempo — segundos desde a última (jogador parado não descarrega cena e nunca chegava às 20 descargas); 0 = só por descargas, como antes.</summary>\n"
     "        public static float LimpezaPorTempoS = 60f;\n"
     "        /// <summary>24/11/2026 (P10): limpezas feitas nesta sessão (medição).</summary>\n"
     "        public static int Limpezas;\n"
     "        float ultimaLimpeza;\n"),
    ("C", SS,
     "int nvCarregar = 2;",
     "int nvCarregar = 2; int iCarregar = -1;   // P10: diagnóstico"),
    ("C", SS,
     "{ carregar = e; dc = urg; nvCarregar = nv; }",
     "{ carregar = e; dc = urg; nvCarregar = nv; iCarregar = i; }"),
    ("C", SS,
     "            if (carregar != null) CenasSetores.Carregar(carregar, nvCarregar == 0 ? 200 : nvCarregar == 1 ? 100 : 50);",
     "            if (DiagCargaLonge && iCarregar >= 0 && DistCaixa(idxCaixa[iCarregar], p) > 150f && !CenasSetores.Ocupada(carregar))   // P10 24/11: quem pede cena longe do jogador?\n"
     "                Debug.Log($\"[Setores] carga LONGE {carregar} (nível {nvCarregar}): jogador {p} a {DistCaixa(idxCaixa[iCarregar], p):F0} m; frente {fr} a {DistCaixa(idxCaixa[iCarregar], fr):F0} m; câmera {pc} a {Mathf.Sqrt(idxCaixa[iCarregar].SqrDistance(pc)):F0} m; pinos {pinos.Count}{(pinos.Count > 0 ? \" (1º em \" + pinos[0].p + \" raio \" + pinos[0].raio + \" de \" + pinos[0].dono + \")\" : \"\")}; visão {visao:F0} m, médio {medio:F0} m, longe {longe:F0} m\");\n"
     "            if (carregar != null) CenasSetores.Carregar(carregar, nvCarregar == 0 ? 200 : nvCarregar == 1 ? 100 : 50);"),
    ("C", SS,
     "        static bool limpezaPedida;\n",
     "        /// <summary>24/11/2026 (P10): diagnóstico (desligado): escreve no log o motivo de toda cena pedida a mais de 150 m do jogador.</summary>\n"
     "        public static bool DiagCargaLonge = false;\n"
     "        static bool limpezaPedida;\n"),
    ("B", MI,
     "                var mj = criancas[i % criancas.Length];",
     "                if (PipaVerse.Mundo.TesteLeve.ForaDoRaio(pos)) return;   // P10 24/11: interruptor de TESTE (desligado = cria todos, como sempre)\n"
     "                var mj = criancas[i % criancas.Length];"),
]


def ler(p):
    with io.open(p, encoding="utf-8-sig", newline="") as h: t = h.read()
    with open(p, "rb") as h: bom = h.read(3) == b"\xef\xbb\xbf"
    return t, bom, ("\r\n" if "\r\n" in t else "\n")


def gravar(p, t, bom):
    with io.open(p, "w", encoding="utf-8-sig" if bom else "utf-8", newline="") as h: h.write(t)


def main():
    a = sys.argv[1:]
    modos = [m for m in ("--conferir", "--aplicar", "--desfazer") if m in a]
    if len(modos) != 1: print(__doc__); return 2
    modo = modos[0]
    partes = set((a[a.index("--partes") + 1] if "--partes" in a else "A,B,C").upper().split(","))
    if not partes <= {"A", "B", "C"}: print("partes: A, B, C"); return 2
    copia = os.path.abspath(a[a.index("--copia") + 1]) if "--copia" in a else None
    base = copia or SCRIPTS
    if not copia and modo != "--conferir":
        if os.path.exists(os.path.join(RAIZ, "tools", ".PARAR_MEMORIA")): print("RECUSADO: tools/.PARAR_MEMORIA existe"); return 3
        dono = os.path.join(RAIZ, "tools", ".trava_unity", "dono.txt")
        if not os.path.exists(dono) or "P10" not in io.open(dono, encoding="utf-8", errors="replace").read():
            print("RECUSADO: gravar no jogo exige tools/.trava_unity/dono.txt com P10 (a trava é de outro ou está livre)"); return 3
    arquivos = {}
    for parte, rel, antes, depois in TROCAS:
        if parte in partes and rel not in arquivos: arquivos[rel] = ler(os.path.join(base, rel))
    novo = {rel: v[0] for rel, v in arquivos.items()}
    erro = False
    ordem = TROCAS if modo != "--desfazer" else list(reversed(TROCAS))
    for parte, rel, antes, depois in ordem:
        if parte not in partes: continue
        nl = arquivos[rel][2]; x, y = antes.replace("\n", nl), depois.replace("\n", nl)
        de, para = (x, y) if modo != "--desfazer" else (y, x)
        t = novo[rel]; n_de = t.count(de)
        # "já aplicado": o texto novo está lá (o novo contém o antigo, por isso conta-se o novo primeiro)
        ja = t.count(y) >= 1
        if modo == "--conferir":
            print("  %s %-28s %s" % (parte, rel.replace("\\", "/"), "APLICADO" if ja else ("pronto para aplicar" if t.count(x) == 1 else "ÂNCORA NÃO ACHADA (%d)" % t.count(x))))
            continue
        if modo == "--aplicar" and ja: print("  %s %s: já aplicado — RECUSADO" % (parte, rel)); erro = True; continue
        if n_de != 1: print("  %s %s: âncora achada %d vezes (precisa 1): %s" % (parte, rel, n_de, de[:70].replace("\r", "").replace("\n", " "))); erro = True; continue
        novo[rel] = t.replace(de, para)
    if modo == "--conferir":
        if "B" in partes: print("  B %-28s %s" % (TL.replace("\\", "/"), "existe" if os.path.exists(os.path.join(base, TL)) else "não existe"))
        return 0
    if erro: print("NADA GRAVADO"); return 3 if modo == "--aplicar" and any(True for _ in ()) else 1
    carimbo = datetime.datetime.now().strftime("%Y-%m-%d_%H%M%S")
    for rel, t in novo.items():
        p = os.path.join(base, rel)
        if t == arquivos[rel][0]: continue
        if not copia:
            os.makedirs(os.path.join(AQUI, "antes"), exist_ok=True)
            shutil.copy2(p, os.path.join(AQUI, "antes", "%s_%s_%s.cs" % (os.path.basename(rel)[:-3], carimbo, modo.strip("-"))))
        gravar(p, t, arquivos[rel][1]); print("  gravado %s" % p)
    if "B" in partes:
        dst = os.path.join(base, TL)
        if modo == "--aplicar":
            os.makedirs(os.path.dirname(dst), exist_ok=True); shutil.copyfile(os.path.join(AQUI, "patches", "TesteLeve.cs"), dst); print("  criado %s" % dst)
        else:
            for f in (dst, dst + ".meta"):
                if os.path.exists(f): os.remove(f); print("  apagado %s" % f)
    print("%s partes %s: OK" % (modo, ",".join(sorted(partes))))
    return 0


if __name__ == "__main__":
    sys.exit(main())
