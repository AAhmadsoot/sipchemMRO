using Google.Apis.Auth.OAuth2;
using Google.Cloud.BigQuery.V2;
using OfficeOpenXml;
using Microsoft.AspNetCore.Authentication.Negotiate;
using Microsoft.AspNetCore.Server.IISIntegration;
namespace SipchemMROInventory
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // --------------------------------------------------------
            // 1️⃣ CORS — FULL WORKING CONFIG
            // --------------------------------------------------------
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowAngularClient", policy =>
                {
                    policy.WithOrigins("http://localhost:4200")
                          .AllowAnyHeader()
                          .AllowAnyMethod()
                          .AllowCredentials();  // Required for Windows Auth
                });
            });

            var config = builder.Configuration;

            // BigQuery
            builder.Services.AddSingleton(provider =>
            {
                var credential = GoogleCredential
                    .FromFile(config["BigQuery:ServiceAccountKeyPath"]!)
                    .CreateScoped("https://www.googleapis.com/auth/bigquery");

                return BigQueryClient.Create(config["BigQuery:ProjectId"]!, credential);
            });

            builder.Services.AddScoped<IBigQueryDbContext, BigQueryDbContext>();
            builder.Services.AddScoped<IPlannedOrderService, PlannedOrderService>();

            builder.Services.AddControllers();
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            // Windows Authentication
            builder.Services.AddAuthentication(NegotiateDefaults.AuthenticationScheme)
                            .AddNegotiate();

            builder.Services.AddAuthorization(options =>
            {
                options.FallbackPolicy = options.DefaultPolicy;
            });

            var app = builder.Build();

            // --------------------------------------------------------
            // 2️⃣ MIDDLEWARE ORDER (CRITICAL)
            // --------------------------------------------------------
            app.Use(async (context, next) =>
            {
                context.Response.Headers["Access-Control-Allow-Origin"] = "http://localhost:4200";
                context.Response.Headers["Access-Control-Allow-Credentials"] = "true";
                await next();
            });
            app.UseRouting();

            app.UseCors("AllowAngularClient");   // ✔ MUST COME BEFORE Auth

            app.UseAuthentication();
            app.UseAuthorization();
            // Controllers
            app.MapControllers();
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();

            // Static Files (Angular build)
            app.UseDefaultFiles();
            app.UseStaticFiles();

            

            // Angular fallback
            app.MapFallbackToFile("index.html");

            app.Run();
        }
    }
}
