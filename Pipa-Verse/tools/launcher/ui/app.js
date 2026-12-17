// Telas do launcher. Toda a lógica de conta, download e jogo fica no Rust (src-tauri);
// aqui só se mostra o estado e se chamam os comandos.
"use strict";
{
  const T = window.__TAURI__;
  const invoke = (c, a) => T.core.invoke(c, a);
  const listen = (e, f) => T.event.listen(e, f);
  const $ = (id) => document.getElementById(id);
  const ORDEM = ["entrar", "instalar", "ativar", "jogar"];

  let estado = null;        // resultado de `inicio`
  let discoEscolhido = null;
  let infoJogo = null;
  let modoProgresso = "instalar"; // instalar | reparar
  let telaAntesProgresso = null;

  // ---------------------------------------------------------------- formatação pt-BR
  const nf1 = new Intl.NumberFormat("pt-BR", { maximumFractionDigits: 1, minimumFractionDigits: 1 });
  const nf0 = new Intl.NumberFormat("pt-BR", { maximumFractionDigits: 0 });
  function bytes(b) {
    if (b == null) return "–";
    if (b >= 1e9) return nf1.format(b / 1e9) + " GB";
    if (b >= 1e6) return nf0.format(b / 1e6) + " MB";
    return nf0.format(Math.max(0, b / 1e3)) + " KB";
  }
  function velocidade(bps) {
    if (!bps) return "–";
    return bps >= 1e6 ? nf1.format(bps / 1e6) + " MB/s" : nf0.format(bps / 1e3) + " KB/s";
  }
  function tempo(s) {
    if (s == null) return "–";
    if (s < 60) return s + " s";
    const m = Math.round(s / 60);
    if (m < 60) return m + " min";
    return Math.floor(m / 60) + " h " + String(m % 60).padStart(2, "0") + " min";
  }
  function data(d) {
    try { return new Date(d + "T12:00:00").toLocaleDateString("pt-BR", { day: "numeric", month: "long" }); }
    catch { return d; }
  }
  const msg = (e) => (e && e.mensagem) || (typeof e === "string" ? e : "Algo deu errado. Tente de novo.");

  function aviso(id, texto, ok) {
    const el = $(id);
    if (!texto) { el.hidden = true; return; }
    el.textContent = texto;
    el.classList.toggle("ok", !!ok);
    el.hidden = false;
  }
  async function ocupado(botao, texto, fn) {
    const antes = botao.textContent;
    botao.disabled = true;
    botao.textContent = texto;
    try { return await fn(); } finally { botao.disabled = false; botao.textContent = antes; }
  }

  // ---------------------------------------------------------------- navegação
  function mostrar(tela) {
    const naCasa = tela === "inicio" || tela === "config";
    $("boasvindas").hidden = naCasa;
    $("casa").hidden = !naCasa;
    document.querySelectorAll("[data-tela]").forEach((s) => (s.hidden = s.dataset.tela !== tela));
    document.querySelectorAll(".aba").forEach((a) => a.classList.toggle("on", a.dataset.ir === tela));
    $("trilha").hidden = !!(estado && estado.jogo_pronto && estado.situacao && estado.situacao.beta);
    const passo = tela === "inicio" ? "jogar" : tela;
    const i = ORDEM.indexOf(passo);
    document.querySelectorAll(".trilha li").forEach((li) => {
      const j = ORDEM.indexOf(li.dataset.passo);
      li.classList.toggle("agora", j === i);
      li.classList.toggle("feito", i >= 0 && j < i);
    });
    if (tela === "inicio") carregarInicio();
    if (tela === "config") carregarConfig();
    if (tela === "instalar") prepararInstalar();
    if (tela === "ativar") setTimeout(() => $("codigo").focus(), 30);
    if (tela === "entrar") setTimeout(() => $("email").focus(), 30);
  }

  function proximaTela() {
    if (!estado || !estado.logado) return "entrar";
    if (!estado.jogo_pronto) return "instalar";
    if (estado.situacao && !estado.situacao.beta) return "ativar";
    return "inicio";
  }

  async function recarregar() {
    estado = await invoke("inicio");
    const s = estado.situacao;
    $("quem").textContent = s ? s.apelido || s.email : "Sem conexão";
    $("rodape").textContent =
      "Launcher " + estado.versao_launcher + (estado.modo_teste ? " · modo de teste (" + estado.servidor + ")" : "");
    return estado;
  }

  // ---------------------------------------------------------------- entrar
  $("form-entrar").addEventListener("submit", async (ev) => {
    ev.preventDefault();
    aviso("erro-entrar");
    const email = $("email").value.trim();
    const senha = $("senha").value;
    if (!email || !senha) return aviso("erro-entrar", "Preencha o e-mail e a senha.");
    await ocupado($("btn-entrar"), "Entrando…", async () => {
      try {
        await invoke("entrar", { email, senha });
        $("senha").value = "";
        await recarregar();
        mostrar(proximaTela());
      } catch (e) {
        aviso("erro-entrar", msg(e));
      }
    });
  });
  $("ver-senha").addEventListener("click", () => {
    const s = $("senha");
    const ver = s.type === "password";
    s.type = ver ? "text" : "password";
    $("ver-senha").setAttribute("aria-pressed", String(ver));
    $("ver-senha").setAttribute("aria-label", ver ? "Esconder a senha" : "Mostrar a senha");
  });
  document.querySelectorAll("[data-site]").forEach((a) =>
    a.addEventListener("click", (ev) => {
      ev.preventDefault();
      invoke("abrir_site", { qual: a.dataset.site }).catch(() => {});
    })
  );

  // ---------------------------------------------------------------- instalar
  async function prepararInstalar() {
    if (!$("instalar-progresso").hidden) return;
    aviso("erro-instalar");
    $("pasta").value = estado.pasta_jogo || estado.pasta_sugerida;
    const lista = await invoke("discos");
    const maior = lista.reduce((a, b) => (b.livre > (a ? a.livre : -1) ? b : a), null);
    discoEscolhido = ($("pasta").value.slice(0, 3) || (maior && maior.raiz)).toUpperCase();
    desenharDiscos(lista, maior);
    $("instalar-tamanho").textContent = "Conferindo o tamanho do jogo…";
    $("btn-instalar").disabled = true;
    try {
      infoJogo = await invoke("info_jogo", { pasta: $("pasta").value });
      $("instalar-tamanho").textContent =
        "O Pipa Verso " + infoJogo.versao_remota + " ocupa " + bytes(infoJogo.tamanho_total) +
        ". Precisa de " + bytes(infoJogo.precisa) + " livres no disco (o jogo e mais 10% de folga).";
      desenharDiscos(lista, maior);
      conferirEspaco(lista);
    } catch (e) {
      infoJogo = null;
      $("instalar-tamanho").textContent = "Não deu para ler o tamanho do jogo agora.";
      aviso("erro-instalar", msg(e));
    }
  }

  function desenharDiscos(lista, maior) {
    const precisa = infoJogo ? infoJogo.precisa : 0;
    const box = $("discos");
    box.replaceChildren();
    for (const d of lista) {
      const b = document.createElement("button");
      b.type = "button";
      b.className = "disco" + (precisa && d.livre < precisa ? " pouco" : "");
      b.setAttribute("role", "radio");
      b.setAttribute("aria-checked", String(d.raiz.toUpperCase() === discoEscolhido));
      const nome = document.createElement("b");
      nome.textContent = "Disco " + d.raiz.slice(0, 1);
      const usado = document.createElement("div");
      usado.className = "barra";
      const sp = document.createElement("span");
      sp.style.width = Math.round(((d.total - d.livre) / d.total) * 100) + "%";
      usado.append(sp);
      const info = document.createElement("small");
      info.textContent = bytes(d.livre) + " livres de " + bytes(d.total);
      b.append(nome, usado, info);
      if (maior && d.raiz === maior.raiz) {
        const c = document.createElement("span");
        c.className = "chip";
        c.textContent = "mais espaço";
        b.append(c);
      }
      b.addEventListener("click", () => {
        discoEscolhido = d.raiz.toUpperCase();
        const resto = $("pasta").value.length > 3 ? $("pasta").value.slice(3) : "Jogos\\Pipa Verso";
        $("pasta").value = d.raiz + resto;
        desenharDiscos(lista, maior);
        conferirEspaco(lista);
      });
      box.append(b);
    }
  }

  function conferirEspaco(lista) {
    aviso("erro-instalar");
    if (!infoJogo) return;
    const raiz = $("pasta").value.slice(0, 3).toUpperCase();
    const d = lista.find((x) => x.raiz.toUpperCase() === raiz);
    const ok = !d || d.livre >= infoJogo.precisa;
    $("btn-instalar").disabled = !ok;
    if (!ok)
      aviso("erro-instalar", "Falta espaço no disco " + raiz.slice(0, 1) + ": tem " + bytes(d.livre) +
        " livres e o jogo precisa de " + bytes(infoJogo.precisa) + ". Escolha outro disco ou libere espaço.");
  }
  $("pasta").addEventListener("change", async () => {
    discoEscolhido = $("pasta").value.slice(0, 3).toUpperCase();
    const lista = await invoke("discos");
    desenharDiscos(lista, lista.reduce((a, b) => (b.livre > (a ? a.livre : -1) ? b : a), null));
    conferirEspaco(lista);
  });
  $("trocar-pasta").addEventListener("click", async () => {
    const p = await invoke("escolher_pasta");
    if (p) { $("pasta").value = p; $("pasta").dispatchEvent(new Event("change")); }
  });
  $("btn-instalar").addEventListener("click", () => comecar($("pasta").value.trim(), "instalar"));

  async function comecar(pasta, modo) {
    if (!/^[a-zA-Z]:\\/.test(pasta)) return aviso("erro-instalar", "Escolha uma pasta num disco, como D:\\Jogos\\Pipa Verso.");
    modoProgresso = modo;
    telaAntesProgresso = document.querySelector("[data-tela]:not([hidden])")?.dataset.tela || "instalar";
    $("prog-titulo").textContent = modo === "reparar" ? "Conferindo os arquivos" : (estado.versao_instalada ? "Atualizando o Pipa Verso" : "Baixando o Pipa Verso");
    aviso("erro-progresso");
    $("instalar-escolha").hidden = true;
    $("instalar-progresso").hidden = false;
    $("btn-pausar").hidden = false;
    $("btn-retomar").hidden = true;
    mostrar("instalar");
    try {
      await invoke("instalar", { pasta, modo });
    } catch (e) {
      aviso("erro-progresso", msg(e));
    }
  }

  listen("progresso", ({ payload: p }) => {
    const pct = p.total ? Math.min(100, Math.floor((p.feito / p.total) * 100)) : 0;
    $("prog-pct").textContent = pct + "%";
    $("prog-barra").style.width = pct + "%";
    $("prog-mb").textContent = bytes(p.feito) + " de " + bytes(p.total);
    if (p.fase === "conferindo") {
      $("prog-sub").textContent = "Conferindo o que já está no disco…";
      $("prog-vel").textContent = "–";
      $("prog-falta").textContent = "–";
      $("prog-arq").textContent = "–";
    } else if (p.fase === "instalando") {
      $("prog-sub").textContent = "Tudo baixado e conferido. Colocando os arquivos no lugar…";
      $("btn-pausar").hidden = true;
    } else {
      if (modoProgresso === "reparar") $("prog-titulo").textContent = "Reparando os arquivos";
      $("prog-sub").textContent = "Pode usar o PC enquanto isso. Se a internet cair, o download continua de onde parou.";
      $("prog-vel").textContent = velocidade(p.velocidade_bps);
      $("prog-falta").textContent = tempo(p.restante_s);
      $("prog-arq").textContent = p.arquivos_faltando === 1 ? "1 restante" : p.arquivos_faltando + " restantes";
    }
  });

  listen("instalacao", async ({ payload: f }) => {
    if (f.status === "pausado") {
      $("btn-pausar").hidden = true;
      $("btn-retomar").hidden = false;
      $("prog-titulo").textContent = "Download pausado";
      $("prog-sub").textContent = "O que já baixou fica guardado. Continue quando quiser, mesmo depois de fechar o launcher.";
      $("prog-vel").textContent = "–";
      $("prog-falta").textContent = "–";
      return;
    }
    if (f.status === "erro") {
      $("btn-pausar").hidden = true;
      $("btn-retomar").hidden = false;
      $("btn-retomar").textContent = "Tentar de novo";
      aviso("erro-progresso", f.erro ? f.erro.mensagem : "O download parou.");
      return;
    }
    $("btn-retomar").textContent = "Continuar";
    $("instalar-progresso").hidden = true;
    $("instalar-escolha").hidden = false;
    await recarregar();
    const destino = modoProgresso === "reparar" ? "config" : proximaTela();
    mostrar(destino);
    if (destino === "config") $("cfg-verificar-txt").textContent = "Arquivos conferidos agora: tudo certo com a versão " + (f.versao || "") + ".";
  });

  $("btn-pausar").addEventListener("click", () => invoke("pausar"));
  $("btn-retomar").addEventListener("click", () => {
    aviso("erro-progresso");
    comecar(estado.pasta_jogo || $("pasta").value, modoProgresso);
  });

  // ---------------------------------------------------------------- ativar
  const PROIBIDAS = /[01OIL]/;
  $("codigo").addEventListener("input", () => {
    let v = $("codigo").value.toUpperCase().replace(/[^A-Z0-9]/g, "");
    if (v.startsWith("PV")) v = v.slice(2);
    v = v.slice(0, 8);
    $("codigo").value = "PV-" + v.slice(0, 4) + (v.length > 4 ? "-" + v.slice(4) : "");
    if (!v.length) $("codigo").value = "";
    $("dica-codigo").style.color = PROIBIDAS.test(v) ? "#b23b3b" : "";
  });
  $("form-ativar").addEventListener("submit", async (ev) => {
    ev.preventDefault();
    aviso("erro-ativar");
    const codigo = $("codigo").value;
    if (codigo.replace(/[^A-Z0-9]/g, "").length !== 10)
      return aviso("erro-ativar", "O código tem 8 letras e números depois do PV, como PV-7KQM-H4TZ.");
    await ocupado($("btn-ativar"), "Conferindo…", async () => {
      try {
        await invoke("ativar_beta", { codigo });
        aviso("erro-ativar", "Código aceito! Sua conta já é do beta.", true);
        await recarregar();
        setTimeout(() => mostrar(proximaTela()), 900);
      } catch (e) {
        aviso("erro-ativar", msg(e));
        if (e && e.erro === "sessao_expirada") { await recarregar(); mostrar("entrar"); }
      }
    });
  });

  // ---------------------------------------------------------------- início
  async function carregarInicio() {
    aviso("erro-jogar");
    $("versao-jogo").textContent = estado.versao_instalada ? "Versão " + estado.versao_instalada : "";
    const fechado = !!(estado.situacao && estado.situacao.beta_aberto === false);
    $("btn-jogar").disabled = !!estado.offline || fechado;
    if (estado.offline) aviso("erro-jogar", "Sem conexão com o servidor. O beta só abre com internet.");
    else if (fechado) aviso("erro-jogar", "O beta está fechado agora. Avisamos quando abrir de novo.");
    invoke("status_servidor").then((s) => {
      const p = $("servidor-estado");
      p.querySelector(".ponto").className = "ponto " + (s.online ? "on" : "off");
      p.querySelector("span").textContent = s.online ? "No ar · " + s.ms + " ms" : "Fora do ar agora";
    });
    invoke("noticias").then((lista) => {
      const ul = $("noticias");
      ul.replaceChildren();
      if (!Array.isArray(lista) || !lista.length) {
        const li = document.createElement("li");
        li.className = "vazio";
        li.textContent = "Nenhuma notícia por enquanto. As novidades do beta aparecem aqui.";
        return ul.append(li);
      }
      for (const n of lista.slice(0, 6)) {
        const li = document.createElement("li");
        const t = document.createElement("time");
        t.textContent = data(String(n.data || ""));
        const b = document.createElement("b");
        b.textContent = String(n.titulo || "");
        const p = document.createElement("p");
        p.textContent = String(n.texto || "");
        li.append(t, b, p);
        ul.append(li);
      }
    });
    $("faixa-atualizar").hidden = true;
    if (estado.pasta_jogo) {
      try {
        infoJogo = await invoke("info_jogo", { pasta: estado.pasta_jogo });
        const s = estado.situacao;
        const obrigatoria = s && s.versao_minima && estado.versao_instalada && maisVelha(estado.versao_instalada, s.versao_minima);
        if (infoJogo.atualizar || obrigatoria) {
          $("atualizar-titulo").textContent = "Versão " + infoJogo.versao_remota + " disponível";
          $("atualizar-sub").textContent = obrigatoria ? "Precisa atualizar para jogar." : "Você está na " + estado.versao_instalada + ".";
          $("faixa-atualizar").hidden = false;
        }
      } catch { /* sem downloads agora: segue com o que tem */ }
    }
  }
  function maisVelha(a, b) {
    const p = (s) => String(s).split(/[.-]/).map((x) => parseInt(x, 10) || 0);
    const x = p(a), y = p(b);
    for (let i = 0; i < Math.max(x.length, y.length); i++) {
      if ((x[i] || 0) !== (y[i] || 0)) return (x[i] || 0) < (y[i] || 0);
    }
    return false;
  }
  $("btn-atualizar").addEventListener("click", () => comecar(estado.pasta_jogo, "instalar"));
  $("btn-jogar").addEventListener("click", async () => {
    aviso("erro-jogar");
    await ocupado($("btn-jogar"), "Abrindo…", async () => {
      try {
        await invoke("jogar");
        $("btn-jogar").textContent = "Jogar";
        aviso("erro-jogar", "Abrindo o Pipa Verso…", true);
        setTimeout(() => aviso("erro-jogar"), 5000);
      } catch (e) {
        aviso("erro-jogar", msg(e));
        if (e && e.erro === "sem_beta") mostrar("ativar");
        if (e && e.erro === "sessao_expirada") { await recarregar(); mostrar("entrar"); }
      }
    });
  });

  // ---------------------------------------------------------------- configurações
  function carregarConfig() {
    $("cfg-pasta").textContent = estado.pasta_jogo || "Nenhuma pasta escolhida";
    $("cfg-limite").value = String(estado.limite_kbps || 0);
    if (![...$("cfg-limite").options].some((o) => o.selected)) $("cfg-limite").value = "0";
    const s = estado.situacao;
    $("cfg-conta").textContent = s ? (s.apelido ? s.apelido + " · " : "") + s.email + (s.beta ? " · beta ativo" : " · sem código do beta") : "Sem conexão com o servidor";
    $("cfg-sobre").textContent = "Launcher " + estado.versao_launcher + " · Jogo " + (estado.versao_instalada || "não instalado") + " · Servidor " + estado.servidor;
  }
  document.querySelectorAll(".aba").forEach((a) => a.addEventListener("click", () => mostrar(a.dataset.ir)));
  $("cfg-limite").addEventListener("change", async () => {
    const kbps = parseInt($("cfg-limite").value, 10) || 0;
    await invoke("definir_limite", { kbps });
    estado.limite_kbps = kbps;
  });
  $("cfg-abrir").addEventListener("click", () => invoke("abrir_pasta_jogo").catch(() => {}));
  $("cfg-trocar").addEventListener("click", async () => {
    const p = await invoke("escolher_pasta");
    if (!p) return;
    try {
      await invoke("definir_pasta", { pasta: p });
      await recarregar();
      if (!estado.jogo_pronto) mostrar("instalar"); else carregarConfig();
    } catch (e) { $("cfg-verificar-txt").textContent = msg(e); }
  });
  $("cfg-verificar").addEventListener("click", () => {
    if (!estado.pasta_jogo) return mostrar("instalar");
    comecar(estado.pasta_jogo, "reparar");
  });
  $("cfg-sair").addEventListener("click", () => {
    $("confirma").hidden = false;
    $("confirma-nao").focus();
  });
  $("confirma-nao").addEventListener("click", () => ($("confirma").hidden = true));
  $("confirma-sim").addEventListener("click", async () => {
    $("confirma").hidden = true;
    await invoke("sair");
    await recarregar();
    mostrar("entrar");
  });
  document.addEventListener("keydown", (e) => { if (e.key === "Escape") $("confirma").hidden = true; });
  document.addEventListener("contextmenu", (e) => { if (!e.target.closest("input")) e.preventDefault(); });

  // ---------------------------------------------------------------- partida
  (async () => {
    try {
      await recarregar();
      mostrar(proximaTela());
    } catch (e) {
      mostrar("entrar");
      aviso("erro-entrar", msg(e));
    }
    // autoatualização do launcher: confere em silêncio; se tiver, instala e reinicia
    invoke("atualizar_launcher", { aplicar: false })
      .then((r) => { if (r && r.disponivel) invoke("atualizar_launcher", { aplicar: true }); })
      .catch(() => {});
  })();
}
