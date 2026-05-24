using CloudProject.DataAccess;
using Google.Cloud.Diagnostics.AspNetCore3;
using Google.Cloud.Diagnostics.Common;
using Google.Cloud.SecretManager.V1;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;

namespace CloudProject
{
    public class Startup
    {
        public Startup(IConfiguration configuration, IWebHostEnvironment host)
        {
            Configuration = configuration;

            string credential_path = host.ContentRootPath + "/cloudprogramming-377108-4cf71636f6bd.json";
            System.Environment.SetEnvironmentVariable("GOOGLE_APPLICATION_CREDENTIALS", credential_path);
        }

        private string GetSecretValue(string nameOfSecret, string key)
        {

            SecretManagerServiceClient client = SecretManagerServiceClient.Create();

            // Build the resource name.
            SecretVersionName secretVersionName = new SecretVersionName(Configuration["projectid"].ToString(),
                nameOfSecret,
                "1");

            // Call the API.
            AccessSecretVersionResponse result = client.AccessSecretVersion(secretVersionName);

            // Convert the payload to a string. Payloads are bytes by default.
            String payload = result.Payload.Data.ToStringUtf8();

            var deserializedKeys = JObject.Parse(payload);
            var secret = deserializedKeys[key].ToString();
            return secret;
        }

        public IConfiguration Configuration { get; }

        // This method gets called by the runtime. Use this method to add services to the container.
        public void ConfigureServices(IServiceCollection services)
        {
            string projectId = Configuration["projectid"].ToString();

            services.AddGoogleErrorReportingForAspNetCore(new ErrorReportingServiceOptions
            {
                // Replace ProjectId with your Google Cloud Project ID.
                ProjectId = projectId,
                // Replace Service with a name or identifier for the service.
                ServiceName = "CloudProj",
                // Replace Version with a version for the service.
                Version = "1"
            });

            services.AddControllersWithViews();

            var clientId = GetSecretValue("oauth_keys", "Authentication:Google:ClientId");
            var secretKey = GetSecretValue("oauth_keys", "Authentication:Google:ClientSecret");

            services.AddAuthentication(options =>
            {
                options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = GoogleDefaults.AuthenticationScheme;
            })
            .AddCookie()
            .AddGoogle(options =>
            {
                IConfigurationSection googleAuthNSection =
                    Configuration.GetSection("Authentication:Google");

                options.ClientId = clientId;
                options.ClientSecret = secretKey;
                options.Events = new OAuthEvents
                {
                    OnCreatingTicket = context =>
                    {
                        var email = context.User.GetProperty("email").GetString();
                        if (!string.IsNullOrEmpty(email))
                        {
                            var claims = new List<Claim>
                    {
                        new Claim(ClaimTypes.Email, email)
                    };
                            var claimsIdentity = new ClaimsIdentity(claims, "Google");
                            context.Principal.AddIdentity(claimsIdentity);
                        }
                        return Task.CompletedTask;
                    }
                };
            });

            services.AddScoped<FirestoreUsersRepo>(provider => new FirestoreUsersRepo(projectId));
            services.AddScoped<FirestoreMoviesRepo>(provider => new FirestoreMoviesRepo(projectId, new FirestoreUsersRepo(projectId)));
            services.AddScoped<FirestoreLogsRepo>(provider => new FirestoreLogsRepo(projectId, new FirestoreMoviesRepo(projectId, new FirestoreUsersRepo(projectId))));
            services.AddScoped<PubSubTranscriptionRepo>(provider => new PubSubTranscriptionRepo(projectId));
            services.AddScoped<PubSubSrtRepo>(provider => new PubSubSrtRepo(projectId));
            services.AddScoped<BlobRepo>(provider => new BlobRepo(projectId));
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }
            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseCookiePolicy(new CookiePolicyOptions()
            {
                MinimumSameSitePolicy = SameSiteMode.Lax
            });

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllerRoute(
                    name: "default",
                    pattern: "{controller=Home}/{action=Index}/{id?}");
            });
        }
    }
}
