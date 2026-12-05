using DataGg.Database;
using DataGg.Web.Mcp;
using DataGg.Web.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.OpenApi;

namespace DataGg.Web;

public class Startup
{
    /// <summary>Lets a page on any other website read the data: it is public and read-only.</summary>
    public const string OpenDataCors = "OpenData";

    public Startup(IConfiguration configuration)
    {
        Configuration = configuration;
    }

    public IConfiguration Configuration { get; }

    // This method gets called by the runtime. Use this method to add services to the container.
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddRazorPages();

        /* ADDED FROM API EXAMPLE SLN */
        services.AddControllers().AddJsonOptions(options =>
        {

            //options.JsonSerializerOptions.Converters.Add(new IsoDateFormatter());

            // obviously this very clearly means we want camel case property names
            // u wot mate
            options.JsonSerializerOptions.PropertyNamingPolicy = null;
        });

        services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1", new OpenApiInfo { Title = "data.gg", Version = "v1" });
        });
        /**/


        // The files are named, not globbed: a deploy leaves old stylesheets on the server, and a
        // glob would bundle those in too.
        services.AddWebOptimizer(pipeline =>
        {
            pipeline.AddCssBundle("/css/bundle.css", ["wwwroot/css/icons.css", "wwwroot/css/site.css"]).UseContentRoot();
        });

        // sensible use of http client
        services.AddHttpClient();

        // data layer
        services.AddSingleton<RootDb>();
        services.AddSingleton<GuernseyDb>();

        // normal services
        services.AddSingleton<CacheManager>();
        services.AddSingleton<NewsService>();
        services.AddSingleton<DatasetCatalog>();
        services.AddSingleton<DataGg.Web.Reports.ReportBuilder>();

        services.AddCors(options => options.AddPolicy(OpenDataCors, policy =>
            policy.AllowAnyOrigin().WithMethods("GET").AllowAnyHeader()));

        // data.gg for AI assistants, at /mcp. Stateless: every call stands alone, so there are no sessions to keep.
        services.AddMcpServer(options =>
            {
                options.ServerInfo = new() { Name = "data.gg", Title = "data.gg: Guernsey open data", Version = "1.0.0" };
                options.ServerInstructions = "Guernsey (Channel Islands) open data from data.gg. Use get_headline_figures for a quick latest figure, list_datasets to find a dataset and get_dataset to read it. Say which period the figures cover and name data.gg and the original source.";
            })
            .WithHttpTransport(options => options.Stateless = true)
            .WithTools<DataGgTools>();

        // hosted services
        services.AddHostedService<CacheBackgroundService>();
    }

    // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        if (env.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();

            /* ADDED FROM API EXAMPLE SLN */
            app.UseSwagger();
            app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "data.gg v1"));
            /**/
        }
        else
        {
            app.UseExceptionHandler("/Error");
            // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
            app.UseHsts();
        }

        app.UseHttpsRedirection();

        /* MUST GO ABOVE UseStaticFiles */
        app.UseWebOptimizer();
        /**/

        app.UseStaticFiles(new StaticFileOptions
        {
            ServeUnknownFileTypes = true,
        });


        app.UseRouting();

        app.UseCors();

        app.UseEndpoints(endpoints =>
        {
            endpoints.MapRazorPages();

            /* ADDED FROM API EXAMPLE SLN */
            endpoints.MapControllers();

            endpoints.MapMcp("/mcp");
            /**/
        });
    }
}