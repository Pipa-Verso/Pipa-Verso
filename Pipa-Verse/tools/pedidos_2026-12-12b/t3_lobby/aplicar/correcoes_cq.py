# 13/12/2026 (T3, reprovação do corretor cq.md itens 2, 3 e 4). Uso: python correcoes_cq.py <pasta Scripts>
# Idempotente por arquivo; guarda o fim de linha (CRLF/LF) de cada arquivo.
import sys, os
base = sys.argv[1]
def aplicar(rel, marca, trocas):
    p = os.path.join(base, rel)
    crlf = b"\r\n" in open(p, "rb").read()
    s = open(p, encoding="utf-8-sig").read()
    if marca in s: print(rel, "já aplicado"); return
    for o, n in trocas:
        assert s.count(o) == 1, (rel, o[:80])
        s = s.replace(o, n)
    open(p, "w", encoding="utf-8", newline="\r\n" if crlf else "\n").write(s)
    print(rel, "aplicado")

# --- item 2: id da conta no save do online
aplicar("Demo/EstadoDemo.cs", "contaOnline", [(
'''        /// <summary>definição do avatar Genies (JSON); "" = ainda não criado</summary>
        public string avatarGenies = "";
''',
'''        /// <summary>definição do avatar Genies (JSON); "" = ainda não criado</summary>
        public string avatarGenies = "";
        /// <summary>13/12/2026 (T3, CQ): id da conta online dona do <see cref="avatarGenies"/> deste save ("" = de nenhuma conta comprovada).</summary>
        public string contaOnline = "";
''')])

aplicar("Lobby/LobbyOnline.cs", "LocalDaConta", [
('''            var local = EstadoDemo.CarregarOnline();
            if (string.IsNullOrEmpty(fichaServidor) && !string.IsNullOrEmpty(local.avatarGenies) && !string.IsNullOrEmpty(local.nome))
            {
                // conta de antes do lobby: o personagem que ela já tinha (save do online) vai para a conta, uma vez
''',
'''            var local = EstadoDemo.CarregarOnline();
            // 13/12/2026 (CQ T3): o personagem deste PC só sobe para a conta se o save for comprovadamente DESTA conta (mesmo id gravado)
            // (ou save antigo e esta foi a última conta do PC); peça paga fora da posse troca pela grátis; sem prova, vai para a criação
            if (string.IsNullOrEmpty(fichaServidor) && LocalDaConta(local))
            {
                // o personagem que esta conta já tinha neste PC (save do online) volta para a conta, uma vez; peça paga fora da bag
                // (ex.: comprada no offline) vira a grátis do mesmo tipo, o resto (corpo, rosto, cabelo, cores) fica igual
                string fichaLocal = TrocarPagasSemPosse(local.avatarGenies, out int trocadas);
                if (trocadas > 0) Debug.Log($"[Lobby] personagem do save: {trocadas} peça(s) paga(s) sem posse trocada(s) pela grátis do mesmo tipo");
'''),
('''                var r = await GrupoOnline.SalvarAvatar(local.avatarGenies);
                if (this == null) return;
                fichaServidor = r.Ok ? (string)(r.dados?["avatar"] as JObject)?["ficha"] ?? local.avatarGenies : local.avatarGenies;
''', '''                var r = await GrupoOnline.SalvarAvatar(fichaLocal);
                if (this == null) return;
                // recusa do servidor: não usa a ficha local (vai para a criação); aceito: a ficha da conta
                fichaServidor = r.Ok ? (string)(r.dados?["avatar"] as JObject)?["ficha"] ?? fichaLocal : "";
'''),
('''            GuardarNoSave(minhaFicha, local);
''', '''            GuardarNoSave(minhaFicha, local, meuId);
'''),
('''        static void GuardarNoSave(string ficha, EstadoDemo e)
        {
            if (string.IsNullOrEmpty(ficha) || e == null || string.IsNullOrEmpty(e.nome) || e.avatarGenies == ficha) return;
            e.avatarGenies = ficha;
''', '''        static void GuardarNoSave(string ficha, EstadoDemo e, string conta)
        {
            if (string.IsNullOrEmpty(ficha) || e == null || string.IsNullOrEmpty(e.nome) || (e.avatarGenies == ficha && e.contaOnline == conta)) return;
            e.avatarGenies = ficha;
            e.contaOnline = conta ?? "";
'''),
('''            GuardarNoSave(minhaFicha, EstadoDemo.CarregarOnline());
''', '''            GuardarNoSave(minhaFicha, EstadoDemo.CarregarOnline(), meuId);
'''),
('''            e.avatarGenies = minhaFicha;
            e.itens.Add("visual_0");
''', '''            e.avatarGenies = minhaFicha;
            e.contaOnline = meuId ?? "";   // 13/12/2026 (CQ T3): o save fica marcado como desta conta
            e.itens.Add("visual_0");
'''),
('''        async UniTaskVoid SalvarPrimeira(string ficha)
''', '''        /// <summary>13/12/2026 (CQ T3): o save do online é desta conta (id gravado nele, ou save antigo + última conta deste PC) e tem personagem?</summary>
        bool LocalDaConta(EstadoDemo e) =>
            e != null && !string.IsNullOrEmpty(meuId) && !string.IsNullOrEmpty(e.avatarGenies) && !string.IsNullOrEmpty(e.nome)
            // save antigo (sem o id gravado): vale se a última conta que entrou neste PC (sessão guardada) é esta
            && (e.contaOnline == meuId || (string.IsNullOrEmpty(e.contaOnline) && EntradaOnline.ContaAnterior == meuId));

        /// <summary>
        /// 13/12/2026 (CQ T3, coordenador): a ficha com cada peça paga fora da bag da conta trocada pela peça grátis do mesmo tipo
        /// (mesma categoria; mesmo público se houver) do catálogo; sem grátis no tipo, a peça sai. Corpo, rosto, cabelo e cores ficam.
        /// </summary>
        string TrocarPagasSemPosse(string ficha, out int trocadas)
        {
            trocadas = 0;
            var cat = CatalogoAvatar.Instancia;
            JObject j;
            try { j = JObject.Parse(ficha); } catch (Exception) { return ficha; }
            if (cat == null || !(j["equippedAssetIds"] is JArray ids)) return ficha;
            var novas = new List<string>();
            foreach (var x in ids)
            {
                string id = (string)x;
                var e = cat.Entrada(id);
                if (e == null || e.precoLoja <= 0 || minhaBag.Contains(e.id)) { if (!novas.Contains(id)) novas.Add(id); continue; }
                trocadas++;
                var gratis = cat.entradas.Where(g => g != null && g.noCatalogo && g.precoLoja <= 0 && g.categoria == e.categoria && !novas.Contains(g.id))
                    .OrderBy(g => g.publico == e.publico ? 0 : g.publico == PublicoPeca.Unissex ? 1 : 2).FirstOrDefault();
                if (gratis != null) novas.Add(gratis.id);
            }
            if (trocadas == 0) return ficha;
            j["equippedAssetIds"] = new JArray(novas);
            return j.ToString(Newtonsoft.Json.Formatting.None);
        }

        async UniTaskVoid SalvarPrimeira(string ficha)
'''),
('''                await espelho.AbrirPrimeira(ficha => SalvarPrimeira(ficha).Forget());
''', '''                await espelho.AbrirPrimeira(Posse, ficha => SalvarPrimeira(ficha).Forget());   // 13/12/2026: grátis + bag (o servidor confere)
'''),
# --- item 3: Esc fecha O espelho (o mesmo descarte do botão "Voltar (Esc)")
('''            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null || espelho == null || espelho.Aberto || saindo) return;
''', '''            var kb = UnityEngine.InputSystem.Keyboard.current;
            // 13/12/2026 (CQ T3): com O espelho aberto, Esc = o botão "Voltar (Esc)" (mesmo descarte; na primeira criação não há voltar)
            if (kb != null && espelho != null && espelho.Aberto) { if (kb.escapeKey.wasPressedThisFrame) espelho.Voltar(); return; }
            if (kb == null || espelho == null || saindo) return;
'''),
# --- item 4: a janela "Convite enviado" acompanha a resposta do amigo
('''        HashSet<string> pendentesAntes = new HashSet<string>();
''', '''        HashSet<string> pendentesAntes = new HashSet<string>();
        /// <summary>13/12/2026 (CQ T3): convite mostrado na janela "Convite enviado" (null = janela fechada ou trocada).</summary>
        string conviteNaJanela, apelidoNaJanela;
        RectTransform janelaDoConvite;
'''),
('''            foreach (var id in pendentesAntes)
                if (!pend.Contains(id) && !membros.Contains(id))
                    Toast(venceConvite.TryGetValue(id, out long v) && agora > 0 && agora >= v ? "Convite vencido" : "Convite recusado");
''', '''            bool conviteVenceu = false;
            foreach (var id in pendentesAntes)
                if (!pend.Contains(id) && !membros.Contains(id))
                {
                    bool venceu = venceConvite.TryGetValue(id, out long v) && agora > 0 && agora >= v;
                    if (id == conviteNaJanela) conviteVenceu = venceu;
                    Toast(venceu ? "Convite vencido" : "Convite recusado");
                }
'''),
('''            membrosAntes = membros; pendentesAntes = pend;
            AtualizarSocial();
''', '''            membrosAntes = membros; pendentesAntes = pend;
            // 13/12/2026 (CQ T3): a janela "Convite enviado" aberta muda para o resultado quando o amigo responde (ou o convite vence)
            if (conviteNaJanela != null)
            {
                if (janela == null || janela != janelaDoConvite || !camadaJanela.gameObject.activeSelf) conviteNaJanela = null;
                else if (!pend.Contains(conviteNaJanela))
                {
                    string quem = apelidoNaJanela; bool entrou = membros.Contains(conviteNaJanela);
                    conviteNaJanela = null;
                    if (entrou) Janela("Convite aceito", c => ParagrafoJ(c, $"{quem} entrou no grupo."), AbrirAmigos);
                    else if (conviteVenceu) Janela("Convite vencido", c => ParagrafoJ(c, $"{quem} não respondeu em 60 segundos. O convite venceu."), AbrirAmigos);
                    else Janela("Convite recusado", c => ParagrafoJ(c, $"{quem} recusou o convite."), AbrirAmigos);
                }
            }
            AtualizarSocial();
'''),
('''                BotaoJ(c, "Cancelar convite", async () =>
                {
                    var r = await GrupoOnline.CancelarConvite(id);
''', '''                BotaoJ(c, "Cancelar convite", async () =>
                {
                    conviteNaJanela = null;   // quem cancelou foi o jogador: a janela não vira "recusado"
                    var r = await GrupoOnline.CancelarConvite(id);
'''),
('''                    AbrirAmigos();
                });
            }, AbrirAmigos);
        }
''', '''                    AbrirAmigos();
                });
            }, AbrirAmigos);
            conviteNaJanela = id; apelidoNaJanela = apelido; janelaDoConvite = janela;
        }
'''),
])

aplicar("Lobby/EspelhoLobby.cs", "public void Voltar()", [
('''        public async UniTask AbrirPrimeira(Action<string> aoConfirmar)
''', '''        public async UniTask AbrirPrimeira(Func<EntradaCatalogo, bool> posse, Action<string> aoConfirmar)
'''),
('''            criacao.filtroPosse = null;
            fichaAntes = null;
''', '''            criacao.filtroPosse = posse;   // 13/12/2026 (CQ T3): peça paga só na posse, também na primeira criação
            fichaAntes = null;
'''),
(
'''        /// <summary>Volta ao avatar de antes da abertura (descartar, ou o servidor recusou a gravação).</summary>
''', '''        /// <summary>
        /// 13/12/2026 (CQ T3): Esc no lobby = clicar "Voltar (Esc)" do espelho (o mesmo descarte). Sem esse botão (primeira criação),
        /// nada acontece.
        /// </summary>
        public void Voltar()
        {
            if (!Aberto || canvas == null) return;
            foreach (var b in canvas.GetComponentsInChildren<Button>(false))
                if ((b.name == "voltar" || (b.transform.parent != null && b.transform.parent.name == "voltar")) && b.interactable)
                { b.onClick.Invoke(); return; }
        }

        /// <summary>Volta ao avatar de antes da abertura (descartar, ou o servidor recusou a gravação).</summary>
''')])
