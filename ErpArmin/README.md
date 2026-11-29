# ERP Armin

ERP de estudo em **ASP.NET Core 8 MVC (Razor)** + **Entity Framework Core** + **SQL Server**, usando o padrão de projeto **Observer** ([refactoring.guru](https://refactoring.guru/design-patterns/observer)).

Esta primeira etapa tem as **operações básicas de cada entidade**. Importação de DDA, importação de XML de NF-e e emissão de NF-e/NFC-e ficam para as próximas etapas.

## Como rodar

O banco é criado por **Migrations** do Entity Framework, no **LocalDB** (`(localdb)\MSSQLLocalDB`, banco `ErpArmin`).

1. Na pasta do projeto, instale a ferramenta `dotnet ef` (versão fixada em `.config/dotnet-tools.json`):
   ```
   dotnet tool restore
   ```
2. Crie o banco aplicando as migrations:
   ```
   dotnet ef database update
   ```
   Em desenvolvimento isso também acontece sozinho ao rodar o projeto (`Database.Migrate()` no `Program.cs`).
3. Rode:
   ```
   dotnet run
   ```
   Ou abra o `ErpArmin.csproj` no Visual Studio e aperte F5.

Requer o .NET SDK 8 ou mais novo.

### Mudou uma entidade?

```
dotnet ef migrations add NomeDaMudanca
dotnet ef database update
```

No Visual Studio, pelo Console do Gerenciador de Pacotes: `Add-Migration NomeDaMudanca` e `Update-Database`.

A configuração do banco (colunas calculadas, índices únicos, CHECKs, exclusão restrita e dados iniciais) fica em `Data/ErpContext.cs`.
O arquivo `..\criacao_banco.sql` é só referência: não rode ele no mesmo banco das migrations.

## O que cada tela faz

| Entidade | Operações |
|---|---|
| Fornecedores/Clientes (`Pessoa`) | listar (filtro cliente/fornecedor), ver (com últimas compras), criar, editar, excluir (inativa se tiver histórico) |
| Categorias | listar, criar, renomear, ativar/inativar, excluir |
| Produtos | listar, ver (foto, preços, lucro, vendas e compras), criar, editar, excluir (inativa se tiver movimentos) |
| Tipos de movimentação | listar, criar, editar, excluir (inativa se já usado) |
| Entrada/Saídas (`Movimento` + itens) | listar, criar, editar e excluir enquanto aberto, lançar e remover produtos, **Pagamento** (finaliza), cancelar |
| Notas fiscais | listar, ver, registrar à mão para um movimento finalizado, editar, excluir |
| Financeiro (`TituloFinanceiro`) | Recebíveis e Contas a pagar: listar com filtros, criar, editar e excluir títulos manuais em aberto, baixar em lote, estornar |

O estoque do produto não é editado no cadastro: ele só muda pelas entradas e saídas.

## O padrão Observer no projeto

```
              MovimentoService  (Publisher / Subject)
              Attach · Detach · NotifyAsync
                         │
   Movimento finalizado ou cancelado → MovimentoEvento
                         │
   ┌─────────────────┬───┴──────────────┬─────────────────────┬──────────────────┐
   EstoqueObserver   FinanceiroObserver EstoqueMinimoObserver AuditoriaObserver
   soma/subtrai      gera/cancela       alerta estoque        log
   estoque           parcelas           abaixo do mínimo
```

| Papel no padrão | Classe |
|---|---|
| Interface do publicador | `IMovimentoSubject` (em `Observers/IMovimentoObserver.cs`) |
| Publicador concreto | `Services/MovimentoService.cs` |
| Interface do assinante | `IMovimentoObserver` (`UpdateAsync`) |
| Assinantes concretos | `Observers/*Observer.cs` |
| Contexto do evento | `MovimentoEvento` (movimento, tipo do evento e status anterior) |
| Inscrição dos assinantes | `Program.cs` (injeção de dependência; **a ordem de registro é a ordem de notificação**) |

O `MovimentoService` não sabe o que cada observer faz. Para criar uma reação nova, escreva uma classe que implemente `IMovimentoObserver` e registre em `Program.cs`. É assim que a emissão de NF-e/NFC-e vai entrar depois: como mais um observer, sem mexer no serviço.

Todos os observers trabalham no mesmo `DbContext` e o serviço chama `SaveChanges` **uma vez**, depois de notificar. Por isso, ou tudo é gravado (estoque e financeiro), ou nada é. As mensagens que os observers geram aparecem no topo da tela.

## Estrutura

```
Controllers/      telas (só chamam os serviços / o DbContext)
Data/             ErpContext (EF Core, mapeando as tabelas do script)
Helpers/          formatação brasileira (R$, datas, CPF/CNPJ)
Models/           entidades e view models
Observers/        o padrão Observer
Services/         regras de negócio (Movimento, Financeiro, foto do produto)
Views/            Razor
wwwroot/css       paleta: #34475C, #798981, #EEF9D9, #DEDCE0, #494357
```

## Próximas etapas

- Importação de DDA (associação automática de boletos às contas a pagar)
- Importação de XML de NF-e de compra (com cadastro automático de produtos para revisão)
- Emissão de NF-e e NFC-e
