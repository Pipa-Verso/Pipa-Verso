# -*- coding: utf-8 -*-
# T26 b24_escada_import (24/11/2026) — O COLISOR DAS ESCADAS DE MÃO DESENHADAS PASSA A NASCER NA IMPORTAÇÃO DO MAPA.
# Patch pequeno (2 trechos) de tools/ue/rs/importar_reelo.cs — o importador que CRIA as Casa_<grupo>_EscadaMao_<id> da cena fonte
# (ReeloCityBairros/Bairro_Vila/Vila_Casas). Hoje elas nascem sem colisor porque importar_reelo.cs:16 põe "escadamao" na lista
# SEM_COLISAO e a linha :147 só conta "sem colisor". (tools/ue/rs/importar_mapa.cs:102 é o importador ANTIGO, da raiz CenarioBlender,
# que o integrar_reelo.cs:21 apaga e cujo mapa.bin nem existe mais: não é ele que faz as escadas da fonte de hoje.)
#
# Com o patch, depois de criar todos os objetos, o importador põe em cada escada desenhada os MESMOS 2 BoxCollider "T26_ColisorEscada"
# do b20_escada, com o MESMO critério de recusa. Nada é redigitado: as constantes, as funções MenorLod/Avanco/CamadaDaParede/Caixa e
# as 5 recusas são COPIADAS, na hora do --aplicar, do arquivo b20_escada/t26_escada_colisor.cs (cada trecho tem de existir 1 vez lá;
# o md5 do b20 usado fica no registro). As caixas "lateral" da escada de agarrar (EscadasMaoImportar.cs:59-67) não são tocadas.
#
# USO (sem modo, ou com argumento desconhecido, NADA é gravado):
#    python aplicar.py --conferir              SÓ LEITURA: cada âncora bate 1 vez? mostra os md5 (antes e o que ficaria)
#    python aplicar.py --aplicar               GRAVA tools/ue/rs/importar_reelo.cs (exige tools/.trava_unity/dono.txt com "T26" ou "RODADA")
#    python aplicar.py --desfazer              devolve idêntico (md5) o arquivo de antes; recusa se o arquivo mudou depois do --aplicar
#    (qualquer um) --copia PASTA               trabalha em PASTA\importar_reelo.cs, sem tocar no projeto; sem trava, a não ser que exista
#                                              PASTA\dono.txt (aí a trava é conferida nele). A cópia de antes fica em PASTA\antes_b24.
# Códigos de saída: 0 feito / 1 --conferir achou âncora que não bate / 2 uso errado / 3 recusa (trava, âncora, arquivo mudou).
import os, sys, io, json, hashlib

RAIZ = r"D:\Pipa Verse\Pipa-Verse"; AQUI = os.path.dirname(os.path.abspath(__file__))
B20 = os.path.join(RAIZ, r"tools\pedidos_2026-11-22\t26_pipa_parede\b20_escada\t26_escada_colisor.cs")
NOME_ALVO = "importar_reelo.cs"
USO = """uso (um modo, sempre):
    python aplicar.py --conferir | --aplicar | --desfazer   [--copia PASTA]
Sem modo, com dois modos ou com argumento desconhecido (--help, erro de digitação), NADA é gravado."""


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
    COPIA = os.path.abspath(COPIA); baixo = COPIA.lower().replace("/", "\\")
    if "pipaverse-unity63" in baixo or "pipaverse-web" in baixo or baixo.startswith(os.path.join(RAIZ, "tools", "ue").lower()):
        print("RECUSADO: --copia não pode apontar para o projeto do Unity, o PipaVerse-Web nem tools\\ue."); sys.exit(3)
    ALVO = os.path.join(COPIA, NOME_ALVO); TRAVA = os.path.join(COPIA, "dono.txt"); ANTES = os.path.join(COPIA, "antes_b24")
else:
    ALVO = os.path.join(RAIZ, "tools", "ue", "rs", NOME_ALVO); TRAVA = os.path.join(RAIZ, r"tools\.trava_unity\dono.txt"); ANTES = os.path.join(AQUI, "antes")
GUARDA = os.path.join(ANTES, "importar_reelo_2026-11-24_antes_b24.cs"); REG = os.path.join(ANTES, "b24_md5.json")
MARCA = "T26Escada"

# ---------------------------------------------------------------- o que vem do b20_escada (copiado, nunca redigitado)
# linhas inteiras, achadas pelo começo (cada uma 1 vez)
B20_LINHAS = ['  const string NOME = ', '  const float SAPATA = ', '  const float MEIA_LATERAL = ', '  const float TOL = ',
              '  static readonly System.Text.RegularExpressions.Regex RX = ']
# blocos (começo incluído, fim excluído; cada âncora 1 vez)
B20_BLOCOS = [
    ("MenorLod + Avanco + CamadaDaParede", '  /// <summary>MeshFilter do menor LOD que tem malha', '  /// <summary>Copia a cena e o .meta para pasta/'),
    ("Caixa", '  /// <summary>Cria uma caixa atrás da lateral do lado s', '  public static string Run() {\n'),
]
B20_CRITERIO = ('            var n = e.Normal; var tg = new Vector3(e.nz, 0f, -e.nx);\n', '            if (porque != null) { recusadas++;')

# ---------------------------------------------------------------- o que é novo (só a cola: laço sobre os objetos recém-criados)
COLA = r'''    // ================================================================ 24/11/2026 T26 b24_escada_import
    // Colisor das escadas de mão DESENHADAS (Casa_<grupo>_EscadaMao_<id>): 2 BoxCollider "T26_ColisorEscada", um atrás de cada lateral,
    // cobrindo as mãos-francesas que prendem a escada à parede (a rabiola entrou 11 mm numa delas, escada 4027). A escada continua em
    // SEM_COLISAO (sem MeshCollider: degraus sólidos atrapalhariam a subida). Constantes, funções e critério de recusa COPIADOS de
    // tools/pedidos_2026-11-22/t26_pipa_parede/b20_escada/t26_escada_colisor.cs (md5 @@MD5B20@@) por b24_escada_import/aplicar.py —
    // para mudar a geometria, mudar LÁ e reaplicar. As caixas "lateral" de EscadasMaoImportar.cs:59-67 não são tocadas.
    static class T26Escada {
@@LINHAS@@
@@BLOCOS@@
      /// <summary>As 5 recusas do b20_escada ("o desenho está onde o plano diz?"). Devolve o motivo ou null; completa a linha do relatório.</summary>
      static string Recusa(Transform t, PipaVerse.EscadaMaoDef e, MeshFilter mf, int id, ref string linha) {
@@CRITERIO@@
        return porque;
      }

      /// <summary>Chamado pelo importador depois de criar TODOS os objetos (as paredes já têm colisor): põe as 2 caixas em cada escada
      /// desenhada que passa no critério e escreve o resumo no log. O plano é Resources/escadas_mao.json (PipaVerse.EscadasMao.Todas).</summary>
      internal static void Aplicar(IEnumerable<GameObject> criados, System.Text.StringBuilder log) {
        var plano = new Dictionary<int, PipaVerse.EscadaMaoDef>(); foreach (var e0 in PipaVerse.EscadasMao.Todas) plano[e0.id] = e0;
        Physics.SyncTransforms();
        int total = 0, ganhou = 0, recusadas = 0, semPlano = 0, semMalha = 0, outroColisor = 0, semParede = 0; var det = new System.Text.StringBuilder();
        foreach (var go in criados) {
          var t = go.transform; var m = RX.Match(t.name); if (!m.Success) continue;
          total++;
          if (t.GetComponentsInChildren<Collider>(true).Length > 0) { outroColisor++; det.AppendLine("      OUTRO COLISOR (não mexida) " + t.name); continue; }
          int id = int.Parse(m.Groups[1].Value);
          if (!plano.TryGetValue(id, out var e)) { semPlano++; det.AppendLine("      SEM PLANO (não mexida) " + t.name); continue; }
          var mf = MenorLod(t);
          if (mf == null) { semMalha++; det.AppendLine("      SEM MALHA (não mexida) " + t.name); continue; }
          string linha = t.name; string porque = Recusa(t, e, mf, id, ref linha);
          if (porque != null) { recusadas++; det.AppendLine($"      RECUSADA ({porque}; fica sem colisor) {linha}"); continue; }
          int camada = CamadaDaParede(t, e, out string como); if (como == "mantida") semParede++;
          Caixa(t, e, -1f, camada); Caixa(t, e, 1f, camada); ganhou++;
        }
        log.AppendLine($"escadas de mão desenhadas (Casa_*_EscadaMao_<id>): {total}; GANHARAM 2 BoxCollider \"{NOME}\" {ganhou} (caixas {2 * ganhou}); RECUSADAS (ficam sem) {recusadas}; com outro colisor {outroColisor}; sem plano {semPlano}; sem malha {semMalha}; camada mantida por não achar a parede {semParede}; plano {plano.Count} escadas");
        if (det.Length > 0) log.Append(det);
      }
    }

'''

ANC_RUN = '    public static string Run() {\n'
ANC_LOG = '        log.AppendLine($"objetos: malhas {nMesh} (static batching {nLote}); materiais da Vila reaproveitados {nVilaMat}; MeshCollider {nMC}; capsulas {nCap}; sem colisor {nSem} ({t0.Elapsed.TotalSeconds:F0}s)");\n'
CHAMADA = '        T26Escada.Aplicar(gos.Values, log);   // 24/11 T26 b24: colisor das escadas de mão desenhadas (as paredes já existem aqui)\n'


def md5b(b): return hashlib.md5(b).hexdigest()


def ler(): return io.open(ALVO, "rb").read()


def do_b20():
    """Devolve (texto da classe T26Escada, md5 do b20, problemas). Só leitura do b20_escada."""
    ruins = []
    if not os.path.exists(B20): return None, None, ["não existe " + B20]
    bruto = io.open(B20, "rb").read(); s = bruto.decode("utf-8").replace("\r\n", "\n"); ls = s.split("\n")
    linhas = []
    for pre in B20_LINHAS:
        achadas = [l for l in ls if l.startswith(pre)]
        if len(achadas) != 1: ruins.append("b20: a linha '%s' aparece %d vez(es) (tem de ser 1)" % (pre.strip(), len(achadas))); continue
        linhas.append("    " + achadas[0])
    blocos = []
    for nome, ini, fim in B20_BLOCOS + [("critério de recusa",) + B20_CRITERIO]:
        if s.count(ini) != 1 or s.count(fim) != 1: ruins.append("b20: bloco %s — começo %d vez(es), fim %d vez(es) (tem de ser 1 e 1)" % (nome, s.count(ini), s.count(fim))); continue
        a, b = s.index(ini), s.index(fim)
        if b <= a: ruins.append("b20: bloco %s — fim antes do começo" % nome); continue
        blocos.append(s[a:b].rstrip("\n"))
    if ruins: return None, md5b(bruto), ruins
    recuo = lambda txt, n: "\n".join((" " * n + l) if l.strip() else l for l in txt.split("\n"))
    crit = "\n".join(l[4:] if l.startswith("    ") else l for l in blocos[2].split("\n"))   # 12 -> 8 espaços
    t = COLA.replace("@@MD5B20@@", md5b(bruto)).replace("@@LINHAS@@", "\n".join(linhas))
    t = t.replace("@@BLOCOS@@", recuo(blocos[0], 4) + "\n\n" + recuo(blocos[1], 4) + "\n").replace("@@CRITERIO@@", crit)
    return t, md5b(bruto), ruins


def exigir_trava():
    if COPIA and not os.path.exists(TRAVA): return
    dono = io.open(TRAVA, encoding="utf-8", errors="replace").read() if os.path.exists(TRAVA) else None
    if dono is None or not ("RODADA" in dono or "T26" in dono):
        print("RECUSADO: %s sem a trava do Unity desta tarefa (%s %s). Nada foi gravado." % (MODO, TRAVA, "não existe" if dono is None else "é de outro dono: " + dono.strip()[:80])); sys.exit(3)


def novo(bruto):
    """Devolve (bytes novos, md5 do b20, lista de problemas). Mantém o fim de linha do arquivo (CRLF ou LF)."""
    s = bruto.decode("utf-8"); crlf = "\r\n" in s; t = s.replace("\r\n", "\n")
    if MARCA in t: return None, None, ["o arquivo JÁ tem o patch do b24 (%s)" % MARCA]
    classe, mb20, ruins = do_b20()
    for nome, a in (("1 classe antes do Run", ANC_RUN), ("2 chamada depois dos objetos", ANC_LOG)):
        n = t.count(a)
        if n != 1: ruins.append("trecho %s: a âncora aparece %d vez(es) (tem de ser 1)" % (nome, n))
    if '"escadamao"' not in t: ruins.append('o importador não tem mais "escadamao" em SEM_COLISAO: a causa mudou, rever o patch')
    if ruins: return None, mb20, ruins
    t = t.replace(ANC_RUN, classe + ANC_RUN).replace(ANC_LOG, ANC_LOG + CHAMADA)
    return (t.replace("\n", "\r\n") if crlf else t).encode("utf-8"), mb20, ruins


def main():
    if not os.path.exists(ALVO): print("RECUSADO: não existe " + ALVO); sys.exit(3)
    bruto = ler()
    if MODO == "--desfazer":
        exigir_trava()
        if not (os.path.exists(REG) and os.path.exists(GUARDA)): print("RECUSADO: nada a desfazer (sem %s)." % REG); sys.exit(3)
        r = json.load(io.open(REG, encoding="utf-8"))
        if md5b(bruto) == r["antes"]: print("já está como antes (%s). Nada a fazer." % r["antes"]); sys.exit(0)
        if md5b(bruto) != r["depois"]: print("RECUSADO: %s mudou depois do --aplicar (md5 %s, esperado %s). Nada foi gravado." % (ALVO, md5b(bruto), r["depois"])); sys.exit(3)
        g = io.open(GUARDA, "rb").read()
        if md5b(g) != r["antes"]: print("RECUSADO: a cópia de antes não confere (md5 %s, esperado %s)." % (md5b(g), r["antes"])); sys.exit(3)
        io.open(ALVO, "wb").write(g); print("desfeito %s -> md5 %s (igual ao de antes)" % (ALVO, md5b(ler()))); sys.exit(0)
    n, mb20, ruins = novo(bruto)
    if MODO == "--conferir":
        print("SÓ LEITURA: %s md5 %s" % (ALVO, md5b(bruto)))
        print("  b20_escada/t26_escada_colisor.cs md5 %s" % mb20)
        for x in ruins: print("  NÃO BATE: " + x)
        if not ruins: print("  as 2 âncoras do importador e os trechos do b20 batem 1 vez cada; depois do --aplicar o md5 seria %s" % md5b(n))
        sys.exit(1 if ruins else 0)
    if MODO != "--aplicar": print(USO); sys.exit(2)
    exigir_trava()
    if ruins:
        for x in ruins: print("RECUSADO: " + x)
        print("Nada foi gravado."); sys.exit(3)
    os.makedirs(ANTES, exist_ok=True)
    io.open(GUARDA, "wb").write(bruto)
    json.dump({"antes": md5b(bruto), "depois": md5b(n), "alvo": ALVO, "b20": mb20}, io.open(REG, "w", encoding="utf-8"))
    io.open(ALVO, "wb").write(n)
    print("gravado %s %s (antes %s, cópia em %s; b20 %s)" % (ALVO, md5b(ler()), md5b(bruto), GUARDA, mb20))


if __name__ == "__main__":
    main()
