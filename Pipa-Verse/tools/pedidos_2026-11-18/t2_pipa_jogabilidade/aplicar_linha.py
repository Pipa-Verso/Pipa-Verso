# 18/11/2026 (T2): linha fina de verdade — no máximo 1 px do render INTERNO e transparência pela distância.
# Edições pontuais (trecho exato) em Pipa.cs e Jogo.cs; falha sem gravar nada se algum trecho não bater.
import sys, io
S = 'D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/'
def trocar(arq, pares):
    p = S + arq
    t = io.open(p, encoding='utf-8', newline='').read()
    crlf = '\r\n' in t
    for a, b in pares:
        if crlf: a, b = a.replace('\n', '\r\n'), b.replace('\n', '\r\n')
        n = t.count(a)
        if n != 1: print('FALHOU', arq, n, repr(a[:80])); sys.exit(1)
        t = t.replace(a, b)
    return p, t

pipa = [
("""        /// <summary>11/11/2026 (item 5): mínimo na tela (px) para a linha não sumir longe — o mesmo 1,2 px aprovado na do jogador.</summary>
        public const float LINHA_PX = 1.2f;""",
"""        /// <summary>11/11/2026 (item 5): mínimo na tela (px) para a linha não sumir longe — era 1,2 px.
        /// 18/11/2026 (T2, Eduardo: "minha linha está muito grossa", "as do céu pretas e grossas"): 1 px do render INTERNO, no máximo.
        /// Com 1,2 px e sem antisserrilhado a linha virava 2 px em metade dos pontos; e a 1600x900 esticada no monitor, 3 px.</summary>
        public const float LINHA_PX = 1f;
        /// <summary>18/11/2026 (T2): até esta distância (m) da câmera a linha tem a cor inteira; mais longe ela vai ficando transparente
        /// (alfa ∝ FIO_CHEIO_M / distância) — o fio de 0,8 mm de verdade quase some no céu. Nunca abaixo de <see cref="AlfaMinLinha"/>.</summary>
        public const float FIO_CHEIO_M = 8f;
        /// <summary>18/11/2026 (T2): fração mínima da cor da linha longe (crianças 0,3; o jogador põe a dele mais forte, para não se perder).</summary>
        public float AlfaMinLinha = 0.3f;
        Color corLinha = new Color(0.18f, 0.18f, 0.18f, 0.75f); float alfaLinha = -1f;"""),
("""            lineObj.startColor = color;
            lineObj.endColor = color;
            lineObj.widthMultiplier = Mathf.Max(0.0005f, width);""",
"""            lineObj.startColor = color;
            lineObj.endColor = color;
            corLinha = color; alfaLinha = -1f;   // 18/11/2026 (T2): a transparência pela distância parte desta cor
            lineObj.widthMultiplier = Mathf.Max(0.0005f, width);"""),
("""            int n = PONTOS_LARGURA.Length;
            for (int i = 0; i < n; i++)
            {
                float z = Mathf.Max(0.05f, Vector3.Dot(lineObj.GetPosition(PONTOS_LARGURA[i]) - c, f));
                chavesLinha[i] = new Keyframe(PONTOS_LARGURA[i] / 32f, Mathf.Max(1f, k * z));
            }""",
"""            int n = PONTOS_LARGURA.Length;
            float zPerto = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                float z = Mathf.Max(0.05f, Vector3.Dot(lineObj.GetPosition(PONTOS_LARGURA[i]) - c, f));
                if (z > 0.3f && z < zPerto) zPerto = z;
                chavesLinha[i] = new Keyframe(PONTOS_LARGURA[i] / 32f, Mathf.Max(1f, k * z));
            }
            // 18/11/2026 (T2): longe, o fio fica transparente (pelo ponto mais perto da câmera: quem está perto nunca some)
            float alfa = corLinha.a * Mathf.Clamp(zPerto < float.MaxValue ? FIO_CHEIO_M / zPerto : 1f, AlfaMinLinha, 1f);
            if (Mathf.Abs(alfa - alfaLinha) > 0.01f)
            {
                alfaLinha = alfa; var cl = corLinha; cl.a = alfa;
                var ml = lineObj.sharedMaterial; if (ml != null) ml.SetColor("_BaseColor", cl);
            }"""),
("""        static float PxNoMundo(Camera cam) => 2f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1, Screen.height);""",
"""        // 18/11/2026 (T2): pixel do render INTERNO (o URP desenha em Screen.height × renderScale e estica): 1 px pedido = 1 px desenhado.
        static float PxNoMundo(Camera cam)
        {
            float esc = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset u ? Mathf.Clamp(u.renderScale, 0.25f, 2f) : 1f;
            return 2f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1f, Screen.height * esc);
        }"""),
]
jogo = [
("""            pipa.LinhaPx = 1.2f;""",
"""            pipa.LinhaPx = Pipa.LINHA_PX;   // 18/11/2026 (T2, "minha linha está muito grossa"): era 1,2 px → 1 px do render interno
            pipa.AlfaMinLinha = 0.7f;        // 18/11/2026 (T2): a do jogador clareia longe, mas não some"""),
]
saidas = [trocar('Pipa.cs', pipa), trocar('Jogo.cs', jogo)]
if '--seco' in sys.argv: print('ok (seco)'); sys.exit(0)
for p, t in saidas: io.open(p, 'w', encoding='utf-8', newline='').write(t)
print('aplicado')
