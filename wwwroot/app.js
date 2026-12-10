// Utilitários chamados pelo Blazor via JS interop.
window.appPrint = () => window.print();

window.appDownload = (fileName, mime, base64) => {
    const a = document.createElement('a');
    a.href = `data:${mime};base64,${base64}`;
    a.download = fileName;
    document.body.appendChild(a);
    a.click();
    a.remove();
};

// Rascunho da proposta guardado no navegador: o trabalho em andamento sobrevive
// a um F5 ou a abrir /servicos/pricing direto na barra de endereços.
const RASCUNHO = 'howden-servicos-rascunho';

window.appSaveDraft = (json) => {
    try { localStorage.setItem(RASCUNHO, json); } catch { /* modo privativo: ignora */ }
};

window.appLoadDraft = () => {
    try { return localStorage.getItem(RASCUNHO) || ''; } catch { return ''; }
};

window.appClearDraft = () => {
    try { localStorage.removeItem(RASCUNHO); } catch { /* ignora */ }
};

// Sincronização entre guias do navegador: o evento 'storage' dispara nas OUTRAS
// guias quando esta grava o rascunho — a página avisada recarrega o estado.
let draftRef = null;
window.appWatchDraft = (ref) => { draftRef = ref; };
window.addEventListener('storage', (e) => {
    if (e.key === RASCUNHO && e.newValue && draftRef) {
        draftRef.invokeMethodAsync('DraftAtualizado', e.newValue);
    }
});

// ---- Largura das colunas ajustável ----
// Nas tabelas da proposta (.doc-tbl) e do pricing (.grid), arraste a borda
// direita do cabeçalho de uma coluna para alargar ou estreitar. Duplo clique
// na borda volta a coluna ao tamanho automático. A largura fica guardada neste
// navegador (por tela e por tabela) e volta na próxima vez.
(() => {
    const SELETOR = 'table.doc-tbl, table.grid';
    const CHAVE = 'howden-servicos-colunas';
    const ler = () => { try { return JSON.parse(localStorage.getItem(CHAVE) || '{}'); } catch { return {}; } };
    const gravar = (o) => { try { localStorage.setItem(CHAVE, JSON.stringify(o)); } catch { /* ignora */ } };

    // identifica a tabela pela tela + ordem + títulos das colunas (sobrevive a re-render do Blazor)
    const idDa = (t) => {
        const todas = [...document.querySelectorAll(SELETOR)];
        const ths = [...t.querySelectorAll('thead th, tr:first-child th')].map(th => th.textContent.trim()).join('|');
        return location.pathname + '#' + todas.indexOf(t) + ':' + ths;
    };
    const cabecalhos = (t) => [...(t.tHead ? t.tHead.rows[0].cells : (t.rows[0] ? t.rows[0].cells : []))]
        .filter(c => c.tagName === 'TH');

    const aplicar = (t) => {
        const salvo = ler()[idDa(t)];
        if (!salvo) return;
        const ths = cabecalhos(t);
        ths.forEach((th, i) => { if (salvo[i]) { th.style.width = salvo[i] + 'px'; th.style.minWidth = salvo[i] + 'px'; } });
    };

    const guardar = (t) => {
        const o = ler();
        o[idDa(t)] = cabecalhos(t).map(th => th.style.width ? parseFloat(th.style.width) : 0);
        gravar(o);
    };

    const preparar = (t) => {
        const ths = cabecalhos(t);
        if (ths.length === 0) return;
        ths.forEach((th) => {
            if (th.querySelector(':scope > .col-alca')) return;
            th.classList.add('col-ajustavel');
            const alca = document.createElement('span');
            alca.className = 'col-alca no-print';
            alca.title = 'Arraste para ajustar a largura · duplo clique volta ao automático';
            th.appendChild(alca);

            alca.addEventListener('mousedown', (e) => {
                e.preventDefault(); e.stopPropagation();
                const inicioX = e.clientX, inicioW = th.getBoundingClientRect().width;
                document.body.classList.add('col-arrastando');
                const mover = (ev) => {
                    const w = Math.max(30, Math.round(inicioW + ev.clientX - inicioX));
                    th.style.width = w + 'px'; th.style.minWidth = w + 'px';
                };
                const soltar = () => {
                    document.removeEventListener('mousemove', mover);
                    document.removeEventListener('mouseup', soltar);
                    document.body.classList.remove('col-arrastando');
                    guardar(t);
                };
                document.addEventListener('mousemove', mover);
                document.addEventListener('mouseup', soltar);
            });
            alca.addEventListener('dblclick', (e) => {
                e.preventDefault(); e.stopPropagation();
                th.style.width = ''; th.style.minWidth = '';
                guardar(t);
            });
        });
        if (!t.dataset.colunasAplicadas) { t.dataset.colunasAplicadas = '1'; aplicar(t); }
    };

    const varrer = () => document.querySelectorAll(SELETOR).forEach(preparar);
    let agendado = false;
    new MutationObserver(() => {
        if (agendado) return;
        agendado = true;
        requestAnimationFrame(() => { agendado = false; varrer(); });
    }).observe(document.documentElement, { childList: true, subtree: true });
    document.addEventListener('DOMContentLoaded', varrer);
})();
