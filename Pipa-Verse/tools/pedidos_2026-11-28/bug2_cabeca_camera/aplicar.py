# -*- coding: utf-8 -*-
"""BUG2 (28/11/2026) — cabeça do jogador escondida de verdade na foto/carretel do Prólogo (aplicador blindado).
Trocas em TROCAS: cada (arquivo, texto antigo, texto novo) tem de casar EXATAMENTE 1 vez e o arquivo tem de ter o md5 de
partida (MD5_PARTIDA = b18, e4fb1c5c3), senão nada é gravado.
Modos: --conferir (não grava) | --aplicar (tools/.trava_unity/dono.txt com "BUG2" + Unity FECHADO) | --desfazer |
       --copia PASTA (raiz de uma cópia do projeto Unity, com Assets/ dentro; o antes fica em PASTA/_bug2_antes).
Sem modo = não grava nada (código 2)."""
import sys, os, json, hashlib, subprocess, shutil, io
AQUI = os.path.dirname(os.path.abspath(__file__))
try: sys.stdout.reconfigure(encoding="utf-8")
except Exception: pass
REPO = os.path.abspath(os.path.join(AQUI, "..", "..", ".."))
UNITY = os.path.join(REPO, "PipaVerse-Unity63")
TAREFA = "BUG2"
md5 = lambda b: hashlib.md5(b).hexdigest()
AV = "Assets/PipaVerse/Scripts/Avatar/AvatarJogador.cs"
JG = "Assets/PipaVerse/Scripts/Jogo.cs"
MD5_PARTIDA = {AV: "d9cb443123c5e7565d4c575bccc6aba6", JG: "6a30dc85dc0847afb5939d718fbcb243"}

TROCAS = [
    (AV,
     "        readonly List<UnityEngine.Rendering.ShadowCastingMode> sombraAntes = new List<UnityEngine.Rendering.ShadowCastingMode>();\n",
     "        readonly List<UnityEngine.Rendering.ShadowCastingMode> sombraAntes = new List<UnityEngine.Rendering.ShadowCastingMode>();\n"
     "        // BUG2 (28/11/2026): peças da cabeça que OUTRO sistema já tinha escondido (forceRenderingOff — o Prólogo na foto/carretel)\n"
     "        // quando esta escondeu; se ele as soltar com a cabeça ainda escondida aqui, passam a ser escondidas por esta.\n"
     "        readonly List<Renderer> cabecaAlheia = new List<Renderer>();\n"),
    (AV,
     "            if (esconder == CabecaEscondida && (!esconder || Raiz != null)) return;\n"
     "            if (!esconder || Raiz == null)\n"
     "            {\n"
     "                for (int i = 0; i < cabecaOculta.Count; i++) if (cabecaOculta[i] != null) cabecaOculta[i].forceRenderingOff = false;   // T04 (26/11)\n"
     "                cabecaOculta.Clear(); sombraAntes.Clear(); CabecaEscondida = false;\n",
     "            if (esconder && CabecaEscondida && Raiz != null)\n"
     "            {\n"
     "                // BUG2: o outro sistema soltou a peça (forceRenderingOff = false) e a 1ª pessoa continua: agora é minha\n"
     "                for (int i = cabecaAlheia.Count - 1; i >= 0; i--)\n"
     "                {\n"
     "                    var ra = cabecaAlheia[i];\n"
     "                    if (ra == null) { cabecaAlheia.RemoveAt(i); continue; }\n"
     "                    if (ra.forceRenderingOff) continue;\n"
     "                    ra.forceRenderingOff = true; cabecaOculta.Add(ra); sombraAntes.Add(ra.shadowCastingMode); cabecaAlheia.RemoveAt(i);\n"
     "                }\n"
     "                return;\n"
     "            }\n"
     "            if (esconder == CabecaEscondida && (!esconder || Raiz != null)) return;\n"
     "            if (!esconder || Raiz == null)\n"
     "            {\n"
     "                for (int i = 0; i < cabecaOculta.Count; i++) if (cabecaOculta[i] != null) cabecaOculta[i].forceRenderingOff = false;   // T04 (26/11)\n"
     "                cabecaOculta.Clear(); sombraAntes.Clear(); cabecaAlheia.Clear(); CabecaEscondida = false;\n"),
    (AV,
     "            if (cabeca == null) return;\n"
     "            CabecaEscondida = true;\n",
     "            if (cabeca == null) return;\n"
     "            // BUG2 (28/11/2026): limites para as peças grandes da cabeça (cabelo comprido, chapéu, WardrobeGear_* do catálogo)\n"
     "            var quadril = AnimatorVisivel.GetBoneTransform(HumanBodyBones.Hips);\n"
     "            var pescoco = AnimatorVisivel.GetBoneTransform(HumanBodyBones.Neck);\n"
     "            float yQuadril = quadril != null ? quadril.position.y : cabeca.position.y - 0.5f;\n"
     "            float yPescoco = pescoco != null ? pescoco.position.y : cabeca.position.y - 0.08f;\n"
     "            CabecaEscondida = true;\n"),
    (AV,
     "                if (r == null || r.forceRenderingOff) continue;   // T04: já escondido por outro sistema — não é meu para devolver\n",
     "                if (r == null) continue;\n"),
    (AV,
     "                bool naCabeca = (b.center - cabeca.position).sqrMagnitude < 0.25f * 0.25f && b.extents.y < 0.25f;\n",
     "                bool naCabeca = (b.center - cabeca.position).sqrMagnitude < 0.25f * 0.25f && b.extents.y < 0.25f;\n"
     "                // BUG2: cabelo/chapéu com extents.y ≥ 0,25 — a caixa contém o osso da cabeça (5 cm de folga) e não desce abaixo do\n"
     "                // quadril (malha de corpo inteiro e roupa do tronco ficam de fora)\n"
     "                if (!naCabeca) { var bf = b; bf.Expand(0.10f); naCabeca = bf.Contains(cabeca.position) && b.min.y > yQuadril; }\n"
     "                // BUG2: peça do catálogo (WardrobeGear_*: cabelo, boné, óculos...) só se o centro está acima do pescoço\n"
     "                if (!naCabeca && b.center.y > yPescoco && r.name.StartsWith(\"WardrobeGear\", System.StringComparison.OrdinalIgnoreCase)) naCabeca = true;\n"),
    (AV,
     "                if (!naCabeca) continue;\n"
     "                cabecaOculta.Add(r); sombraAntes.Add(r.shadowCastingMode);\n",
     "                if (!naCabeca) continue;\n"
     "                // T04: já escondido por outro sistema — não é meu para devolver; BUG2: guardo para assumir quando ele soltar\n"
     "                if (r.forceRenderingOff) { cabecaAlheia.Add(r); continue; }\n"
     "                cabecaOculta.Add(r); sombraAntes.Add(r.shadowCastingMode);\n"),
    (AV,
     "            cabecaOculta.Clear(); sombraAntes.Clear(); CabecaEscondida = false; medirEm = 0;\n",
     "            cabecaOculta.Clear(); sombraAntes.Clear(); cabecaAlheia.Clear(); CabecaEscondida = false; medirEm = 0;\n"),
    (AV,
     "            cabecaOculta.Clear(); sombraAntes.Clear(); CabecaEscondida = false;   // 03/11/2026: avatar novo",
     "            cabecaOculta.Clear(); sombraAntes.Clear(); cabecaAlheia.Clear(); CabecaEscondida = false;   // 03/11/2026: avatar novo"),
    (AV,
     "            if (CabecaEscondida) { cabecaOculta.Clear(); sombraAntes.Clear(); CabecaEscondida = false; EsconderCabeca(true); }\n",
     "            // BUG2: devolve as peças velhas antes de medir de novo (o T04 limpava sem devolver e elas ficavam escondidas para sempre)\n"
     "            if (CabecaEscondida) { EsconderCabeca(false); EsconderCabeca(true); }\n"),
    (JG,
     "                avatarJogador.EsconderCabeca(!corpoVisivel);\n",
     "                // BUG2 (28/11/2026): segurando a foto / girando o carretel do Prólogo (CorpoNaFoto) o corpo aparece, mas a câmera está\n"
     "                // nos olhos — a cabeça continua escondida (antes voltava, e o Prólogo, que pula o que já está escondido, não a pegava)\n"
     "                avatarJogador.EsconderCabeca(!corpoVisivel || CorpoNaFoto);\n"),
]


def ler(p): return io.open(p, "rb").read()


def calcular(raiz):
    out, erros, por = {}, [], {}
    for rel, velho, novo in TROCAS: por.setdefault(rel, []).append((velho, novo))
    for rel, lista in por.items():
        p = os.path.join(raiz, rel)
        if not os.path.exists(p): erros.append("falta o arquivo: " + rel); continue
        b0 = ler(p)
        if md5(b0) != MD5_PARTIDA[rel]: erros.append("%s: md5 %s diferente do de partida %s (arquivo mudou depois da b18)" % (rel, md5(b0), MD5_PARTIDA[rel])); continue
        bom = b0.startswith(b"\xef\xbb\xbf"); crlf = b"\r\n" in b0
        t = (b0[3:] if bom else b0).decode("utf-8").replace("\r\n", "\n")
        for i, (velho, novo) in enumerate(lista):
            n = t.count(velho)
            if n != 1: erros.append("%s troca %d: casou %d vezes (tem de ser 1): %r" % (rel, i + 1, n, velho[:90])); continue
            t = t.replace(velho, novo)
        if crlf: t = t.replace("\n", "\r\n")
        out[rel] = (b0, (b"\xef\xbb\xbf" if bom else b"") + t.encode("utf-8"))
    return out, erros


def unity_aberto():
    r = subprocess.run(["tasklist", "/FI", "IMAGENAME eq Unity.exe"], capture_output=True, text=True)
    return "Unity.exe" in r.stdout


def desfazer(raiz, antes):
    pj = os.path.join(antes, "md5.json")
    if not os.path.exists(pj): print("nada a desfazer (sem %s)" % pj); return 0
    reg = json.load(io.open(pj, encoding="utf-8")); ruim = 0
    for rel, e in reg.items():
        alvo = os.path.join(raiz, rel); atual = md5(ler(alvo)) if os.path.exists(alvo) else None
        if atual == e["antes"]: print("já está como antes:", rel); continue
        if atual != e["depois"]: print("ATENÇÃO: %s mudou depois do BUG2 (md5 %s) — não desfaço" % (rel, atual)); ruim += 1; continue
        shutil.copyfile(os.path.join(antes, rel.replace("/", "__")), alvo); print("desfeito:", rel)
    if not ruim: os.replace(pj, os.path.join(antes, "md5_desfeito.json"))
    return ruim


def main():
    a = sys.argv[1:]; copia = None
    if "--copia" in a:
        k = a.index("--copia")
        if k + 1 >= len(a): print(__doc__); sys.exit(2)
        copia = os.path.abspath(a[k + 1]); a = a[:k] + a[k + 2:]
    if len(a) != 1 or a[0] not in ("--conferir", "--aplicar", "--desfazer"): print(__doc__); sys.exit(2)
    modo = a[0]; raiz = copia or UNITY
    antes = os.path.join(copia, "_bug2_antes") if copia else os.path.join(AQUI, "antes")
    if modo == "--desfazer":
        if not copia and unity_aberto(): print("RECUSADO: Unity.exe aberto — feche o editor"); sys.exit(3)
        sys.exit(1 if desfazer(raiz, antes) else 0)
    if modo == "--aplicar":
        if os.path.exists(os.path.join(antes, "md5.json")): print("RECUSADO: já aplicado (md5.json existe) — rode --desfazer antes"); sys.exit(3)
        if not copia:
            dono = os.path.join(REPO, "tools", ".trava_unity", "dono.txt")
            if not os.path.exists(dono) or TAREFA not in io.open(dono, encoding="utf-8", errors="ignore").read():
                print("RECUSADO: tools/.trava_unity/dono.txt não existe ou não contém '%s'" % TAREFA); sys.exit(3)
            if unity_aberto(): print("RECUSADO: Unity.exe aberto — feche o editor"); sys.exit(3)
    out, erros = calcular(raiz)
    for rel in sorted(out): print("EDITA  %s  md5 %s -> %s" % (rel, md5(out[rel][0]), md5(out[rel][1])))
    print("%d arquivos, %d trocas" % (len(out), len(TROCAS)))
    if erros:
        for e in erros: print("ERRO:", e)
        print("RECUSADO: %d erro(s) — nada gravado" % len(erros)); sys.exit(1)
    if modo == "--conferir": print("(conferir: nada gravado)"); return
    os.makedirs(antes, exist_ok=True); reg = {}
    for rel, (b0, b1) in out.items():
        io.open(os.path.join(antes, rel.replace("/", "__")), "wb").write(b0)
        reg[rel] = {"antes": md5(b0), "depois": md5(b1)}
    for rel, (b0, b1) in out.items(): io.open(os.path.join(raiz, rel), "wb").write(b1)
    json.dump(reg, io.open(os.path.join(antes, "md5.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False)
    print("APLICADO em %s. Desfazer: python aplicar.py --desfazer%s" % (raiz, " --copia " + copia if copia else ""))


if __name__ == "__main__":
    main()
