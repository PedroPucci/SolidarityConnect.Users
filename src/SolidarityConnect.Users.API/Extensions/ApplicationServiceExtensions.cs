namespace SolidarityConnect.Users.API.Extensions
{
    using Microsoft.AspNetCore.Authentication;
    using Microsoft.AspNetCore.Authentication.JwtBearer;
    using Microsoft.AspNetCore.Identity;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.IdentityModel.Tokens;
    using Microsoft.OpenApi;
    using SolidarityConnect.Users.API.Extensions.SwaggerDocumentation;
    using SolidarityConnect.Users.Application.Abstractions.Persistence;
    using SolidarityConnect.Users.Application.Abstractions.Repositories;
    using SolidarityConnect.Users.Domain.Entities;
    using SolidarityConnect.Users.Infrastructure.Connections;
    using SolidarityConnect.Users.Infrastructure.Repository;
    using SolidarityConnect.Users.Shared.Identity;
    using System.Reflection;
    using System.Security.Claims;
    using System.Text;
    using System.Text.Json.Serialization;

    public static class ApplicationServiceExtensions
    {
        public static IServiceCollection AddApplicationServices(
            this IServiceCollection services,
            IConfiguration config)
        {
            services.AddEndpointsApiExplorer();

            // Configurações JWT
            var jwtSettings = config.GetSection("JwtSettings");

            var issuer = jwtSettings["Issuer"];
            var audience = jwtSettings["Audience"];
            var secretKey = jwtSettings["SecretKey"];

            if (string.IsNullOrWhiteSpace(issuer) ||
                string.IsNullOrWhiteSpace(audience) ||
                string.IsNullOrWhiteSpace(secretKey))
            {
                throw new InvalidOperationException(
                    "JWT settings are not configured correctly.");
            }

            if (Encoding.UTF8.GetByteCount(secretKey) < 32)
            {
                throw new InvalidOperationException(
                    "JWT secret key must contain at least 32 bytes.");
            }

            // Banco de dados
            var connectionString =
                config.GetConnectionString("WebApiDatabase")
                ?? throw new InvalidOperationException(
                    "Database connection string is not configured.");

            services.AddDbContext<DataContext>(options =>
            {
                options.UseSqlServer(connectionString);
            });

            // ASP.NET Core Identity
            services.AddIdentity<UserEntity, ProfileEntity>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequiredLength = 10;

                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<DataContext>()
            .AddDefaultTokenProviders()
            .AddErrorDescriber<CustomIdentityErrorDescriber>();

            // Autenticação JWT
            services.AddAuthentication(options =>
            {
                options.DefaultScheme =
                    JwtBearerDefaults.AuthenticationScheme;

                options.DefaultAuthenticateScheme =
                    JwtBearerDefaults.AuthenticationScheme;

                options.DefaultChallengeScheme =
                    JwtBearerDefaults.AuthenticationScheme;

                options.DefaultForbidScheme =
                    JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters =
                    new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,

                        ValidIssuer = issuer,
                        ValidAudience = audience,

                        IssuerSigningKey =
                            new SymmetricSecurityKey(
                                Encoding.UTF8.GetBytes(secretKey)),

                        ClockSkew = TimeSpan.FromMinutes(5),

                        RoleClaimType = ClaimTypes.Role
                    };

                options.Events = new JwtBearerEvents
                {
                    OnChallenge = context =>
                    {
                        context.HandleResponse();

                        context.Response.StatusCode =
                            StatusCodes.Status401Unauthorized;

                        return context.Response.WriteAsJsonAsync(new
                        {
                            success = false,
                            message = "Invalid or expired token. Please log in again."
                        });
                    },

                    OnForbidden = context =>
                    {
                        context.Response.StatusCode =
                            StatusCodes.Status403Forbidden;

                        return context.Response.WriteAsJsonAsync(new
                        {
                            success = false,
                            message = "You do not have permission to access this resource."
                        });
                    }
                };
            });

            // Autorização
            services.AddAuthorization();

            // Swagger
            services.AddSwaggerGen(options =>
            {
                var xmlFile =
                    $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";

                var xmlPath =
                    Path.Combine(AppContext.BaseDirectory, xmlFile);

                options.CustomSchemaIds(type => type.FullName);

                options.SwaggerDoc("v1", new OpenApiInfo
                {
                    Version = "v1",

                    Title = "SolidarityConnect Users API",

                    Description = """
                    Microsserviço responsável pelo gerenciamento
                    de usuários da plataforma SolidarityConnect.

                    Funcionalidades:

                    - Cadastro de doadores.
                    - Autenticação e autorização.
                    - Emissão de tokens JWT.
                    - Controle de acesso baseado em perfis (RBAC).
                    - Gerenciamento dos perfis GestorONG e Doador.
                    - Validação de CPF e e-mail.
                    - Armazenamento seguro de senhas.

                    Desenvolvido em .NET 10 utilizando Clean Architecture,
                    com foco em segurança, escalabilidade, manutenção
                    e desacoplamento entre serviços.

                    Projeto desenvolvido para o Hackathon da FIAP Pós Tech.
                    """
                });

                options.OperationFilter<CustomOperationDescriptions>();

                // Segurança JWT no Swagger
                options.AddSecurityDefinition(
                    "Bearer",
                    new OpenApiSecurityScheme
                    {
                        Name = "Authorization",

                        Type = SecuritySchemeType.Http,

                        Scheme = "bearer",

                        BearerFormat = "JWT",

                        In = ParameterLocation.Header,

                        Description =
                            "Cole apenas o token JWT, sem escrever Bearer."
                    });

                options.AddSecurityRequirement(document =>
                    new OpenApiSecurityRequirement
                    {
                    {
                        new OpenApiSecuritySchemeReference(
                            "Bearer", document),

                        new List<string>()
                    }
                    });

                if (File.Exists(xmlPath))
                {
                    options.IncludeXmlComments(xmlPath);
                }
            });

            // Configurações CORS
            var allowedOrigins =
                config.GetSection("Cors:AllowedOrigins")
                    .Get<string[]>()
                ?? Array.Empty<string>();

            services.AddCors(options =>
            {
                options.AddPolicy("CorsPolicy", policy =>
                {
                    policy
                        .WithOrigins(allowedOrigins)
                        .AllowAnyMethod()
                        .AllowAnyHeader();
                });
            });

            // Injeção de dependências
            services.AddScoped<IRepositoryUoW, RepositoryUoW>();

            services.AddScoped<IUnitOfWorkService, UnitOfWorkService>();

            services.AddScoped<IUserRepository, UserRepository>();

            services.AddScoped<AuthenticationService>();

            // Configurações de serialização JSON
            services.AddControllers()
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.DefaultIgnoreCondition =
                        JsonIgnoreCondition.WhenWritingNull;
                });

            return services;
        }
    }
}