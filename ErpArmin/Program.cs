using System.Globalization;
using ErpArmin.Data;
using ErpArmin.Observers;
using ErpArmin.Services;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<ErpContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("ErpArmin")));

// ------------------------------------------------------------------
// OBSERVER: cada classe abaixo é um "assinante" (Subscriber) que será
// avisado quando um Movimento for finalizado ou cancelado.
// A ordem de registro é a ordem em que eles são notificados.
// Para criar uma nova reação, basta escrever outra classe que
// implementa IMovimentoObserver e registrá-la aqui: o MovimentoService
// (o "publicador") não precisa ser alterado.
// ------------------------------------------------------------------
builder.Services.AddScoped<IMovimentoObserver, EstoqueObserver>();        // soma/subtrai estoque
builder.Services.AddScoped<IMovimentoObserver, FinanceiroObserver>();      // gera/cancela contas a pagar/receber
builder.Services.AddScoped<IMovimentoObserver, EstoqueMinimoObserver>();   // alerta de estoque mínimo
builder.Services.AddScoped<IMovimentoObserver, AuditoriaObserver>();       // log

builder.Services.AddScoped<AvisosDaRequisicao>();
builder.Services.AddScoped<MovimentoService>();
builder.Services.AddScoped<FinanceiroService>();
builder.Services.AddScoped<FotoProdutoService>();

var app = builder.Build();

// Cultura invariante para o model binding: os campos <input type="number">
// enviam "10.50" com ponto. A exibição em R$ é feita pelos helpers em
// Helpers/Formatos.cs, que usam pt-BR.
var invariante = CultureInfo.InvariantCulture;
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(invariante),
    SupportedCultures = new[] { invariante },
    SupportedUICultures = new[] { invariante }
});

// Em desenvolvimento, aplica as migrations pendentes ao iniciar
// (cria o banco ErpArmin no LocalDB na primeira execução).
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<ErpContext>().Database.Migrate();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
