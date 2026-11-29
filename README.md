# ArminERP

ERP de estudo em **ASP.NET Core 8 MVC (Razor)** + **Entity Framework Core** + **SQL Server (LocalDB)**, organizado em torno do padrão de projeto **Observer**.

- Código do sistema: [`ErpArmin/`](ErpArmin/) (o README de lá explica as telas e o padrão Observer)
- Banco: criado por **Migrations** (`ErpArmin/Migrations`)
- [`seed_dados.sql`](seed_dados.sql): dados de exemplo (jun–nov/2026) para popular o banco
- [`criacao_banco.sql`](criacao_banco.sql): script de referência do modelo (não precisa rodar; as migrations criam o banco)

## Rodando

```bash
cd ErpArmin
dotnet tool restore
dotnet ef database update     # cria o banco ErpArmin em (localdb)\MSSQLLocalDB
dotnet run
```

Para ter dados de exemplo, rode `seed_dados.sql` no SQL Server Management Studio com o banco vazio.

## Próximas etapas

- Importação de DDA
- Importação de XML de NF-e de compra
- Emissão de NF-e e NFC-e
