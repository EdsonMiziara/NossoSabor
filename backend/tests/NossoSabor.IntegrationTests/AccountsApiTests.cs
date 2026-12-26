using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using NossoSabor.Application.Accounts;
using NossoSabor.Application.Auth;
using NossoSabor.Application.Restaurants;
using NossoSabor.Domain.Users;
using NossoSabor.Infrastructure.Persistence;

namespace NossoSabor.IntegrationTests;

/// <summary>Cadastro público, papéis, bloqueio e perfil, com a API e o banco de verdade.</summary>
public sealed class AccountsApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Password = "senha-de-teste";

    // Cada API nova começa com os limites por minuto zerados. O autor da ApiFactory vira o superadmin.
    private readonly WebApplicationFactory<Program> _api = factory.WithWebHostBuilder(builder =>
        builder.UseSetting("Seed:SuperAdminEmail", ApiFactory.AuthorEmail));

    [Fact]
    public async Task Cadastro_CriaContaComumQueNaoMudaOSite()
    {
        var (member, account) = await RegisterAsync();

        Assert.Equal(UserRole.Member, account.Role);
        await AssertAccessAsync(member, edit: false, author: false);
        Assert.Equal(HttpStatusCode.Forbidden, (await member.GetAsync("/api/accounts")).StatusCode);
    }

    [Fact]
    public async Task Cadastro_PedindoPapelDeAdmin_ContinuaComum()
    {
        var response = await Visitor().PostAsJsonAsync("/api/auth/register",
            new { displayName = "Esperto", email = NewEmail(), password = Password, role = "superAdmin" });

        response.EnsureSuccessStatusCode();
        Assert.Equal(UserRole.Member, (await response.Content.ReadFromJsonAsync<AuthResult>(TestData.Json))!.User.Role);
    }

    [Fact]
    public async Task Cadastro_ComEmailJaUsado_Devolve409()
    {
        var response = await Visitor().PostAsJsonAsync("/api/auth/register",
            new RegisterCommand("Outro", ApiFactory.AuthorEmail.ToUpperInvariant(), Password));

        await response.AssertProblemAsync(HttpStatusCode.Conflict, "auth.email_in_use");
    }

    [Fact]
    public async Task Cadastro_EmSequencia_ParaNoLimite()
    {
        var client = Visitor();
        for (var i = 0; i < 10; i++)
            await client.PostAsJsonAsync("/api/auth/register", new RegisterCommand("Robô", "invalido", "x"));

        var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterCommand("Robô", NewEmail(), Password));

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    [Fact]
    public async Task Papel_AlteradoPeloSuperAdmin_ValeNaHoraParaASessaoAberta()
    {
        var owner = await OwnerAsync();
        var (person, account) = await RegisterAsync();

        await ChangeRoleAsync(owner, account.Id, "moderator");
        await AssertAccessAsync(person, edit: true, author: false);

        await ChangeRoleAsync(owner, account.Id, "admin");
        await AssertAccessAsync(person, edit: true, author: true);
        Assert.Equal(HttpStatusCode.Forbidden, (await person.GetAsync("/api/accounts")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await person.PutAsJsonAsync($"/api/accounts/{account.Id}/role", new { role = "admin" })).StatusCode);

        await ChangeRoleAsync(owner, account.Id, "member");
        await AssertAccessAsync(person, edit: false, author: false);
    }

    [Fact]
    public async Task Bloqueio_DerrubaASessaoEImpedeOLogin()
    {
        var owner = await OwnerAsync();
        var (person, account) = await RegisterAsync();

        (await owner.PutAsJsonAsync($"/api/accounts/{account.Id}/blocked", new { blocked = true })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await person.GetAsync("/api/auth/me")).StatusCode);
        var login = await Visitor().PostAsJsonAsync("/api/auth/login", new LoginCommand(account.Email, Password));
        await login.AssertProblemAsync(HttpStatusCode.Unauthorized, "auth.blocked");

        (await owner.PutAsJsonAsync($"/api/accounts/{account.Id}/blocked", new { blocked = false })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await person.GetAsync("/api/auth/me")).StatusCode);
        login = await Visitor().PostAsJsonAsync("/api/auth/login", new LoginCommand(account.Email, Password));
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task SuperAdmin_EhUnicoENaoPodeSerAlterado()
    {
        var owner = await OwnerAsync();
        var (_, account) = await RegisterAsync();
        var me = (await owner.GetFromJsonAsync<UserDto>("/api/auth/me", TestData.Json))!;
        Assert.Equal(UserRole.SuperAdmin, me.Role);

        await (await owner.PutAsJsonAsync($"/api/accounts/{me.Id}/role", new { role = "member" }))
            .AssertProblemAsync(HttpStatusCode.BadRequest, "superadmin.protected");
        await (await owner.PutAsJsonAsync($"/api/accounts/{me.Id}/blocked", new { blocked = true }))
            .AssertProblemAsync(HttpStatusCode.BadRequest, "superadmin.protected");
        await (await owner.PutAsJsonAsync($"/api/accounts/{account.Id}/role", new { role = "superAdmin" }))
            .AssertProblemAsync(HttpStatusCode.BadRequest, "role.invalid");

        // Nem escrevendo direto no banco cabe um segundo.
        await using var db = OpenDatabase();
        await Assert.ThrowsAnyAsync<Exception>(() =>
            db.Database.ExecuteSqlAsync($"UPDATE Users SET Role = 'SuperAdmin' WHERE Id = {account.Id}"));
    }

    [Fact]
    public async Task Lista_FiltraPorPapelEBuscaPorNomeOuEmail()
    {
        var owner = await OwnerAsync();
        var (_, account) = await RegisterAsync();

        var admins = await ListAsync(owner, "role=superAdmin");
        Assert.Equal(ApiFactory.AuthorEmail, Assert.Single(admins.Items).Email);

        var found = await ListAsync(owner, $"search={account.Email.Split('@')[0]}");
        Assert.Equal(account.Id, Assert.Single(found.Items).Id);

        Assert.Equal(UserRole.SuperAdmin, (await ListAsync(owner, "")).Items[0].Role);
    }

    [Fact]
    public async Task Email_TrocadoComASenha_PassaASerOLogin()
    {
        var (person, account) = await RegisterAsync();
        var newEmail = NewEmail();

        await (await person.PostAsJsonAsync("/api/auth/change-email", new ChangeEmailCommand("errada", newEmail)))
            .AssertProblemAsync(HttpStatusCode.BadRequest, "auth.wrong_password");
        await (await person.PostAsJsonAsync("/api/auth/change-email", new ChangeEmailCommand(Password, ApiFactory.AuthorEmail)))
            .AssertProblemAsync(HttpStatusCode.Conflict, "auth.email_in_use");
        (await person.PostAsJsonAsync("/api/auth/change-email", new ChangeEmailCommand(Password, newEmail))).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Unauthorized, (await person.GetAsync("/api/auth/me")).StatusCode);
        var visitor = Visitor();
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await visitor.PostAsJsonAsync("/api/auth/login", new LoginCommand(account.Email, Password))).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await visitor.PostAsJsonAsync("/api/auth/login", new LoginCommand(newEmail, Password))).StatusCode);
    }

    [Fact]
    public async Task Perfil_DoAutor_ApareceNoSiteSemOEmail()
    {
        var owner = await OwnerAsync();
        var (person, account) = await RegisterAsync();
        await ChangeRoleAsync(owner, account.Id, "admin");
        var profile = new ProfileDetails("Nome Novo", "Fã de doces", "Uma bio", "Mineira", "Pão de queijo", "https://instagram.com/exemplo");

        (await person.PutAsJsonAsync("/api/auth/me", profile)).EnsureSuccessStatusCode();

        var json = await Visitor().GetStringAsync("/api/authors");
        Assert.DoesNotContain("@", json, StringComparison.Ordinal);
        var author = (await Visitor().GetFromJsonAsync<List<AuthorDto>>("/api/authors"))!.Single(a => a.Id == account.Id);
        Assert.Equal(("Nome Novo", "Fã de doces", "Uma bio", "Mineira", "Pão de queijo"),
            (author.DisplayName, author.Title, author.Bio, author.FavoriteCuisine, author.FavoriteDish));

        await ChangeRoleAsync(owner, account.Id, "member");
        Assert.DoesNotContain("Nome Novo", await Visitor().GetStringAsync("/api/authors"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Perfil_DeContaComum_NaoAceitaFoto()
    {
        var (person, _) = await RegisterAsync();

        var response = await person.PutAsJsonAsync("/api/auth/me", new ProfileDetails("Ana", AvatarUrl: "/uploads/de-outra-pessoa.jpg"));

        await response.AssertProblemAsync(HttpStatusCode.BadRequest, "profile.photo_not_allowed");
    }

    [Fact]
    public async Task Reinicio_DepoisDeOAutorTrocarDeEmail_NaoRecriaAContaAntiga()
    {
        await using var api = new ApiFactory();
        await api.InitializeAsync();
        try
        {
            var author = await api.CreateAuthorClientAsync();
            (await author.PostAsJsonAsync("/api/auth/change-email", new ChangeEmailCommand(api.AuthorPassword, "novo@exemplo.com")))
                .EnsureSuccessStatusCode();

            // Outra API no mesmo banco e com a mesma configuração, como em um reinício.
            using var restarted = api.WithWebHostBuilder(_ => { });
            var login = await restarted.CreateClient(HttpsClient)
                .PostAsJsonAsync("/api/auth/login", new LoginCommand(ApiFactory.AuthorEmail, api.AuthorPassword));

            Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
        }
        finally
        {
            await ((IAsyncLifetime)api).DisposeAsync();
        }
    }

    private static readonly WebApplicationFactoryClientOptions HttpsClient = new() { BaseAddress = new Uri("https://localhost") };

    private static string NewEmail() => $"{Guid.NewGuid():N}@exemplo.com";

    private HttpClient Visitor() => _api.CreateClient(HttpsClient);

    private AppDbContext OpenDatabase() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(factory.ConnectionString).Options);

    private async Task<HttpClient> OwnerAsync() =>
        (await SignInAsync("/api/auth/login", new LoginCommand(ApiFactory.AuthorEmail, factory.AuthorPassword))).Client;

    private Task<(HttpClient Client, UserDto Account)> RegisterAsync() =>
        SignInAsync("/api/auth/register", new RegisterCommand("Pessoa Comum", NewEmail(), Password));

    private async Task<(HttpClient Client, UserDto Account)> SignInAsync(string url, object command)
    {
        var client = Visitor();
        var response = await client.PostAsJsonAsync(url, command);
        response.EnsureSuccessStatusCode();
        var session = (await response.Content.ReadFromJsonAsync<AuthResult>(TestData.Json))!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);
        return (client, session.User);
    }

    private static async Task ChangeRoleAsync(HttpClient owner, Guid id, string role) =>
        (await owner.PutAsJsonAsync($"/api/accounts/{id}/role", new { role })).EnsureSuccessStatusCode();

    private static async Task<PagedResult<AccountDto>> ListAsync(HttpClient owner, string query) =>
        (await owner.GetFromJsonAsync<PagedResult<AccountDto>>($"/api/accounts?{query}", TestData.Json))!;

    /// <summary>Passa por todos os endpoints que mudam o site. Os que são permitidos respondem 400 ou 404, sem mudar nada.</summary>
    private static async Task AssertAccessAsync(HttpClient client, bool edit, bool author)
    {
        var restaurant = $"/api/restaurants/{Guid.NewGuid()}";
        var review = new SaveReviewCommand(4, null, null, null, null, null, null);

        await AssertAllowedAsync(edit, client.PostAsJsonAsync("/api/restaurants", TestData.Restaurant(" ")));
        await AssertAllowedAsync(edit, client.PutAsJsonAsync(restaurant, TestData.Restaurant("Nome")));
        await AssertAllowedAsync(edit, client.UploadAsync([1, 2, 3, 4]));
        await AssertAllowedAsync(author, client.DeleteAsync(restaurant));
        await AssertAllowedAsync(author, client.PutAsJsonAsync($"{restaurant}/reviews/me", review));
        await AssertAllowedAsync(author, client.DeleteAsync($"{restaurant}/reviews/me"));
        await AssertAllowedAsync(author, client.PutAsJsonAsync($"{restaurant}/reviews/joint", new SaveJointReviewCommand("Oi")));
    }

    private static async Task AssertAllowedAsync(bool allowed, Task<HttpResponseMessage> request)
    {
        var response = await request;
        var url = $"{response.RequestMessage!.Method} {response.RequestMessage.RequestUri}";
        if (allowed) Assert.True(response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.NotFound, $"{url}: {response.StatusCode}");
        else Assert.True(response.StatusCode is HttpStatusCode.Forbidden, $"{url}: {response.StatusCode}");
    }
}
