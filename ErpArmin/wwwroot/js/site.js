// Confirmação para botões com data-confirmar="mensagem"
document.addEventListener('submit', function (e) {
    const botao = e.submitter;
    const msg = (botao && botao.dataset.confirmar) || e.target.dataset.confirmar;
    if (msg && !window.confirm(msg)) e.preventDefault();
});

// Checkbox "marcar todos" (data-marcar-todos="nome-dos-checkboxes")
document.addEventListener('change', function (e) {
    const alvo = e.target.dataset.marcarTodos;
    if (!alvo) return;
    document.querySelectorAll('input[name="' + alvo + '"]').forEach(c => c.checked = e.target.checked);
});
