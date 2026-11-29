/* =============================================================
   Script de criação do banco - ERP Armin (SQL Server)
   Versão 2: Categoria, TituloFinanceiro (contas a pagar / recebíveis)
   e os campos das telas do wireframe.

   O PROJETO AGORA CRIA O BANCO POR MIGRATIONS (dotnet ef database update,
   banco "ErpArmin" no LocalDB). Este script fica só como referência do modelo.

   ATENÇÃO: o bloco "LIMPEZA" apaga as tabelas se elas já existirem
   (e os dados junto). Use só em ambiente de estudo/desenvolvimento.
   ============================================================= */

IF DB_ID('ControleMovimento') IS NULL
    CREATE DATABASE ControleMovimento;
GO

USE ControleMovimento;
GO

/* ----------------------------- LIMPEZA ----------------------------- */
DROP TABLE IF EXISTS TituloFinanceiro;
DROP TABLE IF EXISTS NotaFiscal;
DROP TABLE IF EXISTS ProdutoMovimento;
DROP TABLE IF EXISTS Movimento;
DROP TABLE IF EXISTS Produto;
DROP TABLE IF EXISTS Categoria;
DROP TABLE IF EXISTS TipoMovimentacao;
DROP TABLE IF EXISTS Pessoa;
GO

/* -------------------------------------------------------------
   PESSOA  (clientes e fornecedores na mesma tabela)
   1 Pessoa executa N Movimentos
   ------------------------------------------------------------- */
CREATE TABLE Pessoa (
    Id              INT IDENTITY(1,1)   NOT NULL,
    Nome            VARCHAR(150)        NOT NULL,
    TipoPessoa      CHAR(1)             NOT NULL,   -- F = Física, J = Jurídica
    CpfCnpj         VARCHAR(14)         NOT NULL,   -- só números
    EhCliente       BIT                 NOT NULL CONSTRAINT DF_Pessoa_EhCliente DEFAULT (1),
    EhFornecedor    BIT                 NOT NULL CONSTRAINT DF_Pessoa_EhFornecedor DEFAULT (0),
    Email           VARCHAR(150)        NULL,
    Telefone        VARCHAR(20)         NULL,
    Logradouro      VARCHAR(150)        NULL,
    Numero          VARCHAR(10)         NULL,
    Bairro          VARCHAR(80)         NULL,
    Cidade          VARCHAR(80)         NULL,
    UF              CHAR(2)             NULL,
    Cep             CHAR(8)             NULL,
    Ativo           BIT                 NOT NULL CONSTRAINT DF_Pessoa_Ativo DEFAULT (1),
    DataCadastro    DATETIME2(0)        NOT NULL CONSTRAINT DF_Pessoa_DataCadastro DEFAULT (SYSDATETIME()),

    CONSTRAINT PK_Pessoa PRIMARY KEY (Id),
    CONSTRAINT UQ_Pessoa_CpfCnpj UNIQUE (CpfCnpj),
    CONSTRAINT CK_Pessoa_TipoPessoa CHECK (TipoPessoa IN ('F', 'J')),
    CONSTRAINT CK_Pessoa_Papel CHECK (EhCliente = 1 OR EhFornecedor = 1)
);
GO

/* -------------------------------------------------------------
   TIPO MOVIMENTACAO  (1 Tipo categoriza N Movimentos)
   GeraFinanceiro: se 1, ao finalizar o movimento são criadas
   contas a pagar (entrada) ou a receber (saída) pelo FinanceiroObserver.
   ------------------------------------------------------------- */
CREATE TABLE TipoMovimentacao (
    Id              INT IDENTITY(1,1)   NOT NULL,
    Descricao       VARCHAR(60)         NOT NULL,
    Natureza        CHAR(1)             NOT NULL,   -- E = Entrada, S = Saída
    GeraFinanceiro  BIT                 NOT NULL CONSTRAINT DF_TipoMov_GeraFin DEFAULT (1),
    Ativo           BIT                 NOT NULL CONSTRAINT DF_TipoMov_Ativo DEFAULT (1),

    CONSTRAINT PK_TipoMovimentacao PRIMARY KEY (Id),
    CONSTRAINT UQ_TipoMovimentacao_Descricao UNIQUE (Descricao),
    CONSTRAINT CK_TipoMovimentacao_Natureza CHECK (Natureza IN ('E', 'S'))
);
GO

/* -------------------------------------------------------------
   CATEGORIA DE PRODUTO
   ------------------------------------------------------------- */
CREATE TABLE Categoria (
    Id              INT IDENTITY(1,1)   NOT NULL,
    Nome            VARCHAR(80)         NOT NULL,
    Ativo           BIT                 NOT NULL CONSTRAINT DF_Categoria_Ativo DEFAULT (1),

    CONSTRAINT PK_Categoria PRIMARY KEY (Id),
    CONSTRAINT UQ_Categoria_Nome UNIQUE (Nome)
);
GO

/* -------------------------------------------------------------
   PRODUTO
   ------------------------------------------------------------- */
CREATE TABLE Produto (
    Id              INT IDENTITY(1,1)   NOT NULL,
    Codigo          VARCHAR(30)         NOT NULL,   -- código interno / SKU
    CodigoBarras    VARCHAR(14)         NULL,       -- EAN/GTIN
    Nome            VARCHAR(120)        NOT NULL,
    Descricao       VARCHAR(500)        NULL,
    CategoriaId     INT                 NULL,
    UnidadeMedida   VARCHAR(6)          NOT NULL CONSTRAINT DF_Produto_Unidade DEFAULT ('UN'),
    Peso            DECIMAL(18,3)       NULL,       -- em kg
    Ncm             CHAR(8)             NULL,       -- usado na nota fiscal
    FotoUrl         VARCHAR(300)        NULL,       -- caminho da imagem em wwwroot/uploads
    PrecoCusto      DECIMAL(18,2)       NOT NULL CONSTRAINT DF_Produto_PrecoCusto DEFAULT (0),
    PrecoVenda      DECIMAL(18,2)       NOT NULL CONSTRAINT DF_Produto_PrecoVenda DEFAULT (0),
    EstoqueAtual    DECIMAL(18,3)       NOT NULL CONSTRAINT DF_Produto_Estoque DEFAULT (0),
    EstoqueMinimo   DECIMAL(18,3)       NOT NULL CONSTRAINT DF_Produto_EstoqueMin DEFAULT (0),
    Ativo           BIT                 NOT NULL CONSTRAINT DF_Produto_Ativo DEFAULT (1),
    DataCadastro    DATETIME2(0)        NOT NULL CONSTRAINT DF_Produto_DataCadastro DEFAULT (SYSDATETIME()),

    CONSTRAINT PK_Produto PRIMARY KEY (Id),
    CONSTRAINT UQ_Produto_Codigo UNIQUE (Codigo),
    CONSTRAINT FK_Produto_Categoria FOREIGN KEY (CategoriaId) REFERENCES Categoria (Id),
    CONSTRAINT CK_Produto_Precos CHECK (PrecoCusto >= 0 AND PrecoVenda >= 0)
);
GO

CREATE INDEX IX_Produto_CategoriaId ON Produto (CategoriaId);
-- EAN único, mas vários produtos podem não ter EAN (NULL)
CREATE UNIQUE INDEX UX_Produto_CodigoBarras ON Produto (CodigoBarras) WHERE CodigoBarras IS NOT NULL;
GO

/* -------------------------------------------------------------
   MOVIMENTO  (entradas e saídas)
   ------------------------------------------------------------- */
CREATE TABLE Movimento (
    Id                  INT IDENTITY(1,1)   NOT NULL,
    Descricao           VARCHAR(200)        NOT NULL,
    DataMovimento       DATETIME2(0)        NOT NULL CONSTRAINT DF_Movimento_Data DEFAULT (SYSDATETIME()),
    PessoaId            INT                 NOT NULL,   -- cliente (saída) ou fornecedor (entrada)
    TipoMovimentacaoId  INT                 NOT NULL,
    ValorBruto          DECIMAL(18,2)       NOT NULL CONSTRAINT DF_Movimento_ValorBruto DEFAULT (0), -- soma dos itens
    ValorDesconto       DECIMAL(18,2)       NOT NULL CONSTRAINT DF_Movimento_Desconto DEFAULT (0),
    ValorJuros          DECIMAL(18,2)       NOT NULL CONSTRAINT DF_Movimento_Juros DEFAULT (0),
    ValorFrete          DECIMAL(18,2)       NOT NULL CONSTRAINT DF_Movimento_Frete DEFAULT (0),
    ValorTotal          AS (ValorBruto - ValorDesconto + ValorJuros + ValorFrete) PERSISTED,
    FormaPagamento      VARCHAR(30)         NULL,       -- Dinheiro, Pix, Cartão, Boleto...
    QuantidadeParcelas  INT                 NOT NULL CONSTRAINT DF_Movimento_Parcelas DEFAULT (1),
    PrimeiroVencimento  DATE                NULL,
    Status              CHAR(1)             NOT NULL CONSTRAINT DF_Movimento_Status DEFAULT ('A'), -- A=Aberto, F=Finalizado, C=Cancelado
    Observacao          VARCHAR(500)        NULL,
    DataCadastro        DATETIME2(0)        NOT NULL CONSTRAINT DF_Movimento_DataCadastro DEFAULT (SYSDATETIME()),

    CONSTRAINT PK_Movimento PRIMARY KEY (Id),
    CONSTRAINT FK_Movimento_Pessoa FOREIGN KEY (PessoaId) REFERENCES Pessoa (Id),
    CONSTRAINT FK_Movimento_TipoMovimentacao FOREIGN KEY (TipoMovimentacaoId) REFERENCES TipoMovimentacao (Id),
    CONSTRAINT CK_Movimento_Valores CHECK (ValorBruto >= 0 AND ValorDesconto >= 0 AND ValorJuros >= 0 AND ValorFrete >= 0),
    CONSTRAINT CK_Movimento_Parcelas CHECK (QuantidadeParcelas BETWEEN 1 AND 48),
    CONSTRAINT CK_Movimento_Status CHECK (Status IN ('A', 'F', 'C'))
);
GO

CREATE INDEX IX_Movimento_PessoaId ON Movimento (PessoaId);
CREATE INDEX IX_Movimento_TipoMovimentacaoId ON Movimento (TipoMovimentacaoId);
CREATE INDEX IX_Movimento_DataMovimento ON Movimento (DataMovimento);
GO

/* -------------------------------------------------------------
   PRODUTO MOVIMENTO  (N:N entre Produto e Movimento = itens)
   ------------------------------------------------------------- */
CREATE TABLE ProdutoMovimento (
    Id              INT IDENTITY(1,1)   NOT NULL,
    MovimentoId     INT                 NOT NULL,
    ProdutoId       INT                 NOT NULL,
    Quantidade      DECIMAL(18,3)       NOT NULL,
    ValorUnitario   DECIMAL(18,2)       NOT NULL,   -- preço no momento do movimento
    ValorDesconto   DECIMAL(18,2)       NOT NULL CONSTRAINT DF_ProdMov_Desconto DEFAULT (0),
    ValorTotal      AS (CAST(Quantidade * ValorUnitario - ValorDesconto AS DECIMAL(18,2))) PERSISTED,

    CONSTRAINT PK_ProdutoMovimento PRIMARY KEY (Id),
    CONSTRAINT FK_ProdutoMovimento_Movimento FOREIGN KEY (MovimentoId) REFERENCES Movimento (Id) ON DELETE CASCADE,
    CONSTRAINT FK_ProdutoMovimento_Produto FOREIGN KEY (ProdutoId) REFERENCES Produto (Id),
    CONSTRAINT UQ_ProdutoMovimento UNIQUE (MovimentoId, ProdutoId),
    CONSTRAINT CK_ProdutoMovimento_Valores CHECK (Quantidade > 0 AND ValorUnitario >= 0 AND ValorDesconto >= 0)
);
GO

CREATE INDEX IX_ProdutoMovimento_ProdutoId ON ProdutoMovimento (ProdutoId);
GO

/* -------------------------------------------------------------
   NOTA FISCAL  (1 Movimento emite 1 Nota Fiscal)
   Por enquanto é cadastrada à mão; a emissão de NF-e/NFC-e vem depois.
   ------------------------------------------------------------- */
CREATE TABLE NotaFiscal (
    Id              INT IDENTITY(1,1)   NOT NULL,
    MovimentoId     INT                 NOT NULL,
    Numero          INT                 NOT NULL,
    Serie           SMALLINT            NOT NULL CONSTRAINT DF_NotaFiscal_Serie DEFAULT (1),
    Modelo          CHAR(2)             NOT NULL CONSTRAINT DF_NotaFiscal_Modelo DEFAULT ('55'), -- 55=NF-e, 65=NFC-e
    ChaveAcesso     CHAR(44)            NULL,
    DataEmissao     DATETIME2(0)        NOT NULL CONSTRAINT DF_NotaFiscal_DataEmissao DEFAULT (SYSDATETIME()),
    ValorTotal      DECIMAL(18,2)       NOT NULL,
    Situacao        CHAR(1)             NOT NULL CONSTRAINT DF_NotaFiscal_Situacao DEFAULT ('E'), -- E=Emitida, C=Cancelada
    XmlNota         NVARCHAR(MAX)       NULL,

    CONSTRAINT PK_NotaFiscal PRIMARY KEY (Id),
    CONSTRAINT FK_NotaFiscal_Movimento FOREIGN KEY (MovimentoId) REFERENCES Movimento (Id),
    CONSTRAINT UQ_NotaFiscal_MovimentoId UNIQUE (MovimentoId),         -- garante o 1:1
    CONSTRAINT UQ_NotaFiscal_NumeroSerie UNIQUE (Numero, Serie, Modelo),
    CONSTRAINT CK_NotaFiscal_Situacao CHECK (Situacao IN ('E', 'C'))
);
GO

CREATE UNIQUE INDEX UX_NotaFiscal_ChaveAcesso ON NotaFiscal (ChaveAcesso) WHERE ChaveAcesso IS NOT NULL;
GO

/* -------------------------------------------------------------
   TITULO FINANCEIRO  (Contas a pagar e Recebíveis)
   Tipo P = a pagar (fornecedor), R = a receber (cliente)
   Pode vir de um Movimento (parcelas) ou ser lançado à mão.
   ------------------------------------------------------------- */
CREATE TABLE TituloFinanceiro (
    Id              INT IDENTITY(1,1)   NOT NULL,
    Tipo            CHAR(1)             NOT NULL,
    PessoaId        INT                 NOT NULL,
    MovimentoId     INT                 NULL,
    Descricao       VARCHAR(200)        NOT NULL,
    NumeroParcela   INT                 NOT NULL CONSTRAINT DF_Titulo_Parcela DEFAULT (1),
    TotalParcelas   INT                 NOT NULL CONSTRAINT DF_Titulo_TotalParcelas DEFAULT (1),
    DataEmissao     DATE                NOT NULL CONSTRAINT DF_Titulo_Emissao DEFAULT (CAST(GETDATE() AS DATE)),
    DataVencimento  DATE                NOT NULL,
    Valor           DECIMAL(18,2)       NOT NULL,
    ValorPago       DECIMAL(18,2)       NULL,
    DataPagamento   DATE                NULL,
    FormaPagamento  VARCHAR(30)         NULL,
    Status          CHAR(1)             NOT NULL CONSTRAINT DF_Titulo_Status DEFAULT ('A'), -- A=Aberto, P=Pago, C=Cancelado
    Observacao      VARCHAR(500)        NULL,

    CONSTRAINT PK_TituloFinanceiro PRIMARY KEY (Id),
    CONSTRAINT FK_TituloFinanceiro_Pessoa FOREIGN KEY (PessoaId) REFERENCES Pessoa (Id),
    CONSTRAINT FK_TituloFinanceiro_Movimento FOREIGN KEY (MovimentoId) REFERENCES Movimento (Id),
    CONSTRAINT CK_TituloFinanceiro_Tipo CHECK (Tipo IN ('P', 'R')),
    CONSTRAINT CK_TituloFinanceiro_Status CHECK (Status IN ('A', 'P', 'C')),
    CONSTRAINT CK_TituloFinanceiro_Valor CHECK (Valor > 0 AND (ValorPago IS NULL OR ValorPago >= 0))
);
GO

CREATE INDEX IX_TituloFinanceiro_Vencimento ON TituloFinanceiro (Tipo, Status, DataVencimento);
CREATE INDEX IX_TituloFinanceiro_PessoaId ON TituloFinanceiro (PessoaId);
CREATE INDEX IX_TituloFinanceiro_MovimentoId ON TituloFinanceiro (MovimentoId);
GO

/* -------------------------------------------------------------
   DADOS INICIAIS
   ------------------------------------------------------------- */
INSERT INTO TipoMovimentacao (Descricao, Natureza, GeraFinanceiro) VALUES
    ('Compra',                 'E', 1),
    ('Venda',                  'S', 1),
    ('Devolução de Cliente',   'E', 0),
    ('Devolução a Fornecedor', 'S', 0),
    ('Ajuste de Estoque +',    'E', 0),
    ('Ajuste de Estoque -',    'S', 0);

INSERT INTO Categoria (Nome) VALUES ('Geral'), ('Alimentos'), ('Bebidas'), ('Limpeza'), ('Eletrônicos');
GO
