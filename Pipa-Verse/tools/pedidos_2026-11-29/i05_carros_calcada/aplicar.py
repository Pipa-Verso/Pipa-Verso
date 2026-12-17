# -*- coding: utf-8 -*-
# i05b (lote de 29/11/2026; decisão do Eduardo em 30/11: "Apagar os estacionados") — NENHUM carro estacionado no jogo: o PovoarCidade
# não cria nenhum (apagado, não escondido) e o carro do TRÂNSITO passa a ver poste do mapa como obstáculo (TrafegoCidade.DoMapa).
# Os 6 carro_* salvos na cena fonte saem pelo script de editor i05_apagar_cena.cs. Ver PROVA.txt.
#
# USO (um modo, sempre; sem modo, com dois modos ou argumento desconhecido NADA é gravado):
#    python aplicar.py --conferir              SÓ LEITURA: cada âncora bate 1 vez? md5 de antes/depois
#    python aplicar.py --aplicar               GRAVA (exige tools/.trava_unity/dono.txt com "i05" e o Unity FECHADO)
#    python aplicar.py --desfazer              devolve o .cs idêntico (md5) pela cópia em antes/
#    (qualquer um) --copia PASTA               trabalha em PASTA\<nome>.cs (cópia para compilar), sem tocar no projeto;
#                                              a trava só é conferida se existir PASTA\dono.txt
import os, sys, io, json, hashlib, subprocess

RAIZ = r"D:\Pipa Verse\Pipa-Verse"; AQUI = os.path.dirname(os.path.abspath(__file__))
SCR = os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse\Scripts")
TAREFA = "i05"; MARCA = "(i05"
MD5_PARTIDA = {r"Mundo\PovoarCidade.cs": "66977e90c5b6aaede347bb2614e48ce2", r"Trafego\TrafegoCidade.cs": "468d20fc7577c8dfd51b8ecf68d85e6c"}
USO = """uso: python aplicar.py --conferir | --aplicar | --desfazer   [--copia PASTA]
Sem modo, com dois modos ou com argumento desconhecido, NADA é gravado."""

PATCHES = {
    r"Mundo\PovoarCidade.cs": [
        ("nenhum carro estacionado é criado (o sorteio fica igual)",
         "                GameObject c;\n"
         "                if (m.prefab != null) c = Object.Instantiate(m.prefab, raiz);\n"
         "                else\n"
         "                {\n"
         "                    // 12/11/2026 (o12c): só o lugar; o modelo vem do EstacionadosPerto quando o jogador chega perto\n"
         "                    c = new GameObject(); c.transform.SetParent(raiz, false);\n"
         "                    var ce = c.AddComponent<CarroEstacionado>(); ce.modelo = m.nome;\n"
         "                    EstacionadosPerto.Registrar(ce);\n"
         "                }\n"
         "                c.name = \"carro_\" + b.nome + \"_\" + n;\n"
         "                c.transform.SetPositionAndRotation(pos, rot * m.paraZ);\n"
         "                postos.Add(pos);\n",
         "                // 30/11/2026 (i05b, decisão do Eduardo: \"Apagar os estacionados\"): NENHUM carro estacionado é criado (nem lugar, nem\n"
         "                // modelo: tirar = apagar). O sorteio acima continua inteiro e na mesma ordem (mesmos Random.value/Range), para que os\n"
         "                // moradores sorteados depois saiam nos MESMOS lugares de antes; só não nasce o objeto. Sem nenhum CarroEstacionado, o\n"
         "                // EstacionadosPerto não é posto e o VagasEstacionados nunca é chamado.\n"
         "                postos.Add(pos);\n"),
        ("log do Povoar",
         "            Debug.Log($\"[Povoar] {nm} moradores, {nc} carros em {Time.realtimeSinceStartup - t0:F1}s\");\n",
         "            Debug.Log($\"[Povoar] {nm} moradores, 0 carros estacionados (i05b: apagados; {nc} sorteios sem criar) em {Time.realtimeSinceStartup - t0:F1}s\");\n"),
    ],
    r"Trafego\TrafegoCidade.cs": [
        ("DoMapa: poste é obstáculo",
         "        static bool DoMapa(Collider k) { var r = k.transform.root; return r.name == \"ReeloCityBairros\" || r.GetComponent<PipaVerse.Mundo.SetorConteudo>() != null; }\n",
         "        // 29/11/2026 (i05, Eduardo: \"tem um entrando dentro do poste\"): POSTE do mapa nunca é \"estrutura do chão\". Antes todo colisor do mapa\n"
         "        // era ignorado na própria faixa (Ocupado com off < 0,3) e sempre no passo do carro (BateParado): o carro do trânsito atravessava\n"
         "        // os 8 postes que ficam a < 1,15 m do eixo de uma faixa/conversão (i05/postes_atuais.txt). Agora o poste conta: o carro contorna\n"
         "        // (pela faixa ao lado/contramão livre, como faz com o estacionado) ou para atrás dele; guarda-corpo, asfalto e calçada continuam ignorados.\n"
         "        static bool DoMapa(Collider k) { var r = k.transform.root; return (r.name == \"ReeloCityBairros\" || r.GetComponent<PipaVerse.Mundo.SetorConteudo>() != null) && !Poste(k); }\n"
         "        /// <summary>29/11/2026 (i05): colisor de poste (Poste_RE_*, PosteRE_*, Poste_rua_*, Poste_*_colisor do núcleo) ou filho de um (até 2 níveis).</summary>\n"
         "        static bool Poste(Collider k)\n"
         "        {\n"
         "            var t = k.transform;\n"
         "            for (int i = 0; i < 3 && t != null; i++, t = t.parent)\n"
         "                if (t.name.StartsWith(\"Poste\", System.StringComparison.OrdinalIgnoreCase)) return true;\n"
         "            return false;\n"
         "        }\n"),
    ],
}


def _modo(args):
    modos = []; copia = None; i = 0
    while i < len(args):
        a = args[i]
        if a == "--copia":
            if i + 1 >= len(args) or args[i + 1].startswith("--") or copia is not None: return None
            copia = args[i + 1]; i += 2; continue
        if a in ("--conferir", "--aplicar", "--desfazer"): modos.append(a); i += 1; continue
        return None
    return (modos[0], copia) if len(modos) == 1 else None


_m = _modo(sys.argv[1:])
if _m is None: print(USO); sys.exit(2)
MODO, COPIA = _m
if COPIA:
    COPIA = os.path.abspath(COPIA); baixo = COPIA.lower()
    if "pipaverse-unity63" in baixo or "pipaverse-web" in baixo:
        print("RECUSADO: --copia não pode apontar para o projeto do Unity nem o PipaVerse-Web."); sys.exit(3)
    ARQ = {k: os.path.join(COPIA, os.path.basename(k)) for k in PATCHES}
    TRAVA = os.path.join(COPIA, "dono.txt"); ANTES = os.path.join(COPIA, "antes_i05")
else:
    ARQ = {k: os.path.join(SCR, k) for k in PATCHES}
    TRAVA = os.path.join(RAIZ, r"tools\.trava_unity\dono.txt"); ANTES = os.path.join(AQUI, "antes")
REG = os.path.join(ANTES, "md5.json")


def md5b(b): return hashlib.md5(b).hexdigest()
def guarda(k): return os.path.join(ANTES, os.path.basename(k)[:-3] + "_2026-11-30_antes_i05b.cs")


def exigir_trava():
    if COPIA and not os.path.exists(TRAVA): return
    dono = io.open(TRAVA, encoding="utf-8", errors="replace").read() if os.path.exists(TRAVA) else None
    if dono is None or TAREFA.lower() not in dono.lower():
        print("RECUSADO: sem a trava do Unity desta tarefa (%s %s). Nada foi gravado." % (TRAVA, "não existe" if dono is None else "é de: " + dono.strip()[:80])); sys.exit(3)
    if not COPIA:
        r = subprocess.run(["tasklist", "/FI", "IMAGENAME eq Unity.exe"], capture_output=True, text=True, errors="replace")
        if "Unity.exe" in r.stdout: print("RECUSADO: o Unity está aberto (feche antes de gravar .cs). Nada foi gravado."); sys.exit(3)


def novo(k, bruto):
    bom = bruto.startswith(b"\xef\xbb\xbf"); s = bruto.decode("utf-8-sig")
    if MARCA in s: return None, ["%s JÁ tem o patch i05" % os.path.basename(k)]
    if md5b(bruto) != MD5_PARTIDA[k]:
        return None, ["%s mudou desde a preparação (md5 %s, esperado %s): outra tarefa mexeu; refazer o patch" % (os.path.basename(k), md5b(bruto), MD5_PARTIDA[k])]
    ruins = []
    for rot, a, d in PATCHES[k]:
        achou = False
        for fim in ("\r\n", "\n"):
            aa = a.replace("\n", fim); n = s.count(aa)
            if n == 1: s = s.replace(aa, d.replace("\n", fim)); achou = True; break
            if n > 1: ruins.append("%s (%s): âncora aparece %d vezes" % (rot, os.path.basename(k), n)); achou = True; break
        if not achou: ruins.append("%s (%s): âncora não encontrada" % (rot, os.path.basename(k)))
    return ((b"\xef\xbb\xbf" if bom else b"") + s.encode("utf-8")), ruins


def main():
    for k in ARQ:
        if not os.path.exists(ARQ[k]): print("RECUSADO: não existe " + ARQ[k]); sys.exit(3)
    brutos = {k: io.open(ARQ[k], "rb").read() for k in ARQ}
    if MODO == "--desfazer":
        exigir_trava()
        if not os.path.exists(REG): print("RECUSADO: nada a desfazer (sem %s)." % REG); sys.exit(3)
        r = json.load(io.open(REG, encoding="utf-8")); fazer = []
        for k in ARQ:
            m = md5b(brutos[k])
            if m == r[k]["antes"]: print("já está como antes: " + ARQ[k]); continue
            if m != r[k]["depois"]: print("RECUSADO (tudo ou nada): %s mudou depois do --aplicar (md5 %s). Nada foi gravado." % (ARQ[k], m)); sys.exit(3)
            if md5b(io.open(guarda(k), "rb").read()) != r[k]["antes"]: print("RECUSADO: cópia de antes de %s não confere." % ARQ[k]); sys.exit(3)
            fazer.append(k)
        for k in fazer:
            io.open(ARQ[k], "wb").write(io.open(guarda(k), "rb").read()); print("desfeito %s -> md5 %s" % (ARQ[k], md5b(io.open(ARQ[k], "rb").read())))
        return
    out = {}; ruins = []
    for k in ARQ:
        b, rr = novo(k, brutos[k]); ruins += rr; out[k] = b
    if ruins:
        for x in ruins: print("NAO BATE: " + x)
        print("Nada foi gravado."); sys.exit(3)
    if MODO == "--conferir":
        print("ok: as %d âncoras batem 1 vez cada (nada gravado)" % sum(len(v) for v in PATCHES.values()))
        for k in ARQ: print("   md5 %s -> ficaria %s  %s" % (md5b(brutos[k]), md5b(out[k]), ARQ[k]))
        return
    exigir_trava()
    os.makedirs(ANTES, exist_ok=True); reg = {}
    for k in ARQ:
        io.open(guarda(k), "wb").write(brutos[k])
        reg[k] = {"arquivo": ARQ[k], "antes": md5b(brutos[k]), "depois": md5b(out[k])}
    json.dump(reg, io.open(REG, "w", encoding="utf-8"), indent=1, ensure_ascii=False)
    for k in ARQ:
        io.open(ARQ[k], "wb").write(out[k]); print("gravado %s md5 %s (antes %s)" % (ARQ[k], md5b(out[k]), reg[k]["antes"]))


if __name__ == "__main__":
    main()
