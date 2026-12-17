# -*- coding: utf-8 -*-
"""
24/11/2026 (T26 b19_corpo): CORPO da pipa caída — poste (obstáculo fino) e pouso em borda/degrau.
Só PipaParede.cs, só a parte "partial class Pipa" (nada no ParedeCauda, nada em Pipa.cs, nada em CaudaFisica.cs).

CAUSAS (código atual, PipaParede.cs md5 c0c8a6af70e77946194fe64cfb4081a5):
 (b) POSTE (w0_M45: corpo 144 mm no Poste_04, "Cortada" 25 s a 8,19 m; na outra passada atravessou 327 mm)
   - O poste é CapsuleCollider de raio 0,18 m (tools/ue/rs/importar_mapa.cs:103): o topo é uma cúpula. A normal medida
     n=(-0.36,0.90,0.24) tem y >= CHAO_MIN (0,6; PipaParede.cs:19), então Varrer trata o topo do poste como CHÃO (:110).
   - Pousar falha (o raio do centro para baixo, :330-331, pega a lateral da cúpula, normal y < 0,6, ou nada) SEM afastar a pipa
     (não há parede do lado: px+nx = pz+nz = 0, :329). O ramo "não cabe deitada" (:114-118) supõe que "Pousar já a afastou da
     parede até passar da beira": põe a pipa no mesmo ponto, ZERA a velocidade horizontal e devolve 1. No passo seguinte ela cai
     os mesmos milímetros no mesmo ponto: para sempre (vel=(0,-1.83,0), estado Cortada, apoiada=False — o que o log mostra).
     Encaixar (:241) não salva: o chão está a mais de 4 m.
   - Corpo dentro: parada assim, a pipa é desenhada deitada com a frente para baixo (Pipa.cs:813-815, d = -velocidade = para
     cima; ApoioVisual devolve false porque :117 apaga o apoio), com o centro a 0,2 m (RAIO_TOQUE) do topo: o cabresto ("Linha")
     e o disco do corpo (raio ~0,8 m) ficam dentro do poste.
   - Atravessar (327 mm): na queda só o centro é sólido (esfera de 0,2 m, :86) e 1 raio para baixo (:295). A esfera do tamanho
     do corpo (:97) só vale para parede (normal y < 0,6) e só vira a pipa de costas, não a afasta. Um poste a menos de 0,8 m do
     centro passa pelo meio do corpo.
   - A regra de pipa enroscada (Pipa.cs:731 ObstaculosPipa.Toca e :1337 VarreLinha) só roda com a pipa Voando/na linha (Passo e
     LinhaNosObstaculos); a cortada não passa por ela. Este patch NÃO muda essa regra.
 (c) BORDA/DEGRAU (w2_V0: corpo 56/57 mm e rabiola ponto 0 46/47 mm no Vila_Patamares_pedra)
   - Pousar deita a pipa no plano da normal sob o CENTRO (:332-333) e sobe pelo que 17 raios verticais acham (:338-346): centro,
     8 a 50% e 8 a 100% do raio, em direções fixas do mundo. Entre dois raios da borda há até 0,6 m sem medida: a faixa
     inclinada do patamar (0,2 m de largura, 9 cm de altura) e o piso de cima passam entre eles. Centro no piso de baixo
     (y = -0,09) => corpo em y ~ -0,05, dentro da borda e do piso de cima (0,09 - 0,035 = 5,5 cm: os 56 mm medidos).
   - Além disso o laço de paredes (:350-375), quando afasta a pipa, recalcula c pelo raio do centro e PERDE a subida (:374).
   - A rabiola ponto 0 é presa no plano do corpo (Pipa.cs:838): entra junto.

CORREÇÃO (8 trechos, 1 arquivo):
 1-4. MedirCorpo mede também corpoEsfera (raio da esfera, em volta do centro, que contém o corpo em qualquer giro).
 5. Varrer, pipa Caída/Cortada: AfastarDoFino() antes da varredura. Obstáculo FINO e ALTO (caixa do colisor com no máximo
    FINO_LARGURA nos dois lados e pelo menos FINO_ALTURA de altura: poste, tronco, placa) a menos de corpoEsfera do centro: o
    centro sai para o lado até a esfera do corpo não tocar a caixa dele. O corpo cabe na esfera e o colisor cabe na caixa:
    em nenhum giro o corpo entra. A pipa escorrega para fora do poste e continua caindo; não pousa em cima dele.
 6. Varrer, ramo "não cabe deitada": se Pousar não afastou a pipa e não há chão embaixo do centro (apoio estreito no alto:
    topo de poste/pilar), a pipa escorrega para o lado de fora do ponto de apoio (EscorregarDoApoio) em vez de ficar parada.
    Fresta (há chão embaixo do centro) e beiral (Pousar afastou): exatamente como antes.
 7-8. Pousar, pose final (depois do laço de paredes): AssentarCorpo. O disco inteiro do corpo (polígono de 16 lados = 8 caixas
    finas, sem vão entre medidas) desce pela normal até encostar: a pipa sobe o que falta para NADA do disco ficar dentro.
    Se precisou subir mais de 1 cm, tenta o plano ajustado aos pontos de apoio (17 raios) e fica com ele se assentar melhor.
    Chão plano (subida <= 2 mm): pose idêntica à de hoje.

ORDEM com o patch da cauda (b19/aplicar.py): aplicar a CAUDA primeiro e ESTE depois; desfazer na ordem inversa (este, depois a
cauda). As âncoras daqui ficam todas na "partial class Pipa" do PipaParede.cs; a cauda só acrescenta ao ParedeCauda.

Uso:
    python aplicar.py --conferir   SÓ LEITURA: cada trecho bate 1 vez; mostra o md5
    python aplicar.py --aplicar    grava (exige tools/.trava_unity/dono.txt com T26 ou RODADA); cópia de antes em antes/
    python aplicar.py --desfazer   devolve o arquivo idêntico (md5); mesma trava
    (qualquer um) --copia PASTA    trabalha em PASTA\\PipaParede.cs, sem tocar no projeto (não exige trava)
Sem argumento, ou com argumento desconhecido, NADA é gravado (código 2).
"""
import os, sys, io, shutil, json, hashlib

RAIZ = r"D:\Pipa Verse\Pipa-Verse"
S = os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse\Scripts")
AQUI = os.path.dirname(os.path.abspath(__file__))
ANTES = os.path.join(AQUI, "antes")
MARCA = "T26 b19_corpo"
USO = """uso (um modo, e só um):
    python aplicar.py --conferir                 SÓ LEITURA: confere que todos os trechos batem 1 vez e mostra o md5
    python aplicar.py --aplicar                  GRAVA no PipaParede.cs do projeto (exige a trava do Unity: tools/.trava_unity/dono.txt com T26 ou RODADA)
    python aplicar.py --desfazer                 devolve o arquivo idêntico (md5); exige a mesma trava
    (qualquer um) --copia PASTA                  trabalha em PASTA\\PipaParede.cs, sem tocar no projeto (não exige trava)
Sem argumento, ou com argumento desconhecido (--help, -h, erro de digitação), NADA é gravado."""


def _modo(args):
    """Devolve (modo, pasta da cópia ou None); None se os argumentos não são exatamente um modo conhecido (+ --copia PASTA)."""
    modos = []; copia = None; i = 0
    while i < len(args):
        a = args[i]
        if a == "--copia":
            if i + 1 >= len(args) or args[i + 1].startswith("--") or copia is not None: return None
            copia = args[i + 1]; i += 2; continue
        if a in ("--conferir", "--aplicar", "--desfazer"): modos.append(a); i += 1; continue
        return None
    return (modos[0], copia) if len(modos) == 1 else None


_m = _modo(sys.argv[1:]) if __name__ == "__main__" else ("--conferir", None)
if _m is None:
    print(USO); sys.exit(2)
MODO, COPIA = _m
TRAVA = os.path.join(RAIZ, r"tools\.trava_unity\dono.txt")


def exigir_trava():
    """Gravar ou desfazer no arquivo do projeto só com a trava do Unity em nome do T26 ou da rodada."""
    if COPIA is not None: return
    dono = io.open(TRAVA, encoding="utf-8", errors="replace").read() if os.path.exists(TRAVA) else None
    if dono is None or not ("RODADA" in dono or "T26" in dono):
        print("RECUSADO: %s sem a trava do Unity desta tarefa (%s %s). Nada foi gravado." % (MODO, TRAVA, "não existe" if dono is None else "é de outro dono: " + dono.strip()[:80]))
        sys.exit(3)


if COPIA is not None:
    S = os.path.abspath(COPIA); ANTES = os.path.join(S, "antes")
    if os.path.normcase(S).startswith(os.path.normcase(os.path.join(RAIZ, "PipaVerse-Unity63"))) or "pipaverse-web" in S.lower():
        print("RECUSADO: --copia não pode apontar para dentro do projeto do Unity nem do PipaVerse-Web."); sys.exit(3)
ARQ = {"Parede": os.path.join(S, "PipaParede.cs")}
E = []

# ---------------------------------------------------------------------------------------- 1-4: MedirCorpo mede a esfera do corpo
E.append(("Parede",
"""        Transform corpoMedido; int corpoFilhos = -1; float corpoTras = 0.06f, corpoRaio = 0.8f;""",
"""        Transform corpoMedido; int corpoFilhos = -1; float corpoTras = 0.06f, corpoRaio = 0.8f;
        /// <summary>24/11/2026 (T26 b19_corpo): raio (m) da esfera em volta do centro que contém o corpo inteiro, em qualquer giro.</summary>
        float corpoEsfera = 0.85f;"""))
E.append(("Parede",
"""            float tras = 0f, raio = 0f; bool algum = false;""",
"""            float tras = 0f, raio = 0f, esf = 0f; bool algum = false;"""))
E.append(("Parede",
"""                    raio = Mathf.Max(raio, (w - f * z).magnitude);""",
"""                    raio = Mathf.Max(raio, (w - f * z).magnitude);
                    esf = Mathf.Max(esf, w.magnitude);"""))
E.append(("Parede",
"""            corpoRaio = Mathf.Clamp(raio, 0.3f, 1.5f);""",
"""            corpoRaio = Mathf.Clamp(raio, 0.3f, 1.5f);
            corpoEsfera = Mathf.Clamp(esf, corpoRaio, 1.6f);"""))

# ---------------------------------------------------------------------------------------- 5: Varrer — obstáculo fino antes da varredura
E.append(("Parede",
"""            apoiada = false; encaixada = false;
            var mv = position - prev;""",
"""            apoiada = false; encaixada = false;
            // 24/11/2026 (T26 b19_corpo): poste/tronco/placa a menos de um corpo: a pipa que cai sai para o lado (o corpo não entra nele)
            if (state == EstadoPipa.Caida || state == EstadoPipa.Cortada) AfastarDoFino();
            var mv = position - prev;"""))

# ---------------------------------------------------------------------------------------- 6: Varrer — apoio estreito no alto: escorrega
E.append(("Parede",
"""                if (Pousar(ref c, out var nc)) { position = c; velocity = Vector3.zero; apoiada = true; apoioN = nc; return 2; }
                if (FalhouPousoAqui(c) && Encaixar(c)) return 2;   // 23/11/2026 (T26): fresta: pousa em pé, encaixada
                // não cabe deitada (beiral, peitoril): Pousar já a afastou da parede até passar da beira; segue caindo
                position = c;
                velocity = new Vector3(0f, Mathf.Min(0f, velocity.y), 0f);""",
"""                var cToque = c;
                if (Pousar(ref c, out var nc)) { position = c; velocity = Vector3.zero; apoiada = true; apoioN = nc; return 2; }
                if (FalhouPousoAqui(c) && Encaixar(c)) return 2;   // 23/11/2026 (T26): fresta: pousa em pé, encaixada
                // não cabe deitada (beiral, peitoril): Pousar já a afastou da parede até passar da beira; segue caindo
                position = c;
                velocity = new Vector3(0f, Mathf.Min(0f, velocity.y), 0f);
                // 24/11/2026 (T26 b19_corpo): apoio estreito no alto (topo de poste/pilar) em que Pousar NÃO a afastou: ficava parada
                // ali para sempre, com o corpo dentro. Escorrega para fora do ponto de apoio e continua caindo
                EscorregarDoApoio(cToque, hit.point, n);"""))

# ---------------------------------------------------------------------------------------- 7: Pousar — pose final assentada pelo corpo inteiro
E.append(("Parede",
"""            // a raiz da cauda do modelo (nó/fita presa na ponta da pipa) fica no plano da pipa: sobe o que falta para a espessura dela caber""",
"""            // 24/11/2026 (T26 b19_corpo): pose final conferida no corpo INTEIRO (não só no centro e em 16 raios): sobe o que falta para
            // nada do disco ficar dentro (borda de patamar, degrau, meio-fio, pedra) e, se assentar melhor, deita pelos pontos de apoio
            AssentarCorpo(ref c, ref n);
            // a raiz da cauda do modelo (nó/fita presa na ponta da pipa) fica no plano da pipa: sobe o que falta para a espessura dela caber"""))

# ---------------------------------------------------------------------------------------- 8: funções novas
E.append(("Parede",
"""        /// <summary>
        /// Caída (bateu voando) e ainda não pousou: cai com a gravidade, levada de leve pelo vento, escorregando na parede, até um chão""",
"""        // ------------------------------------------------------------------------------------------ 24/11/2026 (T26 b19_corpo)
        /// <summary>Obstáculo fino e alto: caixa do colisor com no máximo esta largura (m) nos dois lados do chão...</summary>
        const float FINO_LARGURA = 1.0f;
        /// <summary>...e pelo menos esta altura (m): poste, tronco, placa. Mureta, meio-fio e parede não entram (regras de antes).</summary>
        const float FINO_ALTURA = 1.5f;
        /// <summary>Folga (m) entre a esfera do corpo e a caixa do obstáculo fino.</summary>
        const float FINO_FOLGA = 0.03f;
        /// <summary>Apoio estreito no alto: passo (m) e velocidade (m/s) com que a pipa escorrega para fora dele.</summary>
        const float ESCORREGA_PASSO = 0.06f, ESCORREGA_VEL = 1.5f;
        /// <summary>Pouso: altura (m) de onde o disco do corpo desce, meia-espessura (m) das caixas do disco, subida (m) abaixo da qual a
        /// pose fica como está, subida (m) a partir da qual se tenta o plano dos pontos de apoio, e o menor y da normal desse plano.</summary>
        const float ASSENTA_ALTO = 0.6f, ASSENTA_ESP = 0.004f, ASSENTA_MIN = 0.002f, ASSENTA_INCLINA = 0.01f, ASSENTA_NY = 0.8f;
        static readonly Collider[] finoBuf = new Collider[32];
        static readonly RaycastHit[] assentaBuf = new RaycastHit[16];
        static readonly float[] assentaY = new float[17];

        /// <summary>
        /// 24/11/2026 (T26 b19_corpo; w0_M45: corpo 144 mm no Poste_04, e 327 mm atravessando): a pipa que cai só era sólida no centro
        /// (esfera de <see cref="RAIO_TOQUE"/>); um poste a menos de um corpo do centro passava pelo meio dela. Agora, obstáculo fino e
        /// alto (pela caixa do colisor) a menos de <see cref="corpoEsfera"/> do centro: o centro sai para o lado até a esfera do corpo
        /// não tocar a caixa. O corpo cabe na esfera e o colisor cabe na caixa: em nenhum giro o corpo entra nele. A pipa escorrega
        /// para fora e continua caindo. Custo: 1 OverlapSphere por passo, só da pipa Caída/Cortada.
        /// </summary>
        void AfastarDoFino()
        {
            MedirCorpo();
            int mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            float R = corpoEsfera + FINO_FOLGA;
            int nb = Physics.OverlapSphereNonAlloc(position, R, finoBuf, mask, QT);
            for (int i = 0; i < nb; i++)
            {
                var col = finoBuf[i]; finoBuf[i] = null;
                if (col == null || col.attachedRigidbody != null || col is CharacterController) continue;   // veículo/gente: regras de antes
                var bb = col.bounds;
                if (Mathf.Max(bb.size.x, bb.size.z) > FINO_LARGURA || bb.size.y < FINO_ALTURA) continue;
                var q = bb.ClosestPoint(position);
                var h = position - q; float dy = h.y; h.y = 0f;
                float precisa2 = R * R - dy * dy;
                if (precisa2 <= 0f) continue;
                float precisa = Mathf.Sqrt(precisa2), tem = h.magnitude, falta;
                Vector3 fora;
                if (tem > 1e-3f) { if (tem >= precisa) continue; fora = h / tem; falta = precisa - tem; }
                else
                {
                    // centro em cima, embaixo ou dentro da caixa: sai para o lado em que já está (ou de onde veio)
                    fora = position - bb.center; fora.y = 0f;
                    if (fora.sqrMagnitude < 1e-6f) { fora = prev - position; fora.y = 0f; }
                    if (fora.sqrMagnitude < 1e-6f) fora = new Vector3(Mathf.Sin(heading), 0f, Mathf.Cos(heading));
                    fora.Normalize();
                    falta = precisa + Mathf.Max(bb.extents.x, bb.extents.z);
                }
                // só anda até onde o caminho está livre (outra coisa do lado: fica encostada nela, a varredura do passo resolve)
                if (Physics.SphereCast(position, RAIO_TOQUE, fora, out var hw, falta, mask, QT) && hw.collider != col) falta = Mathf.Max(0f, hw.distance - 0.01f);
                position += fora * falta;
                float vn = Vector3.Dot(velocity, fora);
                if (vn < 0f) velocity -= fora * vn;
            }
        }

        /// <summary>
        /// 24/11/2026 (T26 b19_corpo; w0_M45: "Cortada" 25 s parada a 8,19 m): a esfera encostou numa superfície "de chão" (normal para
        /// cima) em que a pipa não cabe deitada, e <see cref="Pousar"/> não a afastou (sem parede do lado) — topo de poste ou de pilar.
        /// Ficava no mesmo ponto para sempre, com a velocidade horizontal zerada. Se não há chão de verdade embaixo do centro, anda para
        /// o lado de fora do ponto de apoio e ganha velocidade para fora: escorrega e continua caindo. Com chão embaixo do centro
        /// (fresta) ou afastada por Pousar (beiral): nada muda.
        /// </summary>
        void EscorregarDoApoio(Vector3 cToque, Vector3 pApoio, Vector3 nApoio)
        {
            int mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            float ax = position.x - cToque.x, az = position.z - cToque.z;
            if (ax * ax + az * az > 1e-4f) return;   // Pousar já a tirou da beira
            if (Physics.Raycast(position, Vector3.down, out var hb, RAIO_TOQUE + 0.4f, mask, QT) && hb.normal.y >= CHAO_MIN) return;   // fresta: regra de antes
            var fora = position - pApoio; fora.y = 0f;
            if (fora.sqrMagnitude < 1e-6f) fora = new Vector3(nApoio.x, 0f, nApoio.z);
            if (fora.sqrMagnitude < 1e-6f) fora = new Vector3(Mathf.Sin(heading), 0f, Mathf.Cos(heading));
            fora.Normalize();
            if (!Physics.Raycast(position, fora, RAIO_TOQUE + ESCORREGA_PASSO, mask, QT)) position += fora * ESCORREGA_PASSO;
            velocity += fora * ESCORREGA_VEL;
        }

        /// <summary>
        /// 24/11/2026 (T26 b19_corpo): quanto (m) a pipa deitada em <paramref name="c"/> com a normal <paramref name="n"/> tem de subir
        /// pela normal para NADA do disco do corpo ficar dentro do que está embaixo. O disco (polígono de 16 lados de raio
        /// <see cref="corpoRaio"/> = união de 8 caixas finas giradas de 22,5° em 22,5°) desce de <see cref="ASSENTA_ALTO"/> acima até
        /// encostar: não há vão entre medidas (os raios deixavam até 0,6 m sem medir na borda). 0 = já está assentada.
        /// </summary>
        float SobraCorpo(Vector3 c, Vector3 n)
        {
            int mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            var t1 = Vector3.Cross(n, Vector3.forward); if (t1.sqrMagnitude < 1e-4f) t1 = Vector3.Cross(n, Vector3.right); t1.Normalize();
            var b0 = Quaternion.LookRotation(t1, n);
            float ap = corpoRaio * Mathf.Cos(Mathf.PI / 16f), meia = ap * Mathf.Tan(Mathf.PI / 16f);
            var he = new Vector3(meia, ASSENTA_ESP, ap);
            float sobe = 0f;
            for (int k = 0; k < 8; k++)
            {
                var rot = Quaternion.AngleAxis(k * 22.5f, n) * b0;
                int nh = Physics.BoxCastNonAlloc(c + n * ASSENTA_ALTO, he, -n, assentaBuf, rot, ASSENTA_ALTO + 0.6f, mask, QT);
                for (int i = 0; i < nh; i++)
                {
                    float dist = assentaBuf[i].distance;
                    if (dist <= 0f) continue;   // já tocava na partida (parede do lado, beiral em cima): não é o apoio
                    sobe = Mathf.Max(sobe, ASSENTA_ALTO - dist - ASSENTA_ESP + corpoTras + FOLGA_TOQUE);
                }
            }
            return sobe;
        }

        /// <summary>
        /// 24/11/2026 (T26 b19_corpo): plano ajustado (mínimos quadrados) aos pontos de apoio reais embaixo do corpo: centro, 8 a 50% e
        /// 8 a 100% do raio, por raios para baixo. False = algum raio não achou apoio, ou o plano é íngreme demais para pousar.
        /// </summary>
        bool PlanoDasPontas(Vector3 c, Vector3 n, out Vector3 c2, out Vector3 n2)
        {
            c2 = c; n2 = n;
            int mask = Tri.MascaraCenario; const QueryTriggerInteraction QT = QueryTriggerInteraction.Ignore;
            float ny = Mathf.Max(0.3f, n.y), sy = 0f, sxy = 0f, szy = 0f, sxx = 0f, szz = 0f;
            for (int k = 0; k < 17; k++)
            {
                var off = k == 0 ? Vector3.zero : Quaternion.Euler(0f, (k - 1) * 45f + (k > 8 ? 22.5f : 0f), 0f) * Vector3.forward * (corpoRaio * (k > 8 ? 1f : 0.5f));
                float planoY = c.y - (n.x * off.x + n.z * off.z) / ny;
                if (!Physics.Raycast(new Vector3(c.x + off.x, planoY + ASSENTA_ALTO, c.z + off.z), Vector3.down, out var hq, 2f * ASSENTA_ALTO, mask, QT) || hq.distance <= 0f) return false;
                assentaY[k] = hq.point.y;
                sy += hq.point.y; sxy += off.x * hq.point.y; szy += off.z * hq.point.y; sxx += off.x * off.x; szz += off.z * off.z;
            }
            if (sxx < 1e-6f || szz < 1e-6f) return false;
            // os 17 pontos são simétricos em volta do centro (somas de x, z e xz = 0): y = média + (sxy/sxx)·x + (szy/szz)·z
            var nn = new Vector3(-sxy / sxx, 1f, -szy / szz).normalized;
            if (nn.y < ASSENTA_NY) return false;
            n2 = nn;
            c2 = new Vector3(c.x, sy / 17f, c.z) + nn * (corpoTras + FOLGA_TOQUE);
            return true;
        }

        /// <summary>
        /// 24/11/2026 (T26 b19_corpo; w2_V0: corpo 56 mm e rabiola ponto 0 46 mm na borda do Vila_Patamares_pedra): a pose final do
        /// pouso é conferida no corpo inteiro. Chão plano (subida até <see cref="ASSENTA_MIN"/>): fica como está. Senão sobe pela normal
        /// o que falta; se precisou subir mais de <see cref="ASSENTA_INCLINA"/>, tenta o plano dos pontos de apoio (deitada na borda,
        /// inclinada) e fica com ele se assentar mais perto — sempre sem nada do disco dentro.
        /// </summary>
        void AssentarCorpo(ref Vector3 c, ref Vector3 n)
        {
            float sobe = SobraCorpo(c, n);
            if (sobe <= ASSENTA_MIN) return;
            if (sobe > ASSENTA_INCLINA && PlanoDasPontas(c, n, out var c2, out var n2))
            {
                float sobe2 = SobraCorpo(c2, n2);
                if (sobe2 < sobe - 0.005f) { c = c2 + n2 * sobe2; n = n2; return; }
            }
            c += n * sobe;
        }

        /// <summary>
        /// Caída (bateu voando) e ainda não pousou: cai com a gravidade, levada de leve pelo vento, escorregando na parede, até um chão"""))

# ------------------------------------------------------------------------------------------------ aplicar / conferir / desfazer
ESTADO = "estado_b19_corpo.json"


def md5(p):
    h = hashlib.md5(); h.update(open(p, "rb").read()); return h.hexdigest()


def ler(p):
    s = io.open(p, encoding="utf-8", newline="").read()      # o BOM (se houver) fica no texto e volta igual
    nl = "\r\n" if "\r\n" in s else "\n"
    return s.replace("\r\n", "\n"), nl


def novos():
    out = {}; ok = True
    for k, p in ARQ.items():
        if not os.path.exists(p): print("NAO EXISTE", p); ok = False; continue
        out[k] = ler(p)
        if MARCA in out[k][0]: print("JA APLICADO: %s já tem a marca '%s' (nada a fazer; para voltar use --desfazer)" % (p, MARCA)); ok = False
    if not ok: return out, False
    for k, a, d in E:
        n = out[k][0].count(a)
        if n != 1:
            print("NAO BATE", k, n, repr(a[:100])); ok = False; continue
        out[k] = (out[k][0].replace(a, d), out[k][1])
    return out, ok


def copia_de(p): return os.path.join(ANTES, os.path.basename(p)[:-3] + "_2026-11-24_antes_b19_corpo.cs")


def desfazer():
    """Devolve o arquivo idêntico (md5) ao que era antes do aplicar. Só mexe se ele ainda é o que o aplicar gravou:
    se outra sessão (ou outro patch aplicado DEPOIS) alterou, NÃO sobrescreve (avisa e sai com erro)."""
    pe = os.path.join(ANTES, ESTADO)
    if not os.path.exists(pe): print("nada a desfazer: %s não existe (o aplicar não rodou aqui)" % pe); sys.exit(1)
    est = json.load(io.open(pe, encoding="utf-8")); ruim = False
    for k, p in ARQ.items():
        e = est[k]; c = copia_de(p); agora = md5(p)
        if agora == e["antes"]: print("já está como antes", p); continue
        if agora != e["depois"]: print("NAO DESFEITO: %s mudou depois do aplicar (md5 %s; o aplicar gravou %s). Desfazer primeiro o que foi aplicado depois, ou resolver à mão." % (p, agora, e["depois"])); ruim = True; continue
        if not os.path.exists(c) or md5(c) != e["antes"]: print("NAO DESFEITO: a cópia %s não confere com o md5 de antes (%s)" % (c, e["antes"])); ruim = True; continue
        shutil.copyfile(c, p)
        print("voltou %s  md5 %s %s" % (p, md5(p), "= antes" if md5(p) == e["antes"] else "DIFERENTE DE ANTES")); ruim |= md5(p) != e["antes"]
    sys.exit(1 if ruim else 0)


def main():
    if MODO == "--desfazer": exigir_trava(); desfazer()
    out, ok = novos()
    if not ok: sys.exit(1)
    if MODO == "--conferir":
        print("ok: %d trechos batem 1 vez em %d arquivo (nada gravado)" % (len(E), len(ARQ)))
        for k, p in ARQ.items(): print("   %-7s md5 %s  %s" % (k, md5(p), p))
        return
    if MODO != "--aplicar": print(USO); sys.exit(2)
    exigir_trava()
    os.makedirs(ANTES, exist_ok=True); est = {}
    for k, p in ARQ.items():
        c = copia_de(p); shutil.copyfile(p, c)                 # cópia do que está no disco AGORA
        if md5(c) != md5(p): print("cópia não confere", c); sys.exit(1)
        est[k] = {"arquivo": p, "antes": md5(p)}
    for k, p in ARQ.items():
        s, nl = out[k]
        if nl == "\r\n": s = s.replace("\n", "\r\n")
        io.open(p, "w", encoding="utf-8", newline="").write(s); est[k]["depois"] = md5(p); print("gravado", p, est[k]["depois"])
    json.dump(est, io.open(os.path.join(ANTES, ESTADO), "w", encoding="utf-8"), indent=1, ensure_ascii=False)


if __name__ == "__main__":
    main()
