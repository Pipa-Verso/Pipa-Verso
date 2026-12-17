# item 4 (29/10/2026), 2ª passada: no mapa grande o ícone do cão ficava EMBAIXO do nome do bairro ("VILA") e se confundia com
# os ícones laranja das lojas. Agora o alvo que anda tem objeto próprio, sempre o último filho (por cima de tudo), com um anel
# pulsando em volta (como o anel do feixe no mundo; sem círculo cheio atrás do ícone, pedido do Eduardo de 21/10).
# Uso: python -I aplicar_trechos2.py <pasta_Scripts>
import sys, os
base = sys.argv[1]


def troca(txt, velho, novo, arq):
    n = txt.count(velho)
    if n != 1:
        raise SystemExit(f"ANCORA {n}x em {arq}: {velho[:90]!r}")
    return txt.replace(velho, novo)


arq = os.path.join(base, "UI", "GpsMapa.cs")
b = open(arq, "rb").read(); bom = b.startswith(b"\xef\xbb\xbf"); g = b.decode("utf-8-sig"); crlf = "\r\n" in g; g = g.replace("\r\n", "\n")
if "AlvoMovel(" in g:
    raise SystemExit("já tem a 2ª passada")
g = troca(g, """            if (SeguindoAgora)
            {
                // item 4 (29/10/2026): o alvo que anda por cima de tudo, na posição exata; longe = preso na borda do aro (direção)
                var m = Marca(miniPool, miniMarks, usados++, seguirIcone != null ? seguirIcone : UIUtil.Circulo(), COR_HISTORIA, 22, "", contra, seguirIcone != null, null, "historia");
                m.anchoredPosition = LimitarAro(Em(seguirPos), 12);
            }
""", """            if (SeguindoAgora)
            {
                // item 4 (29/10/2026): o alvo que anda por cima de tudo, na posição exata; longe = preso na borda do aro (direção)
                var m = AlvoMovel(ref alvoMini, miniRot, 22f);
                m.anchoredPosition = LimitarAro(Em(seguirPos), 13);
                m.localEulerAngles = new Vector3(0, 0, contra);
            }
            else if (alvoMini != null) alvoMini.gameObject.SetActive(false);
""", arq)
g = troca(g, """            if (SeguindoAgora)
            {
                var m = Marca(fullPool, fullMarks, usados++, seguirIcone != null ? seguirIcone : UIUtil.Circulo(), COR_HISTORIA, 30, "", 0, seguirIcone != null, null, "historia");   // item 4 (29/10/2026)
                m.anchoredPosition = At(seguirPos);
            }
""", """            if (SeguindoAgora)
            {
                var m = AlvoMovel(ref alvoFull, fullImg, 34f);   // item 4 (29/10/2026): por cima dos nomes dos bairros e dos ícones
                m.anchoredPosition = At(seguirPos);
            }
            else if (alvoFull != null) alvoFull.gameObject.SetActive(false);
""", arq)
g = troca(g, """        /// <summary>Fim da perseguição: o ícone, a rota e o feixe somem.</summary>
        public void PararDeSeguir()
        {
            if (!seguindo) return;
            Limpar();
        }
""", """        /// <summary>Fim da perseguição: o ícone, a rota e o feixe somem.</summary>
        public void PararDeSeguir()
        {
            if (!seguindo) return;
            Limpar();
            if (alvoMini != null) alvoMini.gameObject.SetActive(false);
            if (alvoFull != null) alvoFull.gameObject.SetActive(false);
        }

        RectTransform alvoMini, alvoFull;

        /// <summary>Ícone do alvo que anda (cor da história) com anel pulsando; sempre o último filho = por cima de tudo.</summary>
        RectTransform AlvoMovel(ref RectTransform rt, Transform pai, float tam)
        {
            if (rt == null)
            {
                rt = UIUtil.Vazio(pai, "alvo_movel");
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                var anel = UIUtil.Imagem(rt, "anel", UIUtil.Anel(), COR_HISTORIA);
                UIUtil.Esticar(anel.rectTransform);
                var ico = UIUtil.Imagem(rt, "icone", null, Color.white);
                ico.preserveAspect = true;
                UIUtil.Esticar(ico.rectTransform);
            }
            rt.gameObject.SetActive(true);
            rt.SetAsLastSibling();
            rt.sizeDelta = new Vector2(tam, tam);
            var icone = rt.GetChild(1).GetComponent<Image>();
            var pronto = IconeColorido(seguirIcone, "historia");
            icone.sprite = pronto != null ? pronto : (seguirIcone != null ? seguirIcone : UIUtil.Circulo());
            icone.color = pronto != null ? Color.white : COR_HISTORIA;
            // anel abrindo e sumindo (0,9 Hz), como o anel do feixe no mundo
            float f = Mathf.Repeat(Time.unscaledTime * 0.9f, 1f);
            rt.GetChild(0).localScale = Vector3.one * (1.15f + f * 0.9f);
            var c = COR_HISTORIA; c.a = 0.95f * (1f - f);
            rt.GetChild(0).GetComponent<Image>().color = c;
            return rt;
        }
""", arq)
if crlf:
    g = g.replace("\n", "\r\n")
open(arq, "wb").write((b"\xef\xbb\xbf" if bom else b"") + g.encode("utf-8"))
print("aplicado 2ª passada: GpsMapa.cs")
