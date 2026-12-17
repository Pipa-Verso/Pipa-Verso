# P01 24/11/2026 — correção NA CAUSA das penetrações (substitui o aplicar_solido.py, que só empurrava por cima).
# Causa (medida nos quadros da final5/final6, todos em modo de chão ou no quadro de pouso, nenhum na rampa de transição):
#  1. Skateboard.NoChao: o caimento do shape era a MÉDIA DAS NORMAIS das 4 rodas e só as 4 rodas apoiavam. Com rodas dos dois
#     lados de uma quina (degrau da escada, borda do bowl, deck do quarter) a média inclinava o shape para dentro da quina e o
#     meio do shape (entre os eixos) atravessava o degrau/a borda: 216 mm na escada, 83–192 mm na borda do bowl, 95 mm no deck.
#     Agora o shape é rígido de verdade: o caimento sai dos PONTOS de apoio (eixo da frente × de trás = arfagem; lado × lado =
#     rolagem) e o baixo do shape (entre os eixos, e o nose/tail com o kick de 20°) é sondado em 13 pontos: se uma quina passa
#     acima dele, o shape apoia nela (sobe o que faltava). Em chão liso nada muda (pontos e normais no mesmo plano).
#  2. Pouso em parede íngreme (borda do bowl, lábio do quarter): o pouso só aceitava chão com normal.y > 0,5; caindo na
#     transição o shape atravessava a parede. Agora, chegando numa superfície íngreme, entra na rampa de transição (T32) com a
#     velocidade projetada nela.
#  3. Bicicleta.NoChao: cada roda (raio 25,4 cm) apoiava no ponto da vertical do eixo; na quina do degrau, na borda do bowl e
#     no lábio do quarter o círculo da roda passava pela quina (até 249 mm). Agora a roda é um círculo: o centro fica na altura
#     que deixa o círculo acima de todo o chão embaixo dele (9 amostras de −R a +R).
# Ensaio: python aplicar_causa.py <pasta_com_Skate_Skateboard_Bicicleta> <pasta_antes>
import sys, shutil, datetime, os
S = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
A = r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\antes"
if len(sys.argv) > 2: S, A = sys.argv[1], sys.argv[2]
H = datetime.datetime.now().strftime("%Y-%m-%d_%H%M")

def editar(nome, trocas):
    F = os.path.join(S, nome)
    t = open(F, encoding="utf-8", newline="").read()
    shutil.copy(F, os.path.join(A, nome.replace(".cs", "_" + H + "_causa.cs")))
    crlf = "\r\n" in t
    for velho, novo in trocas:
        if crlf: velho = velho.replace("\n", "\r\n"); novo = novo.replace("\n", "\r\n")
        n = t.count(velho)
        if n != 1: sys.exit(f"ERRO {nome}: trecho aparece {n}x: {velho[:90]!r}")
        t = t.replace(velho, novo)
    open(F, "w", encoding="utf-8", newline="").write(t)
    print("ok", nome)

editar("Skateboard.cs", [(
'''            if (n == 0) return 0;
            normal = (somaN / n).normalized;
            var media = somaP / n;
            // 03/11/2026 (Eduardo: "ele encosta, não tem como sair" no meio-fio): o shape é rígido — com um degrau entre os eixos
            // ele apoia nas rodas de CIMA (antes ficava na média: metade das rodas entrava no meio-fio, metade flutuava). Em rampa
            // lisa os 4 pontos estão no plano e nada muda; as rodas de baixo ficam penduradas (não entram em nada).
            float sobe = 0f;
            for (int i = 0; i < n; i++) { float d = Vector3.Dot(pts[i] - media, normal); if (d <= APOIO_SOBE_MAX) sobe = Mathf.Max(sobe, d); }
            media += normal * sobe;''',
'''            if (n == 0) return 0;
            normal = (somaN / n).normalized;
            var media = somaP / n;
            // P01 24/11: shape rígido de verdade — caimento pelos PONTOS de apoio, não pela média das normais (com rodas dos dois lados
            // de uma quina a média inclinava o shape para dentro dela), e o baixo do shape apoia na quina que passar acima dele.
            if (n == PosRodas.Length && ApoioRigido(p, rot, ref media, ref normal)) { }
            else
            {
            // 03/11/2026 (Eduardo: "ele encosta, não tem como sair" no meio-fio): o shape é rígido — com um degrau entre os eixos
            // ele apoia nas rodas de CIMA (antes ficava na média: metade das rodas entrava no meio-fio, metade flutuava). Em rampa
            // lisa os 4 pontos estão no plano e nada muda; as rodas de baixo ficam penduradas (não entram em nada).
            float sobe = 0f;
            for (int i = 0; i < n; i++) { float d = Vector3.Dot(pts[i] - media, normal); if (d <= APOIO_SOBE_MAX) sobe = Mathf.Max(sobe, d); }
            media += normal * sobe;
            }'''), (
'''        /// <summary>Altura do chão (y) e normal num ponto, ignorando o próprio skate e o jogador; false se não há chão.</summary>''',
'''        /// <summary>
        /// P01 24/11/2026: apoio do shape rígido. Altura de cada roda (na vertical) → eixo da frente e de trás apoiam na roda MAIS
        /// ALTA de cada um (o truck pivota), arfagem = diferença entre os eixos, rolagem = diferença entre os lados. Depois o baixo do
        /// shape (3 cm acima do plano das rodas; nose/tail com o kick de 20° a partir de 5 cm além dos eixos) é sondado em 13 pontos
        /// da linha do meio: se o chão passa acima dele (quina de degrau, borda do bowl, lábio) até APOIO_SOBE_MAX, o shape sobe e
        /// apoia nela. Usa pts[] da chamada (as 4 rodas na ordem de PosRodas). Devolve o ponto médio das rodas no plano e a normal.
        /// </summary>
        bool ApoioRigido(Vector3 p, Quaternion rot, ref Vector3 media, ref Vector3 normal)
        {
            var up = rot * Vector3.up; var fw = rot * Vector3.forward; var rt = rot * Vector3.right;
            float zc = CentroRodas.z, xc = CentroRodas.x;
            float hF = float.MinValue, hR = float.MinValue, hE = float.MinValue, hD = float.MinValue, zF = 0f, zR = 0f, xE = 0f, xD = 0f; int nF = 0, nR = 0, nE = 0, nD = 0;
            for (int i = 0; i < PosRodas.Length; i++)
            {
                var pr = PosRodas[i]; float h = Vector3.Dot(pts[i] - p, up);
                if (pr.z >= zc) { hF = Mathf.Max(hF, h); zF += pr.z; nF++; } else { hR = Mathf.Max(hR, h); zR += pr.z; nR++; }
                if (pr.x >= xc) { hD = Mathf.Max(hD, h); xD += pr.x; nD++; } else { hE = Mathf.Max(hE, h); xE += pr.x; nE++; }
            }
            if (nF == 0 || nR == 0 || nE == 0 || nD == 0) return false;
            zF /= nF; zR /= nR; xD /= nD; xE /= nE;
            float sz = (hF - hR) / Mathf.Max(0.05f, zF - zR), sx = (hD - hE) / Mathf.Max(0.05f, xD - xE);
            sz = Mathf.Clamp(sz, -3.7f, 3.7f); sx = Mathf.Clamp(sx, -3.7f, 3.7f);                   // até ~75°
            float hc = 0.5f * (hF + hR) + sz * (zc - 0.5f * (zF + zR));                            // altura do plano no centro das rodas
            // rodas acima do plano (rolagem por máximos) entram no apoio
            float sobe = 0f;
            for (int i = 0; i < PosRodas.Length; i++)
            {
                var pr = PosRodas[i]; float d = Vector3.Dot(pts[i] - p, up) - (hc + sx * (pr.x - xc) + sz * (pr.z - zc));
                if (d > 0f && d <= APOIO_SOBE_MAX) sobe = Mathf.Max(sobe, d);
            }
            // baixo do shape na linha do meio (com o kick do nose/tail)
            float meioE = 0.5f * (zF - zR);
            for (int k = -6; k <= 6; k++)
            {
                float z = zc + k * (meioE + 0.2f) / 6f, alem = Mathf.Max(0f, Mathf.Abs(z - zc) - meioE - 0.05f);
                var q = p + rt * xc + fw * z;
                var hs = Physics.RaycastAll(q + up * 0.6f, -up, 1.6f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
                float melhor = float.MaxValue, hq = float.NaN;
                foreach (var h in hs)
                {
                    if (h.collider.GetComponentInParent<Skateboard>() != null || h.collider.GetComponentInParent<Jogador>() != null) continue;
                    if (h.distance < melhor) { melhor = h.distance; hq = Vector3.Dot(h.point - p, up); }
                }
                if (float.IsNaN(hq)) continue;
                float baixo = hc + sz * (z - zc) + sobe + 0.03f + alem * 0.364f;
                float falta = hq - baixo;
                if (falta > 0f && falta + sobe <= APOIO_SOBE_MAX) sobe += falta;
            }
            normal = (up - rt * sx - fw * sz).normalized;
            media = p + rt * xc + fw * zc + up * (hc + sobe);
            return true;
        }

        /// <summary>Altura do chão (y) e normal num ponto, ignorando o próprio skate e o jogador; false se não há chão.</summary>''')])

editar("Bicicleta.cs", [(
'''            if (okF) yF += RAIO_RODA * (1f / Mathf.Max(0.5f, nyF) - 1f);
            if (okT) yT += RAIO_RODA * (1f / Mathf.Max(0.5f, nyT) - 1f);''',
'''            // P01 24/11: a roda é um círculo — o centro fica na altura que deixa o círculo acima de todo o chão embaixo dele (9 amostras
            // de −R a +R ao longo da bike). Na quina do degrau, na borda do bowl e no lábio do quarter o círculo passava pela quina.
            if (okF) yF = ApoioRoda(p, f, zFrente, yF, nyF);
            if (okT) yT = ApoioRoda(p, f, zTras, yT, nyT);'''), (
'''        static bool Chao(Vector3 q, out float y) => Chao(q, out y, out _);''',
'''        static bool Chao(Vector3 q, out float y) => Chao(q, out y, out _);

        /// <summary>P01 24/11: altura do ponto de contato de uma roda (círculo de raio RAIO_RODA no plano da bike) que não entra em
        /// nada do chão embaixo dela: amostra o chão de −0,96R a +0,96R e põe o centro acima de todos (quina = apoio). Parede (mais de
        /// 35 cm acima do apoio) fica de fora: é batida, não chão.</summary>
        static float ApoioRoda(Vector3 p, Vector3 f, float z, float y0, float ny0)
        {
            float R = RAIO_RODA, c = y0 + R / Mathf.Max(0.3f, ny0);                                // no plano: tangente
            for (int k = -4; k <= 4; k++)
            {
                if (k == 0) continue;
                float dx = k * R * 0.24f;
                if (!Chao(p + f * (z + dx), out float y)) continue;
                float ci = y + Mathf.Sqrt(R * R - dx * dx);
                if (ci > c && ci - (y0 + R) <= 0.35f) c = ci;
            }
            return c - R;
        }''')])

editar("Skate.cs", [(
'''                if (board.NoChao(destP - Vector3.up * board.AlturaShape, Tri.Rot(yaw), out var ncP, out var rcP, out var nP) >= 1 && nP.y > 0.5f)
                {''',
'''                int tocaP = board.NoChao(destP - Vector3.up * board.AlturaShape, Tri.Rot(yaw), out var ncP, out var rcP, out var nP);
                // P01 24/11: caindo numa superfície íngreme (borda do bowl, lábio/curva do quarter) entra na rampa de transição com a
                // velocidade projetada nela — antes o pouso só aceitava chão com normal.y > 0,5 e o shape atravessava a parede
                if (tocaP >= 1 && nP.y <= 0.5f && nP.y > -0.2f && RampaSuperficie.Sondar(ncP - nP * board.AlturaOrigem, nP, out var pRp, out var nRp)
                    && Vector3.Dot(destP - board.AlturaShape * nRp - pRp, nRp) <= 0.02f)
                {
                    var vel3 = Tri.Frente(yaw) * v + Vector3.up * vyMedia; var tR = Vector3.ProjectOnPlane(Tri.Frente(yaw), nRp);
                    if (tR.sqrMagnitude > 1e-4f) { v = Vector3.Dot(vel3, tR.normalized); if (EntrarRampa(pRp + nRp * 0.001f, nRp)) { AtualizarRampa(dt, g, ld); return; } }
                }
                if (tocaP >= 1 && nP.y > 0.5f)
                {''')])

# 4. Remoção do remendo de 23/11 (TirarShapeDeDentro: subia o shape até 8 cm quando ele entrava em algo — empurrão por cima).
#    Sem ele, qualquer penetração que aparecer na final8 é causa ainda não resolvida e se corrige nela.
REMENDO = '        static readonly RaycastHit[] hitsShape = new RaycastHit[8];\n        /// <summary>P01 23/11/2026 (LEI: objetos são sólidos, nada entra em nada): sonda o baixo do shape já posto (3 cm acima do plano\n        /// das rodas; nose e tail com o kick de 20° a partir de 5 cm além dos eixos) em 3 × 17 pontos e, se algo do cenário está\n        /// acima dele (até 8 cm), sobe o jogador e o shape o que entrou. Cobre a quina do topo da funbox, o pouso e o vert.</summary>\n        void TirarShapeDeDentro()\n        {\n            if (board == null) return;\n            var bt = board.transform; var base0 = bt.position - bt.up * board.AlturaOrigem; float meioE = board.EntreEixos * 0.5f, pior = 0f;\n            for (int ix = -1; ix <= 1; ix++)\n                for (int k = -8; k <= 8; k++)\n                {\n                    float z = board.CentroRodas.z + k * (meioE + 0.2f) / 8f, alem = Mathf.Max(0f, Mathf.Abs(z - board.CentroRodas.z) - meioE - 0.05f);\n                    var q = base0 + bt.right * (ix * 0.08f) + bt.forward * z + bt.up * (0.03f + alem * 0.364f);\n                    int m = Physics.RaycastNonAlloc(q + bt.up * 0.25f, -bt.up, hitsShape, 0.25f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);\n                    for (int i = 0; i < m; i++)\n                    {\n                        var h = hitsShape[i]; if (h.distance <= 0f || h.collider == null) continue;\n                        if (h.collider.GetComponentInParent<Skateboard>() != null || h.collider.GetComponentInParent<Jogador>() != null) continue;\n                        pior = Mathf.Max(pior, 0.25f - h.distance);\n                    }\n                }\n            if (pior <= 0.0005f || pior > 0.08f) return;\n            var d = bt.up * (pior + 0.001f); MoverJogador(transform.position + d); bt.position += d;   // pelo "cima" do shape (no vert ele está de pé)\n        }\n\n'
editar("Skate.cs", [
 ("            if (anim != Anim.Pop && anim != Anim.Ar) TirarShapeDeDentro();                        // P01 23/11: nada entra em nada" + chr(10), ""),
 ("MoverJogador(lipRaiz + Vector3.up * rH); dtAnim = dt; Colocar(); TirarShapeDeDentro(); return;   // P01: nada entra na quina do deck",
  "MoverJogador(lipRaiz + Vector3.up * rH); dtAnim = dt; Colocar(); return;"),
 ("            TirarShapeDeDentro();                                                             // P01 23/11: nada entra em nada" + chr(10), ""),
 (REMENDO, ""),
])
