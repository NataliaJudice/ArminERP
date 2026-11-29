namespace ErpArmin.Services;

/// <summary>Salva a foto do produto em wwwroot/uploads/produtos e devolve a URL relativa.</summary>
public class FotoProdutoService
{
    private static readonly string[] ExtensoesPermitidas = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
    private const long TamanhoMaximo = 5 * 1024 * 1024; // 5 MB

    private readonly IWebHostEnvironment _env;

    public FotoProdutoService(IWebHostEnvironment env)
    {
        _env = env;
    }

    public async Task<string> SalvarAsync(IFormFile arquivo, CancellationToken ct = default)
    {
        var extensao = Path.GetExtension(arquivo.FileName).ToLowerInvariant();
        if (!ExtensoesPermitidas.Contains(extensao))
            throw new RegraNegocioException("A foto deve ser JPG, PNG, WEBP ou GIF.");
        if (arquivo.Length > TamanhoMaximo)
            throw new RegraNegocioException("A foto deve ter no máximo 5 MB.");

        var pasta = Path.Combine(_env.WebRootPath, "uploads", "produtos");
        Directory.CreateDirectory(pasta);

        var nome = $"{Guid.NewGuid():N}{extensao}";
        await using var destino = File.Create(Path.Combine(pasta, nome));
        await arquivo.CopyToAsync(destino, ct);

        return $"/uploads/produtos/{nome}";
    }

    public void Remover(string? url)
    {
        if (string.IsNullOrEmpty(url) || !url.StartsWith("/uploads/produtos/"))
            return;

        var caminho = Path.Combine(_env.WebRootPath, "uploads", "produtos", Path.GetFileName(url));
        if (File.Exists(caminho))
            File.Delete(caminho);
    }
}
