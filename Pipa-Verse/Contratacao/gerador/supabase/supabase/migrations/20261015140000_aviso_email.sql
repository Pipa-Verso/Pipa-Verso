-- Aviso por e-mail (Resend) a cada inscrição nova, com o link da ficha preenchida.
-- A chave do Resend fica no Vault (nome 'resend_api_key'); sem ela, nada é enviado.
-- O envio é assíncrono (pg_net) e nunca impede a inscrição de ser gravada.
create extension if not exists pg_net with schema extensions;

create or replace function public.avisar_inscricao()
returns trigger
language plpgsql
security definer
set search_path = ''
as $$
declare
  chave   text;
  arquivo text;
  link    text;
  tri     text := '';
  k       text;
  v       text;
  corpo   jsonb;
begin
  select decrypted_secret into chave from vault.decrypted_secrets where name = 'resend_api_key' limit 1;
  if chave is null then
    return new;
  end if;

  arquivo := case new.slug
    when 'artista3d'     then 'PipaVerse_Vaga_Artista3D_Personagens.html'
    when 'animador3d'    then 'PipaVerse_Vaga_Animador3D_Cutscenes.html'
    when 'socialmedia'   then 'PipaVerse_Vaga_SocialMedia.html'
    when 'desenvolvedor' then 'PipaVerse_Vaga_Desenvolvedor_Unity.html'
  end;
  link := 'https://pipaverse-vagas.vercel.app/' || arquivo || '?ver=' || new.token;

  for k, v in select key, value #>> '{}' from jsonb_each(coalesce(new.triagem, '{}'::jsonb)) loop
    tri := tri || '<li><b>' || public.html_escapar(replace(k, '_', ' ')) || ':</b> '
               || public.html_escapar(replace(replace(v, 'true', 'sim'), 'false', 'não')) || '</li>';
  end loop;

  corpo := jsonb_build_object(
    'from', 'Vagas Pipa Verse <onboarding@resend.dev>',
    'to', jsonb_build_array('pipaverse@proton.me'),
    'subject', 'Nova inscrição: ' || new.vaga || ' — ' || new.nome,
    'html',
      '<div style="font-family:Arial,sans-serif;max-width:560px;color:#26253a">'
      || '<h2 style="margin:0 0 4px">🪁 Nova inscrição</h2>'
      || '<p style="margin:0 0 16px;color:#646074">' || public.html_escapar(new.vaga) || '</p>'
      || '<p style="margin:0"><b>' || public.html_escapar(new.nome) || '</b></p>'
      || '<p style="margin:4px 0">' || public.html_escapar(new.email) || ' · ' || public.html_escapar(coalesce(new.whatsapp, '')) || '</p>'
      || '<p style="margin:4px 0 12px">' || public.html_escapar(coalesce(new.cidade, '')) || '</p>'
      || '<ul style="padding-left:18px">' || tri || '</ul>'
      || '<p style="margin:20px 0"><a href="' || link || '" style="background:#ff9d45;color:#fff;text-decoration:none;padding:12px 20px;border-radius:12px;font-weight:bold">Abrir a candidatura preenchida</a></p>'
      || '<p style="font-size:12px;color:#7d788d">Recebida em ' || to_char(new.criado_em at time zone 'America/Sao_Paulo', 'DD/MM/YYYY HH24:MI') || '. Responda este e-mail para falar com o candidato.</p>'
      || '</div>'
  );
  if new.email ~* '^[^@\s<>]+@[^@\s<>]+\.[^@\s<>]+$' then
    corpo := corpo || jsonb_build_object('reply_to', new.email);
  end if;

  perform net.http_post(
    url     := 'https://api.resend.com/emails',
    headers := jsonb_build_object('Authorization', 'Bearer ' || chave, 'Content-Type', 'application/json'),
    body    := corpo
  );
  return new;
exception when others then
  raise warning 'aviso de inscrição falhou: %', sqlerrm;
  return new;
end;
$$;

create or replace function public.html_escapar(t text)
returns text
language sql
immutable
set search_path = ''
as $$
  select replace(replace(replace(replace(coalesce(t, ''), '&', '&amp;'), '<', '&lt;'), '>', '&gt;'), '"', '&quot;');
$$;

revoke execute on function public.avisar_inscricao() from public, anon, authenticated;
revoke execute on function public.html_escapar(text) from public, anon, authenticated;

drop trigger if exists avisar_inscricao on public.inscricoes;
create trigger avisar_inscricao
  after insert on public.inscricoes
  for each row execute function public.avisar_inscricao();
