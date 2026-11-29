using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ErpArmin.Migrations
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Categoria",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nome = table.Column<string>(type: "varchar(80)", unicode: false, maxLength: 80, nullable: false),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categoria", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Pessoa",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nome = table.Column<string>(type: "varchar(150)", unicode: false, maxLength: 150, nullable: false),
                    TipoPessoa = table.Column<string>(type: "char(1)", unicode: false, fixedLength: true, maxLength: 1, nullable: false),
                    CpfCnpj = table.Column<string>(type: "varchar(14)", unicode: false, maxLength: 14, nullable: false),
                    EhCliente = table.Column<bool>(type: "bit", nullable: false),
                    EhFornecedor = table.Column<bool>(type: "bit", nullable: false),
                    Email = table.Column<string>(type: "varchar(150)", unicode: false, maxLength: 150, nullable: true),
                    Telefone = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true),
                    Logradouro = table.Column<string>(type: "varchar(150)", unicode: false, maxLength: 150, nullable: true),
                    Numero = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: true),
                    Bairro = table.Column<string>(type: "varchar(80)", unicode: false, maxLength: 80, nullable: true),
                    Cidade = table.Column<string>(type: "varchar(80)", unicode: false, maxLength: 80, nullable: true),
                    UF = table.Column<string>(type: "char(2)", unicode: false, fixedLength: true, maxLength: 2, nullable: true),
                    Cep = table.Column<string>(type: "char(8)", unicode: false, fixedLength: true, maxLength: 8, nullable: true),
                    Ativo = table.Column<bool>(type: "bit", nullable: false),
                    DataCadastro = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pessoa", x => x.Id);
                    table.CheckConstraint("CK_Pessoa_Papel", "[EhCliente] = 1 OR [EhFornecedor] = 1");
                    table.CheckConstraint("CK_Pessoa_TipoPessoa", "[TipoPessoa] IN ('F', 'J')");
                });

            migrationBuilder.CreateTable(
                name: "TipoMovimentacao",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Descricao = table.Column<string>(type: "varchar(60)", unicode: false, maxLength: 60, nullable: false),
                    Natureza = table.Column<string>(type: "char(1)", unicode: false, fixedLength: true, maxLength: 1, nullable: false),
                    GeraFinanceiro = table.Column<bool>(type: "bit", nullable: false),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TipoMovimentacao", x => x.Id);
                    table.CheckConstraint("CK_TipoMovimentacao_Natureza", "[Natureza] IN ('E', 'S')");
                });

            migrationBuilder.CreateTable(
                name: "Produto",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    CodigoBarras = table.Column<string>(type: "varchar(14)", unicode: false, maxLength: 14, nullable: true),
                    Nome = table.Column<string>(type: "varchar(120)", unicode: false, maxLength: 120, nullable: false),
                    Descricao = table.Column<string>(type: "varchar(500)", unicode: false, maxLength: 500, nullable: true),
                    CategoriaId = table.Column<int>(type: "int", nullable: true),
                    UnidadeMedida = table.Column<string>(type: "varchar(6)", unicode: false, maxLength: 6, nullable: false),
                    Peso = table.Column<decimal>(type: "decimal(18,3)", nullable: true),
                    Ncm = table.Column<string>(type: "char(8)", unicode: false, fixedLength: true, maxLength: 8, nullable: true),
                    FotoUrl = table.Column<string>(type: "varchar(300)", unicode: false, maxLength: 300, nullable: true),
                    PrecoCusto = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PrecoVenda = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    EstoqueAtual = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    EstoqueMinimo = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    Ativo = table.Column<bool>(type: "bit", nullable: false),
                    DataCadastro = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Produto", x => x.Id);
                    table.CheckConstraint("CK_Produto_Precos", "[PrecoCusto] >= 0 AND [PrecoVenda] >= 0");
                    table.ForeignKey(
                        name: "FK_Produto_Categoria_CategoriaId",
                        column: x => x.CategoriaId,
                        principalTable: "Categoria",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Movimento",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Descricao = table.Column<string>(type: "varchar(200)", unicode: false, maxLength: 200, nullable: false),
                    DataMovimento = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    PessoaId = table.Column<int>(type: "int", nullable: false),
                    TipoMovimentacaoId = table.Column<int>(type: "int", nullable: false),
                    ValorBruto = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ValorDesconto = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ValorJuros = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ValorFrete = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ValorTotal = table.Column<decimal>(type: "decimal(18,2)", nullable: false, computedColumnSql: "[ValorBruto] - [ValorDesconto] + [ValorJuros] + [ValorFrete]", stored: true),
                    FormaPagamento = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: true),
                    QuantidadeParcelas = table.Column<int>(type: "int", nullable: false),
                    PrimeiroVencimento = table.Column<DateTime>(type: "date", nullable: true),
                    Status = table.Column<string>(type: "char(1)", unicode: false, fixedLength: true, maxLength: 1, nullable: false),
                    Observacao = table.Column<string>(type: "varchar(500)", unicode: false, maxLength: 500, nullable: true),
                    DataCadastro = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Movimento", x => x.Id);
                    table.CheckConstraint("CK_Movimento_Parcelas", "[QuantidadeParcelas] BETWEEN 1 AND 48");
                    table.CheckConstraint("CK_Movimento_Status", "[Status] IN ('A', 'F', 'C')");
                    table.CheckConstraint("CK_Movimento_Valores", "[ValorBruto] >= 0 AND [ValorDesconto] >= 0 AND [ValorJuros] >= 0 AND [ValorFrete] >= 0");
                    table.ForeignKey(
                        name: "FK_Movimento_Pessoa_PessoaId",
                        column: x => x.PessoaId,
                        principalTable: "Pessoa",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Movimento_TipoMovimentacao_TipoMovimentacaoId",
                        column: x => x.TipoMovimentacaoId,
                        principalTable: "TipoMovimentacao",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "NotaFiscal",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MovimentoId = table.Column<int>(type: "int", nullable: false),
                    Numero = table.Column<int>(type: "int", nullable: false),
                    Serie = table.Column<short>(type: "smallint", nullable: false),
                    Modelo = table.Column<string>(type: "char(2)", unicode: false, fixedLength: true, maxLength: 2, nullable: false),
                    ChaveAcesso = table.Column<string>(type: "char(44)", unicode: false, fixedLength: true, maxLength: 44, nullable: true),
                    DataEmissao = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    ValorTotal = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Situacao = table.Column<string>(type: "char(1)", unicode: false, fixedLength: true, maxLength: 1, nullable: false),
                    XmlNota = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotaFiscal", x => x.Id);
                    table.CheckConstraint("CK_NotaFiscal_Situacao", "[Situacao] IN ('E', 'C')");
                    table.ForeignKey(
                        name: "FK_NotaFiscal_Movimento_MovimentoId",
                        column: x => x.MovimentoId,
                        principalTable: "Movimento",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProdutoMovimento",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MovimentoId = table.Column<int>(type: "int", nullable: false),
                    ProdutoId = table.Column<int>(type: "int", nullable: false),
                    Quantidade = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    ValorUnitario = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ValorDesconto = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ValorTotal = table.Column<decimal>(type: "decimal(18,2)", nullable: false, computedColumnSql: "CAST([Quantidade] * [ValorUnitario] - [ValorDesconto] AS DECIMAL(18,2))", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProdutoMovimento", x => x.Id);
                    table.CheckConstraint("CK_ProdutoMovimento_Valores", "[Quantidade] > 0 AND [ValorUnitario] >= 0 AND [ValorDesconto] >= 0");
                    table.ForeignKey(
                        name: "FK_ProdutoMovimento_Movimento_MovimentoId",
                        column: x => x.MovimentoId,
                        principalTable: "Movimento",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProdutoMovimento_Produto_ProdutoId",
                        column: x => x.ProdutoId,
                        principalTable: "Produto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TituloFinanceiro",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Tipo = table.Column<string>(type: "char(1)", unicode: false, fixedLength: true, maxLength: 1, nullable: false),
                    PessoaId = table.Column<int>(type: "int", nullable: false),
                    MovimentoId = table.Column<int>(type: "int", nullable: true),
                    Descricao = table.Column<string>(type: "varchar(200)", unicode: false, maxLength: 200, nullable: false),
                    NumeroParcela = table.Column<int>(type: "int", nullable: false),
                    TotalParcelas = table.Column<int>(type: "int", nullable: false),
                    DataEmissao = table.Column<DateTime>(type: "date", nullable: false),
                    DataVencimento = table.Column<DateTime>(type: "date", nullable: false),
                    Valor = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ValorPago = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    DataPagamento = table.Column<DateTime>(type: "date", nullable: true),
                    FormaPagamento = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: true),
                    Status = table.Column<string>(type: "char(1)", unicode: false, fixedLength: true, maxLength: 1, nullable: false),
                    Observacao = table.Column<string>(type: "varchar(500)", unicode: false, maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TituloFinanceiro", x => x.Id);
                    table.CheckConstraint("CK_TituloFinanceiro_Status", "[Status] IN ('A', 'P', 'C')");
                    table.CheckConstraint("CK_TituloFinanceiro_Tipo", "[Tipo] IN ('P', 'R')");
                    table.CheckConstraint("CK_TituloFinanceiro_Valor", "[Valor] > 0 AND ([ValorPago] IS NULL OR [ValorPago] >= 0)");
                    table.ForeignKey(
                        name: "FK_TituloFinanceiro_Movimento_MovimentoId",
                        column: x => x.MovimentoId,
                        principalTable: "Movimento",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TituloFinanceiro_Pessoa_PessoaId",
                        column: x => x.PessoaId,
                        principalTable: "Pessoa",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Categoria",
                columns: new[] { "Id", "Ativo", "Nome" },
                values: new object[,]
                {
                    { 1, true, "Geral" },
                    { 2, true, "Alimentos" },
                    { 3, true, "Bebidas" },
                    { 4, true, "Limpeza" },
                    { 5, true, "Eletrônicos" }
                });

            migrationBuilder.InsertData(
                table: "TipoMovimentacao",
                columns: new[] { "Id", "Ativo", "Descricao", "GeraFinanceiro", "Natureza" },
                values: new object[,]
                {
                    { 1, true, "Compra", true, "E" },
                    { 2, true, "Venda", true, "S" },
                    { 3, true, "Devolução de Cliente", false, "E" },
                    { 4, true, "Devolução a Fornecedor", false, "S" },
                    { 5, true, "Ajuste de Estoque +", false, "E" },
                    { 6, true, "Ajuste de Estoque -", false, "S" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Categoria_Nome",
                table: "Categoria",
                column: "Nome",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Movimento_DataMovimento",
                table: "Movimento",
                column: "DataMovimento");

            migrationBuilder.CreateIndex(
                name: "IX_Movimento_PessoaId",
                table: "Movimento",
                column: "PessoaId");

            migrationBuilder.CreateIndex(
                name: "IX_Movimento_TipoMovimentacaoId",
                table: "Movimento",
                column: "TipoMovimentacaoId");

            migrationBuilder.CreateIndex(
                name: "IX_NotaFiscal_ChaveAcesso",
                table: "NotaFiscal",
                column: "ChaveAcesso",
                unique: true,
                filter: "[ChaveAcesso] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_NotaFiscal_MovimentoId",
                table: "NotaFiscal",
                column: "MovimentoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NotaFiscal_Numero_Serie_Modelo",
                table: "NotaFiscal",
                columns: new[] { "Numero", "Serie", "Modelo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Pessoa_CpfCnpj",
                table: "Pessoa",
                column: "CpfCnpj",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Produto_CategoriaId",
                table: "Produto",
                column: "CategoriaId");

            migrationBuilder.CreateIndex(
                name: "IX_Produto_Codigo",
                table: "Produto",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Produto_CodigoBarras",
                table: "Produto",
                column: "CodigoBarras",
                unique: true,
                filter: "[CodigoBarras] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ProdutoMovimento_MovimentoId_ProdutoId",
                table: "ProdutoMovimento",
                columns: new[] { "MovimentoId", "ProdutoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProdutoMovimento_ProdutoId",
                table: "ProdutoMovimento",
                column: "ProdutoId");

            migrationBuilder.CreateIndex(
                name: "IX_TipoMovimentacao_Descricao",
                table: "TipoMovimentacao",
                column: "Descricao",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TituloFinanceiro_MovimentoId",
                table: "TituloFinanceiro",
                column: "MovimentoId");

            migrationBuilder.CreateIndex(
                name: "IX_TituloFinanceiro_PessoaId",
                table: "TituloFinanceiro",
                column: "PessoaId");

            migrationBuilder.CreateIndex(
                name: "IX_TituloFinanceiro_Tipo_Status_DataVencimento",
                table: "TituloFinanceiro",
                columns: new[] { "Tipo", "Status", "DataVencimento" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NotaFiscal");

            migrationBuilder.DropTable(
                name: "ProdutoMovimento");

            migrationBuilder.DropTable(
                name: "TituloFinanceiro");

            migrationBuilder.DropTable(
                name: "Produto");

            migrationBuilder.DropTable(
                name: "Movimento");

            migrationBuilder.DropTable(
                name: "Categoria");

            migrationBuilder.DropTable(
                name: "Pessoa");

            migrationBuilder.DropTable(
                name: "TipoMovimentacao");
        }
    }
}
