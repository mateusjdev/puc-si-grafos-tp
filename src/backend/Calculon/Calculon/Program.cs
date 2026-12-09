using Calculon.Algoritmos;
using Calculon.Core;
using Calculon.Geoprocessamento;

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
            builder.Services.AddSingleton<Grafo>();
            builder.Services.AddSingleton<MotorDeAlgoritmos>();

            builder.Services.AddSingleton<ChunkLoader>(sp =>
            {
                var grafo = sp.GetRequiredService<Grafo>();
                var config = sp.GetRequiredService<IConfiguration>();
                var env = sp.GetRequiredService<IWebHostEnvironment>();
                var logger = sp.GetRequiredService<ILogger<Program>>();

                string? caminhoGeoJsonConfigurado = config["Mapa:CaminhoGeoJson"];
                string? diretorioConfigurado = config["Mapa:DiretorioChunks"];
                bool usarMockBh = config.GetValue("Mapa:UsarMockBh", env.IsDevelopment());
                int blocosLinhas = config.GetValue("Mapa:BlocosLinhas", 8);
                int blocosColunas = config.GetValue("Mapa:BlocosColunas", 8);

                string? diretorioChunks = null;

                if (!string.IsNullOrWhiteSpace(caminhoGeoJsonConfigurado))
                {
                    string caminhoGeoJsonResolvido = Path.IsPathRooted(caminhoGeoJsonConfigurado)
                        ? caminhoGeoJsonConfigurado
                        : Path.GetFullPath(Path.Combine(env.ContentRootPath, caminhoGeoJsonConfigurado));

                    if (File.Exists(caminhoGeoJsonResolvido))
                    {
                        string diretorioCache = !string.IsNullOrWhiteSpace(diretorioConfigurado)
                            ? (Path.IsPathRooted(diretorioConfigurado)
                                ? diretorioConfigurado
                                : Path.GetFullPath(Path.Combine(env.ContentRootPath, diretorioConfigurado)))
                            : Path.Combine(Path.GetTempPath(), "calculon_geojson_cache");

                        ResultadoCacheGeoJson resultado = GeradorCacheGeoJson.GarantirCache(
                            caminhoGeoJsonResolvido,
                            diretorioCache,
                            blocosLinhas,
                            blocosColunas);

                        diretorioChunks = resultado.DiretorioChunks;
                        if (resultado.CacheReutilizado)
                        {
                            logger.LogInformation(
                                "Reutilizando cache de chunks do GeoJSON '{Arquivo}' em: {Diretorio}",
                                caminhoGeoJsonResolvido,
                                diretorioChunks);
                        }
                        else
                        {
                            logger.LogInformation(
                                "Cache de chunks gerado a partir do GeoJSON '{Arquivo}' em: {Diretorio} (erros ignorados: {Erros})",
                                caminhoGeoJsonResolvido,
                                diretorioChunks,
                                resultado.ErrosIgnorados);
                        }
                    }
                    else
                    {
                        logger.LogWarning(
                            "Arquivo GeoJSON configurado em 'Mapa:CaminhoGeoJson' não encontrado em '{Caminho}'. Tentando fallback.",
                            caminhoGeoJsonResolvido);
                    }
                }

                if (diretorioChunks is null && !string.IsNullOrWhiteSpace(diretorioConfigurado))
                {
                    string diretorioResolvido = Path.IsPathRooted(diretorioConfigurado)
                        ? diretorioConfigurado
                        : Path.GetFullPath(Path.Combine(env.ContentRootPath, diretorioConfigurado));

                    if (File.Exists(Path.Combine(diretorioResolvido, "mapa_info.json")))
                    {
                        diretorioChunks = diretorioResolvido;
                        logger.LogInformation("Carregando malha viária do diretório configurado: {Diretorio}", diretorioChunks);
                    }
                }

                if (diretorioChunks is null)
                {
                    if (usarMockBh)
                    {
                        string diretorioMock = Path.Combine(Path.GetTempPath(), "calculon_bh_preview");
                        diretorioChunks = GeradorMalhaBhMock.GarantirMalhaEmDiretorio(diretorioMock);
                        logger.LogInformation("Usando malha mockada de BH para preview/desenvolvimento em: {Diretorio}", diretorioChunks);
                    }
                    else
                    {
                        throw new InvalidOperationException(
                            "Nenhuma fonte de malha viária válida foi encontrada. Configure 'Mapa:CaminhoGeoJson', 'Mapa:DiretorioChunks' ou habilite 'Mapa:UsarMockBh'.");
                    }
                }

                return new ChunkLoader(grafo, diretorioChunks);
            });

            builder.Services.AddSingleton<SpatialNearestNodeFinder>();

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