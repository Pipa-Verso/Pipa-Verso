TROCAS = [
("""                P = v.PontoNaLinha(emboladaFracao, out _);
                emboladaCorda = Mathf.MoveTowards(emboladaCorda, cordaAlvo, 4f * dt);   // 06/12: a rabiola estica até o nó (sem pulo)""","""                P = v.PontoNaLinha(emboladaFracao, out var tangE);
                // 07/12/2026 (reformulação do combate, item 13; vídeo 06.37.38): enroscada no ar ela ESCORREGA linha abaixo, para o lado da
                // mão (mais baixo): velocidade ∝ inclinação da linha menos o atrito; linha quase deitada, fica parada no nó
                if (emboladaApara)
                {
                    var ajE = AjC;
                    float desce = tangE.y;   // tangente da mão para a pipa: subindo = descer é ir para a mão
                    float vEsc = ajE.escorregarEnroscada * Mathf.Max(0f, Mathf.Abs(desce) - ajE.atritoEnroscada) * Mathf.Sign(desce);
                    emboladaFracao = Mathf.Clamp(emboladaFracao - vEsc * dt / Mathf.Max(1f, v.lineLength), 0.02f, 0.98f);
                    P = v.PontoNaLinha(emboladaFracao, out _);
                }
                emboladaCorda = Mathf.MoveTowards(emboladaCorda, cordaAlvo, 4f * dt);   // 06/12: a rabiola estica até o nó (sem pulo)"""),
]
