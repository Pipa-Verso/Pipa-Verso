# 26/11/2026 (P04 SOLA DO APOIO, Empinador_Alice - PREPARADA, nao aplicada). Mexe SO em Demo/Missao.cs (ordem do coordenador 02:40).
# Uso: python -I aplicar_sola_apoio_v7.py [--desfazer] [--arquivo <caminho>]   (so com a trava; editor FECHADO ou play=False conferido)
# CAUSA (codigo): o posto de cada empinador e sorteado em Demo/Missao.cs (Pracinha da Vila :283-288, outros lugares :299-311, soltos
# :341-356) conferindo so NavMesh, distancia aos outros postos, nome do chao e ceu livre. NADA confere objeto pousado no chao: o posto
# pode cair em cima do skate do jogador (Skate_BMX_Azul_inicio, 119 mm de altura). Medido: medidas/sola_apoio_v5_pelada.csv, Empinador_Alice
# parada (pipa_parado) com a sola 13,2 mm dentro do skate em 11 quadros.
# CORRECAO: antes de criar o empinador, se houver objeto BAIXO pousado (ate 35 cm de altura e 2 m de largura, ou com skate/bike/bmx/bola no
# nome) a menos de POSTO_RAIO_LIVRE (0,8 m), o posto vai para o ponto livre mais proximo do NavMesh (8 direcoes, 0,6 a 2,4 m). Nao consome
# o sorteio (os outros postos nao mudam). Nao move o skate nem o mapa. Chave Missao.POSTO_LIVRE_DE_OBJETO (vale na montagem do mundo).
import sys, os, shutil, datetime

AQUI = os.path.dirname(os.path.abspath(__file__))
REAL = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Demo/Missao.cs"
ALVO = sys.argv[sys.argv.index("--arquivo") + 1] if "--arquivo" in sys.argv else REAL

TROCAS = [
    ("CriarEmpinador(idx, NomeCrianca(idx), pos, 1, Rand,",
     "pos = LivreDeObjeto(pos); CriarEmpinador(idx, NomeCrianca(idx), pos, 1, Rand,"),
    ("CriarEmpinador(idx, NomeCrianca(idx), pos, g + 1, Rand,",
     "pos = LivreDeObjeto(pos); CriarEmpinador(idx, NomeCrianca(idx), pos, g + 1, Rand,"),
    ("CriarEmpinador(idxSoltos, NomeCrianca(idxSoltos), p, grupo, Rand,",
     "p = LivreDeObjeto(p); CriarEmpinador(idxSoltos, NomeCrianca(idxSoltos), p, grupo, Rand,"),
    ("""        /// <summary>04/11/2026: próximo índice de criança para os soltos (era <c>ref int idx</c>; corrotina não aceita ref).</summary>
""",
     """        // ---- 26/11/2026 (P04 SOLA DO APOIO, Empinador_Alice com a sola 13 mm dentro do skate do jogador): posto livre de objeto pousado.
        // O sorteio do posto conferia NavMesh, os outros postos, o nome do chão e o céu — nunca um objeto baixo pousado ali (skate, bola, bike).
        /// <summary>m em volta do posto em que não pode haver objeto pousado no chão.</summary>
        public static float POSTO_RAIO_LIVRE = 0.8f;
        /// <summary>Chave (vale na montagem do mundo): false = como antes, o posto não confere objetos no chão.</summary>
        public static bool POSTO_LIVRE_DE_OBJETO = true;
        /// <summary>Para a conferência: quantos postos foram deslocados por objeto pousado.</summary>
        public static int PostosDeslocados;
        static readonly Collider[] postoCols = new Collider[24];

        /// <summary>Há objeto BAIXO pousado (até 35 cm de altura e 2 m de largura, ou skate/bike/bmx/bola pelo nome) a menos de POSTO_RAIO_LIVRE de pos?</summary>
        static bool TemObjetoPousado(Vector3 pos)
        {
            int n = Physics.OverlapSphereNonAlloc(pos + Vector3.up * 0.3f, POSTO_RAIO_LIVRE, postoCols, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = postoCols[i]; if (c == null) continue; var b = c.bounds;
                if (b.max.y < pos.y + 0.03f) continue;                                   // não sai do chão
                if (c.GetComponentInParent<Personagem>() != null) continue;              // gente e bicho não são objeto pousado
                var nm = c.transform.root == c.transform ? c.name.ToLowerInvariant() : (c.name + " " + c.transform.parent.name).ToLowerInvariant();
                bool peloNome = nm.Contains("skate") || nm.Contains("bike") || nm.Contains("bmx") || nm.Contains("bicicleta") || nm.Contains("bola");
                bool baixo = b.size.y <= 0.35f && b.size.x <= 2f && b.size.z <= 2f;      // chão, guia, muro, banco e casa ficam de fora
                if (peloNome || baixo) return true;
            }
            return false;
        }

        /// <summary>O posto, ou o ponto livre de objeto pousado mais próximo no NavMesh (8 direções, 0,6 a 2,4 m). Não usa o sorteio.</summary>
        static Vector3 LivreDeObjeto(Vector3 pos)
        {
            if (!POSTO_LIVRE_DE_OBJETO || !TemObjetoPousado(pos)) return pos;
            for (int r = 1; r <= 4; r++)
                for (int a = 0; a < 8; a++)
                {
                    var d = Quaternion.Euler(0f, a * 45f, 0f) * Vector3.forward * (0.6f * r);
                    if (!NavMesh.SamplePosition(pos + d, out var h, 0.6f, NavMesh.AllAreas) || Mathf.Abs(h.position.y - pos.y) > 0.3f) continue;
                    if (!TemObjetoPousado(h.position)) { PostosDeslocados++; return h.position; }
                }
            return pos;
        }

        /// <summary>04/11/2026: próximo índice de criança para os soltos (era <c>ref int idx</c>; corrotina não aceita ref).</summary>
"""),
]


def main():
    desfazer = "--desfazer" in sys.argv
    with open(ALVO, encoding="utf-8", newline="") as f:
        s = f.read()
    crlf = "\r\n" in s
    t = s.replace("\r\n", "\n")
    for antes, depois in TROCAS:
        a, d = (depois, antes) if desfazer else (antes, depois)
        if t.count(a) != 1:
            print(f"ABORTA: trecho aparece {t.count(a)}x (esperado 1): {a.strip()[:90]!r}")
            return 1
        t = t.replace(a, d)
    if os.path.normcase(os.path.abspath(ALVO)) == os.path.normcase(os.path.abspath(REAL)):   # ensaio em copia nao gera copia datada
        copia = os.path.join(AQUI, "..", "antes", f"Missao_{datetime.datetime.now():%Y-%m-%d_%H%M%S}{'_antes_de_desfazer_v7' if desfazer else '_antes_v7'}.cs")
        shutil.copy2(ALVO, copia)
    with open(ALVO, "w", encoding="utf-8", newline="") as f:
        f.write(t.replace("\n", "\r\n") if crlf else t)
    print(f"{'DESFEITO' if desfazer else 'APLICADO'} v7: {len(TROCAS)} trechos em {ALVO}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
