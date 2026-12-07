using Calculon.Core;

namespace Calculon
{
    public class Program
    {
        private const string PoliticaCorsDesenvolvimento = "CorsDesenvolvimento";

        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddControllers();
            builder.Services.AddOpenApi();

            // Permite chamadas do servidor Vite/React Router durante o desenvolvimento local
            builder.Services.AddCors(options =>
            {
                options.AddPolicy(PoliticaCorsDesenvolvimento, policy =>
                {
                    policy.SetIsOriginAllowed(origin =>
                            Uri.TryCreate(origin, UriKind.Absolute, out var uri) && uri.IsLoopback)
                        .AllowAnyHeader()
                        .AllowAnyMethod();
                });
            });

            // Injeção de Dependência
            builder.Services.AddScoped<Util>();

            var app = builder.Build();

            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
                app.UseCors(PoliticaCorsDesenvolvimento);
            }

            // Serve os arquivos estáticos da SPA (wwwroot/) após o build do frontend
            app.UseDefaultFiles();
            app.UseStaticFiles();

            app.UseAuthorization();

            app.MapControllers();

            // Garante 404 para rotas /api/* inexistentes em vez de retornar o index.html
            app.MapFallback("/api/{**slug}", () => Results.NotFound());

            // Fallback da SPA: só serve index.html se o arquivo existir em wwwroot/
            app.MapFallback(async context =>
            {
                var indexFile = app.Environment.WebRootFileProvider.GetFileInfo("index.html");
                if (!indexFile.Exists)
                {
                    context.Response.StatusCode = StatusCodes.Status404NotFound;
                    return;
                }

                context.Response.ContentType = "text/html; charset=utf-8";
                await context.Response.SendFileAsync(indexFile);
            });

            app.Run();
        }
    }
}