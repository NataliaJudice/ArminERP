using ErpArmin.Models;
using Microsoft.EntityFrameworkCore;

namespace ErpArmin.Data;

/// <summary>
/// Banco criado por Migrations (code-first).
/// Nomes de tabela, tamanhos e tipos decimais estão nas Data Annotations das entidades (pasta Models);
/// aqui ficam o que as annotations não cobrem: colunas calculadas, CHAR fixos, índices únicos,
/// CHECKs, comportamento de exclusão e os dados iniciais.
///
/// Comandos (na pasta do projeto):
///   dotnet tool restore
///   dotnet ef migrations add NomeDaMudanca
///   dotnet ef database update
/// </summary>
public class ErpContext : DbContext
{
    public ErpContext(DbContextOptions<ErpContext> options) : base(options)
    {
    }

    public DbSet<Pessoa> Pessoas => Set<Pessoa>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Produto> Produtos => Set<Produto>();
    public DbSet<TipoMovimentacao> TiposMovimentacao => Set<TipoMovimentacao>();
    public DbSet<Movimento> Movimentos => Set<Movimento>();
    public DbSet<ProdutoMovimento> ProdutosMovimento => Set<ProdutoMovimento>();
    public DbSet<NotaFiscal> NotasFiscais => Set<NotaFiscal>();
    public DbSet<TituloFinanceiro> TitulosFinanceiros => Set<TituloFinanceiro>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Textos como VARCHAR (não NVARCHAR), igual ao script original.
        configurationBuilder.Properties<string>().AreUnicode(false);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigurarPessoa(modelBuilder);
        ConfigurarTipoMovimentacao(modelBuilder);
        ConfigurarCategoria(modelBuilder);
        ConfigurarProduto(modelBuilder);
        ConfigurarMovimento(modelBuilder);
        ConfigurarProdutoMovimento(modelBuilder);
        ConfigurarNotaFiscal(modelBuilder);
        ConfigurarTituloFinanceiro(modelBuilder);

        // Por padrão o EF apaga em cascata os filhos obrigatórios. Num ERP isso é perigoso
        // (apagar uma pessoa apagaria os movimentos dela), então tudo vira RESTRICT,
        // menos os itens do movimento: apagar um movimento em aberto apaga os itens dele.
        foreach (var fk in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
        {
            var ehItemDoMovimento = fk.DeclaringEntityType.ClrType == typeof(ProdutoMovimento)
                                    && fk.PrincipalEntityType.ClrType == typeof(Movimento);
            fk.DeleteBehavior = ehItemDoMovimento ? DeleteBehavior.Cascade : DeleteBehavior.Restrict;
        }
    }

    private static void ConfigurarPessoa(ModelBuilder mb)
    {
        mb.Entity<Pessoa>(e =>
        {
            e.ToTable("Pessoa", t =>
            {
                t.HasCheckConstraint("CK_Pessoa_TipoPessoa", "[TipoPessoa] IN ('F', 'J')");
                t.HasCheckConstraint("CK_Pessoa_Papel", "[EhCliente] = 1 OR [EhFornecedor] = 1");
            });

            e.Property(p => p.TipoPessoa).IsFixedLength();
            e.Property(p => p.CpfCnpj).HasMaxLength(14);
            e.Property(p => p.UF).IsFixedLength();
            e.Property(p => p.Cep).HasMaxLength(8).IsFixedLength();
            e.Property(p => p.DataCadastro).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSDATETIME()");

            e.HasIndex(p => p.CpfCnpj).IsUnique();
        });
    }

    private static void ConfigurarTipoMovimentacao(ModelBuilder mb)
    {
        mb.Entity<TipoMovimentacao>(e =>
        {
            e.ToTable("TipoMovimentacao", t =>
                t.HasCheckConstraint("CK_TipoMovimentacao_Natureza", "[Natureza] IN ('E', 'S')"));

            e.Property(t => t.Natureza).IsFixedLength();
            e.HasIndex(t => t.Descricao).IsUnique();

            // Dados iniciais
            e.HasData(
                new { Id = 1, Descricao = "Compra", Natureza = Natureza.Entrada, GeraFinanceiro = true, Ativo = true },
                new { Id = 2, Descricao = "Venda", Natureza = Natureza.Saida, GeraFinanceiro = true, Ativo = true },
                new { Id = 3, Descricao = "Devolução de Cliente", Natureza = Natureza.Entrada, GeraFinanceiro = false, Ativo = true },
                new { Id = 4, Descricao = "Devolução a Fornecedor", Natureza = Natureza.Saida, GeraFinanceiro = false, Ativo = true },
                new { Id = 5, Descricao = "Ajuste de Estoque +", Natureza = Natureza.Entrada, GeraFinanceiro = false, Ativo = true },
                new { Id = 6, Descricao = "Ajuste de Estoque -", Natureza = Natureza.Saida, GeraFinanceiro = false, Ativo = true });
        });
    }

    private static void ConfigurarCategoria(ModelBuilder mb)
    {
        mb.Entity<Categoria>(e =>
        {
            e.HasIndex(c => c.Nome).IsUnique();

            e.HasData(
                new { Id = 1, Nome = "Geral", Ativo = true },
                new { Id = 2, Nome = "Alimentos", Ativo = true },
                new { Id = 3, Nome = "Bebidas", Ativo = true },
                new { Id = 4, Nome = "Limpeza", Ativo = true },
                new { Id = 5, Nome = "Eletrônicos", Ativo = true });
        });
    }

    private static void ConfigurarProduto(ModelBuilder mb)
    {
        mb.Entity<Produto>(e =>
        {
            e.ToTable("Produto", t =>
                t.HasCheckConstraint("CK_Produto_Precos", "[PrecoCusto] >= 0 AND [PrecoVenda] >= 0"));

            e.Property(p => p.Ncm).IsFixedLength();
            e.Property(p => p.DataCadastro).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSDATETIME()");

            e.HasIndex(p => p.Codigo).IsUnique();
            // EAN único, mas vários produtos podem não ter EAN
            e.HasIndex(p => p.CodigoBarras).IsUnique().HasFilter("[CodigoBarras] IS NOT NULL");
        });
    }

    private static void ConfigurarMovimento(ModelBuilder mb)
    {
        mb.Entity<Movimento>(e =>
        {
            e.ToTable("Movimento", t =>
            {
                t.HasCheckConstraint("CK_Movimento_Valores",
                    "[ValorBruto] >= 0 AND [ValorDesconto] >= 0 AND [ValorJuros] >= 0 AND [ValorFrete] >= 0");
                t.HasCheckConstraint("CK_Movimento_Parcelas", "[QuantidadeParcelas] BETWEEN 1 AND 48");
                t.HasCheckConstraint("CK_Movimento_Status", "[Status] IN ('A', 'F', 'C')");
            });

            e.Property(m => m.ValorTotal)
                .HasComputedColumnSql("[ValorBruto] - [ValorDesconto] + [ValorJuros] + [ValorFrete]", stored: true);
            e.Property(m => m.Status).IsFixedLength();
            e.Property(m => m.DataMovimento).HasColumnType("datetime2(0)");
            e.Property(m => m.DataCadastro).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSDATETIME()");

            e.HasIndex(m => m.DataMovimento);
        });
    }

    private static void ConfigurarProdutoMovimento(ModelBuilder mb)
    {
        mb.Entity<ProdutoMovimento>(e =>
        {
            e.ToTable("ProdutoMovimento", t =>
                t.HasCheckConstraint("CK_ProdutoMovimento_Valores",
                    "[Quantidade] > 0 AND [ValorUnitario] >= 0 AND [ValorDesconto] >= 0"));

            e.Property(i => i.ValorTotal)
                .HasComputedColumnSql("CAST([Quantidade] * [ValorUnitario] - [ValorDesconto] AS DECIMAL(18,2))", stored: true);

            e.HasIndex(i => new { i.MovimentoId, i.ProdutoId }).IsUnique();
        });
    }

    private static void ConfigurarNotaFiscal(ModelBuilder mb)
    {
        mb.Entity<NotaFiscal>(e =>
        {
            e.ToTable("NotaFiscal", t =>
                t.HasCheckConstraint("CK_NotaFiscal_Situacao", "[Situacao] IN ('E', 'C')"));

            e.Property(n => n.Modelo).IsFixedLength();
            e.Property(n => n.Situacao).IsFixedLength();
            e.Property(n => n.ChaveAcesso).HasMaxLength(44).IsFixedLength();
            e.Property(n => n.XmlNota).IsUnicode();
            e.Property(n => n.DataEmissao).HasColumnType("datetime2(0)");

            // 1 movimento = 1 nota
            e.HasOne(n => n.Movimento)
                .WithOne(m => m.NotaFiscal)
                .HasForeignKey<NotaFiscal>(n => n.MovimentoId);

            e.HasIndex(n => new { n.Numero, n.Serie, n.Modelo }).IsUnique();
            e.HasIndex(n => n.ChaveAcesso).IsUnique().HasFilter("[ChaveAcesso] IS NOT NULL");
        });
    }

    private static void ConfigurarTituloFinanceiro(ModelBuilder mb)
    {
        mb.Entity<TituloFinanceiro>(e =>
        {
            e.ToTable("TituloFinanceiro", t =>
            {
                t.HasCheckConstraint("CK_TituloFinanceiro_Tipo", "[Tipo] IN ('P', 'R')");
                t.HasCheckConstraint("CK_TituloFinanceiro_Status", "[Status] IN ('A', 'P', 'C')");
                t.HasCheckConstraint("CK_TituloFinanceiro_Valor", "[Valor] > 0 AND ([ValorPago] IS NULL OR [ValorPago] >= 0)");
            });

            e.Property(t => t.Tipo).IsFixedLength();
            e.Property(t => t.Status).IsFixedLength();

            e.HasIndex(t => new { t.Tipo, t.Status, t.DataVencimento });
        });
    }
}
