// Entrada do módulo: o Nakama chama InitModule ao ligar. Carrega os dados e registra todas as rotas.

let InitModule: nkruntime.InitModule = function (ctx, logger, nk, initializer) {
    // confere os dados já na partida (um arquivo quebrado impede o servidor de ligar, em vez de falhar no meio do jogo)
    carregarCatalogo(nk, logger);
    carregarChat(nk, logger);
    carregarLojas(nk, logger);
    carregarSkinsPipa(nk, logger);
    // Reserva os nomes já ocupados antes de aceitar cadastros; as chaves ficam no usuário de sistema após exclusões.
    reservarApelidosExistentes(nk);

    // jogo do jogador
    initializer.registerRpc("conta_estado", rpcContaEstado);
    initializer.registerRpc("conta_nascimento", rpcContaNascimento);
    initializer.registerRpc("responsavel_codigo", rpcResponsavelCodigo);
    initializer.registerRpc("responsavel_aceitar", rpcResponsavelAceitar);
    initializer.registerRpc("responsavel_controles", rpcResponsavelControles);
    initializer.registerRpc("equipar", rpcEquipar);
    initializer.registerRpc("loja_comprar", rpcLojaComprar);
    initializer.registerRpc("loja_comprar_equip", rpcLojaComprarEquip);
    initializer.registerRpc("equip_mover", rpcEquipMover);
    initializer.registerRpc("rubi_para_coin", rpcRubiParaCoin);
    initializer.registerRpc("bau_ofertas", rpcBauOfertas);
    initializer.registerRpc("bau_comprar", rpcBauComprar);
    initializer.registerRpc("lojas_estado", rpcLojasEstado);
    initializer.registerRpc("manobra_comprar", rpcManobraComprar);
    initializer.registerRpc("manobra_equipar", rpcManobraEquipar);
    initializer.registerRpc("manobra_desequipar", rpcManobraDesequipar);
    initializer.registerRpc("rodas_peca_comprar", rpcRodasPecaComprar);
    initializer.registerRpc("rodas_visual", rpcRodasVisual);
    initializer.registerRpc("bike_recuperar", rpcBikeRecuperar);
    initializer.registerRpc("pipa_skin_comprar", rpcPipaSkinComprar);
    initializer.registerRpc("pipa_skin_aplicar", rpcPipaSkinAplicar);
    initializer.registerRpc("equip_recuperar", rpcEquipRecuperar);
    initializer.registerRpc("equip_completar_linha", rpcEquipCompletarLinha);
    initializer.registerRpc("equip_aumentar_rabiola", rpcEquipAumentarRabiola);   // 11/12/2026 (item 3)
    initializer.registerRpc("equip_vender", rpcEquipVender);
    initializer.registerRpc("equip_restaurar", rpcEquipRestaurar);
    initializer.registerRpc("equip_equipar_pipa", rpcEquipEquiparPipa);
    initializer.registerRpc("equip_equipar_carretel", rpcEquipEquiparCarretel);
    initializer.registerRpc("equip_instalar_linha", rpcEquipInstalarLinha);
    initializer.registerRpc("equip_montar", rpcEquipMontar);
    initializer.registerRpc("equip_desmontar", rpcEquipDesmontar);
    initializer.registerRpc("diarias_estado", rpcDiariasEstado);
    initializer.registerRpc("cida_aceitar", rpcCidaAceitar);
    initializer.registerRpc("troca_propor", rpcTrocaPropor);
    initializer.registerRpc("troca_aceitar", rpcTrocaAceitar);
    initializer.registerRpc("troca_fechar", rpcTrocaFechar);
    initializer.registerRpc("cidade_entrar", rpcCidadeEntrar);
    initializer.registerRpc("cidade_passo", rpcCidadePasso);
    initializer.registerRpc("fatear_estado", rpcFatearEstado);
    // 12/12/2026: lobby online V4 (lobby.ts)
    initializer.registerRpc("avatar_salvar", rpcAvatarSalvar);
    initializer.registerRpc("lobby_presenca", rpcLobbyPresenca);
    initializer.registerRpc("amigos_lista", rpcAmigosLista);
    initializer.registerRpc("amigos_pedir", rpcAmigosPedir);
    initializer.registerRpc("amigos_responder", rpcAmigosResponder);
    initializer.registerRpc("grupo_estado", rpcGrupoEstado);
    initializer.registerRpc("grupo_convidar", rpcGrupoConvidar);
    initializer.registerRpc("grupo_responder", rpcGrupoResponder);
    initializer.registerRpc("grupo_cancelar", rpcGrupoCancelar);
    initializer.registerRpc("grupo_remover", rpcGrupoRemover);
    initializer.registerRpc("grupo_sair", rpcGrupoSair);
    initializer.registerRpc("sala_entrar", rpcSalaEntrar);
    initializer.registerRpc("sala_sair", rpcSalaSair);
    // Modo Online, decisões de 01/12/2026 (online.ts e moderacao.ts)
    initializer.registerRpc("boas_vindas_aceitar", rpcBoasVindasAceitar);
    initializer.registerRpc("boas_vindas_concluir", rpcBoasVindasConcluir);
    initializer.registerRpc("carretel_cor_comprar", rpcCarretelCorComprar);
    initializer.registerRpc("carretel_cor_equipar", rpcCarretelCorEquipar);
    initializer.registerRpc("equip_pipa_gratis", rpcEquipPipaGratis);
    // 02/12/2026 (lote 02/12, item 07): pipa cortada caída no mapa (pipa_caida.ts)
    initializer.registerRpc("equip_pipa_caiu", rpcEquipPipaCaiu);
    initializer.registerRpc("equip_linha_abandonar", rpcEquipLinhaAbandonar);
    initializer.registerRpc("equip_pipa_chao_pegar", rpcEquipPipaChaoPegar);
    initializer.registerRpc("pipa_chao_lista", rpcPipaChaoLista);
    initializer.registerRpc("pipa_chao_pegar_outro", rpcPipaChaoPegarOutro);
    initializer.registerRpc("moderacao_avisos_lidos", rpcModeracaoAvisosLidos);

    // só servidores (http_key + segredo)
    initializer.registerRpc("servidor_cidade_status", rpcServidorCidadeStatus);
    initializer.registerRpc("servidor_fatear_evento", rpcServidorFatearEvento);
    initializer.registerRpc("servidor_jogador", rpcServidorJogador);
    initializer.registerRpc("servidor_sala_status", rpcServidorSalaStatus);   // 12/12/2026: lobby V4
    initializer.registerRpc("servidor_recompensa", rpcServidorRecompensa);
    initializer.registerRpc("servidor_corte", rpcServidorCorte);
    initializer.registerRpc("servidor_cida", rpcServidorCida);
    initializer.registerRpc("servidor_equip_evento", rpcServidorEquipEvento);
    initializer.registerRpc("teste_relogio", rpcTesteRelogio);
    initializer.registerRpc("site_rubis_creditar", rpcSiteRubisCreditar);
    initializer.registerRpc("site_rubis_estornar", rpcSiteRubisEstornar);
    initializer.registerRpc("site_idade_verificada", rpcSiteIdadeVerificada);
    initializer.registerRpc("braip_postback", rpcBraipPostback);
    initializer.registerRpc("site_braip_config", rpcSiteBraipConfig);
    initializer.registerRpc("site_braip_avisos", rpcSiteBraipAvisos);
    initializer.registerRpc("site_braip_fundadores", rpcSiteBraipFundadores);

    // beta fechado (beta.ts; contrato em tools/online/CONTRATO_BETA.md)
    // públicas: o Caddy expõe POST /publico/<nome> e põe a http_key; recusam chamada com sessão
    initializer.registerRpc("publico_apelido_disponivel", rpcPublicoApelidoDisponivel);
    initializer.registerRpc("publico_cadastrar", rpcPublicoCadastrar);
    initializer.registerRpc("publico_confirmar_email", rpcPublicoConfirmarEmail);
    initializer.registerRpc("publico_reenviar_codigo", rpcPublicoReenviarCodigo);
    initializer.registerRpc("publico_senha_esqueci", rpcPublicoSenhaEsqueci);
    initializer.registerRpc("publico_senha_trocar", rpcPublicoSenhaTrocar);
    initializer.registerRpc("publico_bilhete_trocar", rpcPublicoBilheteTrocar);
    initializer.registerRpc("publico_google", rpcPublicoGoogle);
    initializer.registerRpc("publico_contas", rpcPublicoContas);   // contador de contas do site (contagem.ts)
    // com sessão, fora da trava (site e launcher)
    initializer.registerRpc("conta_situacao", rpcContaSituacao);
    initializer.registerRpc("conta_apoiador_telefone", rpcContaApoiadorTelefone);
    initializer.registerRpc("download_link", rpcDownloadLink);
    initializer.registerRpc("beta_ativar", rpcBetaAtivar);
    initializer.registerRpc("launcher_bilhete", rpcLauncherBilhete);
    // deploy/beta.sh (http_key + SEGREDO_SITE) e teste local
    initializer.registerRpc("admin_beta", rpcAdminBeta);
    initializer.registerRpc("admin_moderar", rpcAdminModerar);   // deploy/moderar.sh (moderacao.ts)
    initializer.registerRpc("teste_beta", rpcTesteBeta);
    // 09/12/2026: missões "A roda da Vila" (missoes.ts)
    initializer.registerRpc("missoes_estado", rpcMissoesEstado);
    initializer.registerRpc("missoes_aceitar", rpcMissoesAceitar);
    initializer.registerRpc("missoes_progresso", rpcMissoesProgresso);
    initializer.registerRpc("missoes_concluir", rpcMissoesConcluir);
    const vetor = vetorAwsSigV4(nk);
    if (!vetor.confere) logger.error("assinatura S3 (SigV4) NÃO confere com o exemplo da AWS: download_link vai gerar links errados %s", JSON.stringify(vetor));

    // login e chat
    initializer.registerBeforeAuthenticateEmail(antesLoginEmail);
    initializer.registerBeforeLinkEmail(proibidoParaJogador);
    initializer.registerBeforeUnlinkEmail(proibidoParaJogador);
    initializer.registerBeforeAuthenticateCustom(antesLoginCustom);
    initializer.registerBeforeLinkCustom(antesLigarCustom);
    initializer.registerBeforeUpdateAccount(antesAtualizarConta);
    initializer.registerBeforeWriteStorageObjects(proibidoParaJogador);
    initializer.registerBeforeDeleteStorageObjects(proibidoParaJogador);
    initializer.registerBeforeAuthenticateDevice(proibidoParaJogador);
    initializer.registerBeforeLinkDevice(proibidoParaJogador);
    // Google só pela rota /publico/google (confere o nosso GOOGLE_CLIENT_ID, idade e termos); direto no Nakama, não
    initializer.registerBeforeAuthenticateGoogle(proibidoParaJogador);
    initializer.registerBeforeLinkGoogle(proibidoParaJogador);
    initializer.registerBeforeAuthenticateApple(proibidoParaJogador);
    initializer.registerBeforeLinkApple(proibidoParaJogador);
    initializer.registerBeforeAuthenticateFacebook(proibidoParaJogador);
    initializer.registerBeforeLinkFacebook(proibidoParaJogador);
    initializer.registerBeforeAuthenticateFacebookInstantGame(proibidoParaJogador);
    initializer.registerBeforeLinkFacebookInstantGame(proibidoParaJogador);
    initializer.registerBeforeAuthenticateGameCenter(proibidoParaJogador);
    initializer.registerBeforeLinkGameCenter(proibidoParaJogador);
    initializer.registerBeforeAuthenticateSteam(proibidoParaJogador);
    initializer.registerBeforeLinkSteam(proibidoParaJogador);
    initializer.registerRtBefore("ChannelJoin", antesEntrarCanal);
    initializer.registerRtBefore("ChannelMessageSend", antesMandarMensagem);

    logger.info("Pipa Verse: módulo carregado");
};

