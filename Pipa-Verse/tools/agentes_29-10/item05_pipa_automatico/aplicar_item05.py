# Item 5 (29/10/2026): pipa no piloto automatico + clique leva para o lado pedido.
# Aplica SO os trechos do item 5 sobre o arquivo ATUAL (outros agentes podem ter mexido). Uso: python -I aplicar_item05.py <destino_dir>
# destino_dir = pasta Scripts (ou uma copia dela). Falha (exit 1) se alguma ancora nao existir ou ja estiver aplicado.
import sys, os, io

base = sys.argv[1]

def trocar(rel, pares):
    p = os.path.join(base, rel)
    s = io.open(p, encoding="utf-8-sig", newline="").read()
    bom = io.open(p, "rb").read(3) == b"\xef\xbb\xbf"
    crlf = "\r\n" in s
    s = s.replace("\r\n", "\n")
    if "item 5" in s and "PILOTO AUTOMATICO" in s:
        print("ja aplicado:", rel); sys.exit(1)
    for velho, novo in pares:
        n = s.count(velho)
        if n != 1:
            print(f"ancora {n}x em {rel}: {velho[:70]!r}"); sys.exit(1)
        s = s.replace(velho, novo)
    if crlf: s = s.replace("\n", "\r\n")
    io.open(p, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(s)
    print("ok", rel)

# ---------------------------------------------------------------- Pipa.cs
trocar("Pipa.cs", [
(
"""        /// <summary>0..1: quanto a pipa está rodando por estar recebendo linha.</summary>
        public float giroSoltar;
""",
"""        /// <summary>0..1: quanto a pipa está rodando por estar recebendo linha.</summary>
        public float giroSoltar;

        // 29/10/2026 (Eduardo, item 5 — PILOTO AUTOMATICO): "deixar a pipa rodando no automático; quando clicar ela vai para o
        // lado que ele quer". Sem comando, a pipa segura sozinha o lado em que está (o vento de lado e as rajadas não a levam):
        // o bico se inclina o necessário para voltar ao ponto e a velocidade lateral é amortecida. Qualquer comando (puxada,
        // dar/recolher linha, controle/toque, contato com outra linha) solta o piloto e, ao terminar, ele segura o novo lado.
        /// <summary>Piloto automático ligado (só a pipa do jogador; o Jogo liga fora das manobras).</summary>
        public bool automatico;
        /// <summary>O piloto está segurando a pipa agora (nenhum comando neste passo).</summary>
        public bool segurandoAuto { get; private set; }
        /// <summary>Lado que o piloto segura: direção da linha (mão → pipa) quando o último comando terminou.</summary>
        Vector3 alvoAuto;
        /// <summary>rad de bico por metro fora do ponto · amortecimento (rad por m/s lateral) · bico máximo do piloto (40°) ·
        /// resposta do bico (1/s) · velocidade lateral máxima para voltar (m/s) · quanto a velocidade lateral segue a de volta (1/s).</summary>
        const float AUTO_BICO = 0.09f, AUTO_AMORT = 0.14f, AUTO_BICO_MAX = 0.7f, AUTO_RESPOSTA = 4f, AUTO_VEL = 5f, AUTO_SEGURA = 1.6f;
"""),
(
"""            state = EstadoPipa.Voando;
            rabiola.Reset(position);
            SetVisible(true);
        }
""",
"""            state = EstadoPipa.Voando;
            alvoAuto = (position - hand).normalized;   // item 5: o piloto começa segurando a pipa a favor do vento
            rabiola.Reset(position);
            SetVisible(true);
        }
"""),
(
"""                heading += ventoLado * VENTO_BICO * tautNow * (1f - giroSoltar) * dt;
            }
            heading = Tri.Wrap(heading);
        }
""",
"""                heading += ventoLado * VENTO_BICO * tautNow * (1f - giroSoltar) * dt;
            }
            PilotoAutomatico(dt, controls, baixando);
            heading = Tri.Wrap(heading);
        }

        /// <summary>
        /// Item 5 (29/10/2026): sem comando, segura a pipa no lado <see cref="alvoAuto"/> (erro lateral medido no plano da pipa,
        /// pelo eixo <c>side</c>); com comando, só anota o lado atual para segurar quando o comando acabar.
        /// </summary>
        void PilotoAutomatico(float dt, ControlesPipa controls, bool baixando)
        {
            var agora = position - anchor;
            float distAgora = agora.magnitude;
            if (distAgora < 1e-3f) return;
            agora /= distAgora;
            segurandoAuto = automatico && state == EstadoPipa.Voando && !baixando && !controls.pull && !controls.release && !emCorte
                && !assistActive && Mathf.Abs(controls.steer) < 0.05f && giroSoltar < 0.05f;
            if (!segurandoAuto || alvoAuto.sqrMagnitude < 0.5f) { alvoAuto = agora; return; }
            // erro lateral (m): + = o ponto está para o lado do bico positivo (heading > 0 leva a pipa para +side)
            float erro = Vector3.Dot(anchor + alvoAuto * distAgora - position, side);
            float lateral = Vector3.Dot(velocity, side);
            float bicoAlvo = Mathf.Clamp(erro * AUTO_BICO - lateral * AUTO_AMORT, -AUTO_BICO_MAX, AUTO_BICO_MAX);
            heading += Tri.Wrap(bicoAlvo - heading) * Mathf.Min(1f, dt * AUTO_RESPOSTA);
            float voltar = Mathf.Clamp(erro * 1.2f, -AUTO_VEL, AUTO_VEL);
            velocity += side * ((voltar - lateral) * (1f - Mathf.Exp(-AUTO_SEGURA * dt)));
        }
"""),
])

# ---------------------------------------------------------------- Jogo.cs
trocar("Jogo.cs", [
(
"""            PM_PipaJogador.Begin();
            pipa.Update(dt, jogador.PosicaoMao(), controles);
""",
"""            // item 5 (29/10/2026, PILOTO AUTOMATICO): a pipa do jogador se segura sozinha; a manobra e o piloto de teste comandam tudo
            pipa.automatico = !manobraPipa.Ativa && !(PilotoTeste && pilotoTeste != null);
            PM_PipaJogador.Begin();
            pipa.Update(dt, jogador.PosicaoMao(), controles);
"""),
(
"""            maoLinha = Mathf.Clamp(maoLinha + entrada.mouseLinhaDX * MOUSE_LINHA, -1f, 1f);
""",
"""            // item 5 (29/10/2026): no piloto automático o mouse só leva a pipa com o clique (puxada) segurado — mexer o mouse
            // sem clicar não tira a pipa do lugar; clicou, ela vai para o lado em que o mouse vai e fica lá ao soltar
            float dxMouse = pipa.automatico && !a.pull ? 0f : entrada.mouseLinhaDX;
            maoLinha = Mathf.Clamp(maoLinha + dxMouse * MOUSE_LINHA, -1f, 1f);
"""),
])

# ---------------------------------------------------------------- textos de ajuda
trocar(os.path.join("UI", "HudUI.cs"), [
(
"Mouse para os lados vira o bico · clique esq. dá a puxada (baixa a pipa para cortar)",
"A pipa se segura sozinha no céu · segure o clique esq. e mova o mouse para o lado: ela vai para lá (e baixa para cortar)",
),
])
trocar(os.path.join("Demo", "TelaCarregando.cs"), [
(
"\"Empinando, o mouse para os lados vira o bico da pipa; clique esquerdo puxa a linha e o direito dá linha.\"",
"\"Empinando, a pipa se segura sozinha no céu; segure o clique esquerdo e mova o mouse para levá-la para o lado; o direito dá linha.\"",
),
])
