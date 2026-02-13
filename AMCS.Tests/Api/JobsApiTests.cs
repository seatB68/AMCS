using System.Net;
using System.Net.Http.Json;
using AMCS.Controllers;
using AMCS.Infrastructure.Application.DTOs;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using NUnit.Framework;

namespace AMCS.Tests.Api;

[TestFixture]
public sealed class JobsApiTests
{
    private WebApplicationFactory<JobsController> _factory = null!;
    private HttpClient _client = null!;

    [SetUp]
    public void SetUp()
    {
        _factory = new WebApplicationFactory<JobsController>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Testing"));
        _client = _factory.CreateClient();
    }

    [TearDown]
    public void TearDown()
    {
        _client?.Dispose();
        _factory?.Dispose();
    }

    [Test]
    public async Task GetJobs_ReturnsOk()
    {
        var response = await _client.GetAsync("/jobs");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task GetJobs_WithSkipTake_ReturnsOk()
    {
        var response = await _client.GetAsync("/jobs?skip=0&take=10");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var jobs = await response.Content.ReadFromJsonAsync<List<JobDto>>();
        Assert.That(jobs, Is.Not.Null);
    }

    [Test]
    public async Task GetJobById_WhenNotFound_Returns404()
    {
        var id = Guid.NewGuid();
        var response = await _client.GetAsync($"/jobs/{id}");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }
}
