using ErpArmin.Observers;
using Microsoft.AspNetCore.Mvc;

namespace ErpArmin.Controllers;

/// <summary>Mensagens que aparecem no topo da próxima página (partial _Mensagens).</summary>
public abstract class BaseController : Controller
{
    protected void Sucesso(string mensagem) => TempData["Sucesso"] = mensagem;
    protected void Erro(string mensagem) => TempData["Erro"] = mensagem;

    /// <summary>Mostra na tela o que os observers fizeram.</summary>
    protected void MostrarAvisos(AvisosDaRequisicao avisos) => MostrarAvisos(avisos.Informacoes, avisos.Alertas);

    protected void MostrarAvisos(IEnumerable<string> informacoes, IEnumerable<string> alertas)
    {
        var info = informacoes.ToList();
        var alerta = alertas.ToList();
        if (info.Count > 0) TempData["Info"] = string.Join("\n", info);
        if (alerta.Count > 0) TempData["Alertas"] = string.Join("\n", alerta);
    }
}
