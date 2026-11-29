namespace ErpArmin.Services;

/// <summary>Erro de regra de negócio: a mensagem é mostrada ao usuário.</summary>
public class RegraNegocioException : Exception
{
    public RegraNegocioException(string mensagem) : base(mensagem)
    {
    }
}
