using System.Security.Claims;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using NossoSabor.Application.Abstractions;
using NossoSabor.Application.Auth;
using NossoSabor.Domain.Users;
using NossoSabor.Infrastructure.Security;

namespace NossoSabor.Api.Web;

public static class RateLimitPolicies
{
    public const string Login = "login";
    public const string Register = "register";
    public const string SendEmail = "send-email";
}

internal static class ApiServiceCollectionExtensions
{
    public static IServiceCollection AddWebApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllers()
            .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(System.Text.Json.JsonNamingPolicy.CamelCase)));

        services.AddProblemDetails();
        services.AddExceptionHandler<DomainExceptionHandler>();
        services.AddOpenApi();
        services.AddHealthChecks();

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();

        services.AddJwtAuthentication(configuration);
        services.AddAuthRateLimits();
        services.AddFrontendCors(configuration);
        services.AddProxySupport(configuration);

        return services;
    }

    private static void AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var jwt = configuration.GetSection(JwtOptions.Section).Get<JwtOptions>() ?? new JwtOptions();

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = jwt.SigningKey,
                    ValidateIssuerSigningKey = true,
                    RoleClaimType = Roles.ClaimType,
                    ClockSkew = TimeSpan.FromMinutes(1),
                };
                options.Events = new JwtBearerEvents { OnTokenValidated = LoadCurrentRoleAsync };
            });

        services.AddAuthorization();
    }

    /// <summary>Recusa sessões revogadas e usa o papel que está no banco agora.</summary>
    private static async Task LoadCurrentRoleAsync(TokenValidatedContext context)
    {
        var token = context.Principal!;
        var auth = context.HttpContext.RequestServices.GetRequiredService<AuthService>();

        var role = Guid.TryParse(token.FindFirstValue(JwtRegisteredClaimNames.Sub), out var userId)
            && Guid.TryParse(token.FindFirstValue(JwtOptions.SecurityStampClaim), out var stamp)
                ? await auth.GetActiveSessionRoleAsync(new UserId(userId), stamp, context.HttpContext.RequestAborted)
                : null;

        if (role is null) context.Fail("Sessão encerrada.");
        else ((ClaimsIdentity)token.Identity!).AddClaim(new Claim(Roles.ClaimType, role.Value.ToString()));
    }

    /// <summary>Limita, por IP, as tentativas de login (força bruta), os cadastros (contas criadas por robôs)
    /// e os pedidos de e-mail (o plano gratuito tem um limite por dia).</summary>
    private static void AddAuthRateLimits(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(RateLimitPolicies.Login, context => LimitByIp(context, permits: 5, TimeSpan.FromMinutes(1)));
            options.AddPolicy(RateLimitPolicies.Register, context => LimitByIp(context, permits: 10, TimeSpan.FromHours(1)));
            options.AddPolicy(RateLimitPolicies.SendEmail, context => LimitByIp(context, permits: 10, TimeSpan.FromHours(1)));
        });

    private static RateLimitPartition<string> LimitByIp(HttpContext context, int permits, TimeSpan window) =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = permits, Window = window });

    private static void AddFrontendCors(this IServiceCollection services, IConfiguration configuration)
    {
        var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        services.AddCors(options => options.AddDefaultPolicy(policy =>
            policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod()));
    }

    /// <summary>
    /// O IP do visitante, usado no limite de login, só vem do X-Forwarded-For quando a API está atrás do proxy
    /// do App Service (ReverseProxy:Enabled). O proxy acrescenta o IP real no fim do cabeçalho, então só o último
    /// valor é lido; os anteriores podem ser inventados por quem faz o pedido.
    /// </summary>
    private static void AddProxySupport(this IServiceCollection services, IConfiguration configuration) =>
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            if (!configuration.GetValue<bool>("ReverseProxy:Enabled"))
            {
                options.ForwardedHeaders = ForwardedHeaders.None;
                return;
            }

            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.ForwardLimit = 1;
            // O App Service não tem uma faixa fixa de IPs para o proxy, e só ele alcança a API.
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });
}
