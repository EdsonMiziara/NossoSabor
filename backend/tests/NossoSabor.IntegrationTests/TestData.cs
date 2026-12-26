using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using NossoSabor.Application.Restaurants;

namespace NossoSabor.IntegrationTests;

/// <summary>Dados e passos repetidos nos testes da API.</summary>
internal static class TestData
{
    /// <summary>A API escreve os enums como texto ("inPerson").</summary>
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    /// <summary>Só a assinatura de um JPEG, que é o que a API confere.</summary>
    public static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0, 0, 0, 0, 0];

    public static SaveRestaurantCommand Restaurant(string name) =>
        new(name, "Resumo de teste", "Cafeteria", "Uberaba", null, 2, null, null, null, null);

    public static async Task<RestaurantDetailDto> CreateRestaurantAsync(this HttpClient author, SaveRestaurantCommand command)
    {
        var response = await author.PostAsJsonAsync("/api/restaurants", command);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<RestaurantDetailDto>(Json))!;
    }

    public static async Task<HttpResponseMessage> UploadAsync(this HttpClient client, byte[] bytes)
    {
        using var form = new MultipartFormDataContent { { new ByteArrayContent(bytes), "file", "foto.jpg" } };
        return await client.PostAsync("/api/uploads/images", form);
    }

    /// <summary>Espera o que a API faz em segundo plano.</summary>
    public static async Task WaitUntilAsync(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (!condition())
        {
            Assert.True(DateTime.UtcNow < deadline, "A API não terminou a tempo.");
            await Task.Delay(50);
        }
    }

    public static async Task AssertProblemAsync(this HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(code, problem?.Extensions["code"]?.ToString());
    }
}
