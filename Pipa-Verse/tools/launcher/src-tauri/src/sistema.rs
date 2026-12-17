//! Coisas do Windows: discos e espaço livre, DPAPI para a sessão, registro.

use serde::Serialize;
use std::path::Path;

#[derive(Debug, Clone, Serialize)]
pub struct Disco {
    pub raiz: String,
    pub livre: u64,
    pub total: u64,
}

fn largo(s: &str) -> Vec<u16> {
    s.encode_utf16().chain(std::iter::once(0)).collect()
}

#[cfg(windows)]
pub fn livre_em(p: &Path) -> Option<u64> {
    use windows_sys::Win32::Storage::FileSystem::GetDiskFreeSpaceExW;
    let w = largo(&p.to_string_lossy());
    let (mut livre, mut total, mut _tl) = (0u64, 0u64, 0u64);
    let ok = unsafe { GetDiskFreeSpaceExW(w.as_ptr(), &mut livre, &mut total, &mut _tl) };
    (ok != 0).then_some(livre)
}

#[cfg(not(windows))]
pub fn livre_em(_p: &Path) -> Option<u64> {
    None
}

/// Discos fixos (HD/SSD) com o espaço livre de cada um.
#[cfg(windows)]
pub fn discos() -> Vec<Disco> {
    use windows_sys::Win32::Storage::FileSystem::{GetDiskFreeSpaceExW, GetDriveTypeW, GetLogicalDrives};
    const DRIVE_FIXED: u32 = 3;
    let mascara = unsafe { GetLogicalDrives() };
    let mut v = Vec::new();
    for i in 0..26u32 {
        if mascara & (1 << i) == 0 {
            continue;
        }
        let raiz = format!("{}:\\", (b'A' + i as u8) as char);
        let w = largo(&raiz);
        if unsafe { GetDriveTypeW(w.as_ptr()) } != DRIVE_FIXED {
            continue;
        }
        let (mut livre, mut total, mut _tl) = (0u64, 0u64, 0u64);
        if unsafe { GetDiskFreeSpaceExW(w.as_ptr(), &mut livre, &mut total, &mut _tl) } != 0 {
            v.push(Disco { raiz, livre, total });
        }
    }
    v
}

#[cfg(not(windows))]
pub fn discos() -> Vec<Disco> {
    vec![]
}

/// Pasta sugerida: no disco com mais espaço livre.
pub fn pasta_sugerida() -> String {
    let d = discos().into_iter().max_by_key(|d| d.livre);
    match d {
        Some(d) => format!("{}Jogos\\Pipa Verso", d.raiz),
        None => "C:\\Jogos\\Pipa Verso".into(),
    }
}

// ------------------------------------------------------------------ DPAPI

#[cfg(windows)]
fn dpapi(dados: &[u8], proteger: bool) -> Option<Vec<u8>> {
    use windows_sys::Win32::Foundation::LocalFree;
    use windows_sys::Win32::Security::Cryptography::{
        CryptProtectData, CryptUnprotectData, CRYPTPROTECT_UI_FORBIDDEN, CRYPT_INTEGER_BLOB,
    };
    // entropia fixa do launcher: outro programa do mesmo usuário não abre a sessão por engano
    let entropia = b"PipaVerso.Launcher.Sessao.v1";
    let ent = CRYPT_INTEGER_BLOB { cbData: entropia.len() as u32, pbData: entropia.as_ptr() as *mut u8 };
    let entrada = CRYPT_INTEGER_BLOB { cbData: dados.len() as u32, pbData: dados.as_ptr() as *mut u8 };
    let mut saida = CRYPT_INTEGER_BLOB { cbData: 0, pbData: std::ptr::null_mut() };
    let ok = unsafe {
        if proteger {
            CryptProtectData(&entrada, std::ptr::null(), &ent, std::ptr::null(), std::ptr::null(), CRYPTPROTECT_UI_FORBIDDEN, &mut saida)
        } else {
            CryptUnprotectData(&entrada, std::ptr::null_mut(), &ent, std::ptr::null(), std::ptr::null(), CRYPTPROTECT_UI_FORBIDDEN, &mut saida)
        }
    };
    if ok == 0 {
        return None;
    }
    let v = unsafe { std::slice::from_raw_parts(saida.pbData, saida.cbData as usize).to_vec() };
    unsafe { LocalFree(saida.pbData as _) };
    Some(v)
}

/// Criptografa com a conta do Windows do usuário (DPAPI).
pub fn proteger(dados: &[u8]) -> Option<Vec<u8>> {
    #[cfg(windows)]
    return dpapi(dados, true);
    #[cfg(not(windows))]
    None
}

pub fn desproteger(dados: &[u8]) -> Option<Vec<u8>> {
    #[cfg(windows)]
    return dpapi(dados, false);
    #[cfg(not(windows))]
    None
}

// ------------------------------------------------------------------ registro

const CHAVE_REG: &str = "Software\\PipaVerso";

/// O desinstalador lê esta pasta para perguntar se apaga o jogo também.
pub fn registrar_pasta_jogo(pasta: &str) {
    #[cfg(windows)]
    {
        let hkcu = winreg::RegKey::predef(winreg::enums::HKEY_CURRENT_USER);
        if let Ok((k, _)) = hkcu.create_subkey(CHAVE_REG) {
            let _ = k.set_value("PastaJogo", &pasta.to_string());
        }
    }
}

pub fn pasta_jogo_registrada() -> Option<String> {
    #[cfg(windows)]
    {
        let hkcu = winreg::RegKey::predef(winreg::enums::HKEY_CURRENT_USER);
        let k = hkcu.open_subkey(CHAVE_REG).ok()?;
        return k.get_value::<String, _>("PastaJogo").ok().filter(|s| !s.is_empty());
    }
    #[cfg(not(windows))]
    None
}
