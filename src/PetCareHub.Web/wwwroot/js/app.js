/* PetCare Hub — utilitários compartilhados: cliente da API, sessão, navegação e estados de tela. */
(function () {
  "use strict";

  const API = (window.PETCARE_API || "http://localhost:5150").replace(/\/$/, "");
  const CHAVE_SESSAO = "petcare.sessao";

  // ---------------- Sessão ----------------
  function lerSessao() {
    try {
      const s = JSON.parse(localStorage.getItem(CHAVE_SESSAO) || "null");
      if (s && new Date(s.expiraEm) > new Date()) return s;
    } catch { /* armazenamento indisponível */ }
    return null;
  }
  function salvarSessao(s) { try { localStorage.setItem(CHAVE_SESSAO, JSON.stringify(s)); } catch { } }
  function sair() { try { localStorage.removeItem(CHAVE_SESSAO); } catch { } location.href = "login.html"; }

  // ---------------- Cliente HTTP ----------------
  class ApiError extends Error {
    constructor(status, corpo) {
      const msg = (corpo && (corpo.detail || corpo.title)) || `Erro ${status}`;
      super(msg);
      this.status = status;
      this.titulo = corpo && corpo.title;
      this.regra = corpo && corpo.regra;
      this.erros = corpo && corpo.errors;
    }
  }

  async function api(metodo, caminho, corpo) {
    const s = lerSessao();
    const headers = { Accept: "application/json" };
    if (corpo !== undefined) headers["Content-Type"] = "application/json";
    if (s) headers.Authorization = `Bearer ${s.token}`;

    let resp;
    try {
      resp = await fetch(API + caminho, { method: metodo, headers, body: corpo !== undefined ? JSON.stringify(corpo) : undefined });
    } catch {
      throw new ApiError(0, { title: "Sem conexão", detail: `Não foi possível falar com a API (${API}). Ela está em execução?` });
    }
    if (resp.status === 401 && s) { sair(); throw new ApiError(401, { detail: "Sessão expirada. Entre novamente." }); }
    const texto = await resp.text();
    let dados = null;
    if (texto) { try { dados = JSON.parse(texto); } catch { dados = { detail: texto }; } }
    if (!resp.ok) throw new ApiError(resp.status, dados);
    return dados;
  }

  // ---------------- Formatação ----------------
  const esc = (v) => String(v ?? "").replace(/[&<>"']/g, (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));
  const paraData = (iso) => new Date(String(iso).replace(/(\.\d{3})\d+/, "$1"));
  const fmt = {
    dinheiro: (v) => Number(v ?? 0).toLocaleString("pt-BR", { style: "currency", currency: "BRL" }),
    data: (d) => d ? new Date(d + "T00:00:00").toLocaleDateString("pt-BR") : "—",
    dataHora: (iso) => iso ? paraData(iso).toLocaleString("pt-BR", { dateStyle: "short", timeStyle: "short" }) : "—",
    hora: (iso) => iso ? paraData(iso).toLocaleTimeString("pt-BR", { hour: "2-digit", minute: "2-digit" }) : "—",
    hojeIso: () => { const d = new Date(); return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, "0")}-${String(d.getDate()).padStart(2, "0")}`; },
  };
  const ROTULOS = {
    Agendado: "Agendado", EmAtendimento: "Em atendimento", Concluido: "Concluído", Cancelado: "Cancelado", Faltou: "Faltou",
    Pendente: "Pendente", ParcialmentePago: "Parcialmente pago", Pago: "Pago",
    Administrador: "Administrador", Atendente: "Atendente", Veterinario: "Veterinário", Tutor: "Tutor",
    Dinheiro: "Dinheiro", Pix: "Pix", CartaoDebito: "Cartão de débito", CartaoCredito: "Cartão de crédito",
  };
  const rotulo = (v) => ROTULOS[v] || v;
  const badge = (status) => `<span class="badge rounded-pill badge-status status-${esc(status)}">${esc(rotulo(status))}</span>`;
  const param = (nome) => new URLSearchParams(location.search).get(nome);

  // ---------------- Estados de tela ----------------
  const ui = {
    carregando(el, msg = "Carregando…") {
      el.innerHTML = `<div class="estado" role="status"><div class="spinner-border text-primary mb-2"></div><div>${esc(msg)}</div></div>`;
    },
    vazio(el, msg, icone = "bi-inbox") {
      el.innerHTML = `<div class="estado"><i class="bi ${icone}"></i>${msg}</div>`;
    },
    erroHtml(err) {
      const regra = err.regra ? ` <span class="badge text-bg-dark regra">${esc(err.regra)}</span>` : "";
      const status = err.status ? ` <span class="text-body-secondary small">(HTTP ${err.status})</span>` : "";
      let lista = "";
      if (err.erros) {
        const itens = Object.values(err.erros).flat().map((m) => `<li>${esc(m)}</li>`).join("");
        lista = `<ul class="mb-0 mt-1">${itens}</ul>`;
      }
      return `<div class="alert alert-danger mb-0" role="alert"><i class="bi bi-exclamation-triangle-fill me-1"></i>
        <strong>${esc(err.titulo || "Não foi possível concluir")}</strong>${regra}${status}<div>${esc(err.message)}</div>${lista}</div>`;
    },
    erro(el, err) { el.innerHTML = ui.erroHtml(err); },
    toast(msg, tipo = "success") {
      let c = document.getElementById("toasts");
      if (!c) {
        c = document.createElement("div");
        c.id = "toasts";
        c.className = "toast-container position-fixed bottom-0 end-0 p-3";
        document.body.appendChild(c);
      }
      const t = document.createElement("div");
      t.className = `toast align-items-center text-bg-${tipo} border-0`;
      t.setAttribute("role", "status");
      t.innerHTML = `<div class="d-flex"><div class="toast-body">${esc(msg)}</div>
        <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast" aria-label="Fechar"></button></div>`;
      c.appendChild(t);
      new bootstrap.Toast(t, { delay: 4000 }).show();
      t.addEventListener("hidden.bs.toast", () => t.remove());
    },
    async ocupado(botao, fn) {
      const original = botao.innerHTML;
      botao.disabled = true;
      botao.innerHTML = `<span class="spinner-border spinner-border-sm me-1"></span>Aguarde…`;
      try { return await fn(); } finally { botao.disabled = false; botao.innerHTML = original; }
    },
  };

  // ---------------- Navegação por perfil ----------------
  const MENU = [
    { href: "index.html", texto: "Início", icone: "bi-house", perfis: null },
    { href: "cadastro-tutor.html", texto: "Cadastrar tutor", icone: "bi-person-plus", perfis: ["Atendente", "Administrador"] },
    { href: "tutores.html", texto: "Tutores", icone: "bi-people", perfis: ["Tutor", "Atendente", "Administrador"] },
    { href: "animais.html", texto: "Animais", icone: "bi-heart-pulse", perfis: ["Tutor", "Atendente", "Veterinario", "Administrador"] },
    { href: "agendar.html", texto: "Agendar", icone: "bi-calendar-plus", perfis: ["Tutor", "Atendente", "Administrador"] },
    { href: "agenda.html", texto: "Agenda", icone: "bi-calendar3", perfis: ["Tutor", "Atendente", "Veterinario", "Administrador"] },
    { href: "financeiro.html", texto: "Financeiro", icone: "bi-cash-coin", perfis: ["Tutor", "Atendente", "Administrador"] },
    { href: "admin.html", texto: "Administração", icone: "bi-gear", perfis: ["Administrador"] },
  ];

  function renderNav() {
    const s = lerSessao();
    const atual = location.pathname.split("/").pop() || "index.html";
    const perfil = s && s.usuario.perfil;
    const itens = s ? MENU.filter((m) => !m.perfis || m.perfis.includes(perfil)) : [{ href: "index.html", texto: "Catálogo", icone: "bi-book" }];
    const links = itens.map((m) => `<li class="nav-item"><a class="nav-link ${m.href === atual ? "active" : ""}" ${m.href === atual ? 'aria-current="page"' : ""} href="${m.href}"><i class="bi ${m.icone} me-1"></i>${m.texto}</a></li>`).join("");
    const direita = s
      ? `<span class="navbar-text text-white-50 small me-2"><i class="bi bi-person-circle me-1"></i>${esc(s.usuario.nome)} · ${esc(rotulo(perfil))}</span>
         <button class="btn btn-sm btn-light" id="btnSair"><i class="bi bi-box-arrow-right me-1"></i>Sair</button>`
      : `<a class="btn btn-sm btn-outline-light me-2" href="cadastro-tutor.html">Cadastre-se</a><a class="btn btn-sm btn-light" href="login.html">Entrar</a>`;

    const nav = document.createElement("nav");
    nav.className = "navbar navbar-expand-lg navbar-dark navbar-pc mb-4";
    nav.innerHTML = `<div class="container">
      <a class="navbar-brand" href="index.html"><i class="bi bi-heart-pulse-fill me-1"></i>PetCare Hub</a>
      <button class="navbar-toggler" type="button" data-bs-toggle="collapse" data-bs-target="#menu" aria-controls="menu" aria-expanded="false" aria-label="Abrir menu"><span class="navbar-toggler-icon"></span></button>
      <div class="collapse navbar-collapse" id="menu">
        <ul class="navbar-nav me-auto">${links}</ul>
        <div class="d-flex flex-wrap align-items-center gap-1 py-2 py-lg-0">${direita}</div>
      </div></div>`;
    document.body.prepend(nav);
    const b = document.getElementById("btnSair");
    if (b) b.addEventListener("click", sair);

    const rodape = document.createElement("footer");
    rodape.className = "container py-4 text-center";
    rodape.innerHTML = `PetCare Hub · Tópicos em Programação III · Endereços via <a href="https://viacep.com.br" target="_blank" rel="noopener">ViaCEP</a>`;
    document.body.appendChild(rodape);
  }

  /** Exige login (e, opcionalmente, um dos perfis). Retorna a sessão ou null (já redirecionou / mostrou aviso). */
  function exigirLogin(perfis) {
    const s = lerSessao();
    if (!s) { location.href = "login.html?voltar=" + encodeURIComponent(location.pathname.split("/").pop() + location.search); return null; }
    if (perfis && !perfis.includes(s.usuario.perfil)) {
      const main = document.querySelector("main");
      if (main) main.innerHTML = `<div class="alert alert-warning"><i class="bi bi-shield-lock me-1"></i>Seu perfil (${esc(rotulo(s.usuario.perfil))}) não tem acesso a esta tela.</div>`;
      return null;
    }
    return s;
  }

  document.addEventListener("DOMContentLoaded", renderNav);

  window.App = { API, api, ApiError, lerSessao, salvarSessao, sair, exigirLogin, esc, fmt, rotulo, badge, param, ui };
})();
