using AMCS.Infrastructure.Application.DTOs;
using AMCS.Infrastructure.Application.Services;
using AMCS.Infrastructure.Domain.Entities;
using AMCS.Infrastructure.Domain.Repositories;
using AMCS.Infrastructure.Messaging;
using Microsoft.Extensions.Configuration;
using Moq;
using NUnit.Framework;

namespace AMCS.Tests;


[TestFixture]
public sealed class JobOfferServiceTests
{
    private Mock<IJobOfferRepository> _offerRepoMock = null!;
    private Mock<IJobRepository> _jobRepoMock = null!;
    private Mock<IContractorRepository> _contractorRepoMock = null!;
    private Mock<IEventQueuePublisher> _queuePublisherMock = null!;
    private IConfiguration _configuration = null!;
    private JobOfferService _sut = null!;

    private static readonly Guid JobId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid ContractorId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid CustomerId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid OfferId = Guid.Parse("44444444-4444-4444-4444-444444444444");

    [SetUp]
    public void SetUp()
    {
        _offerRepoMock = new Mock<IJobOfferRepository>();
        _jobRepoMock = new Mock<IJobRepository>();
        _contractorRepoMock = new Mock<IContractorRepository>();
        _queuePublisherMock = new Mock<IEventQueuePublisher>();
        _queuePublisherMock.Setup(x => x.PublishAsync(It.IsAny<QueueEvent>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Storage"] = "" }).Build();
        _sut = new JobOfferService(
            _offerRepoMock.Object,
            _jobRepoMock.Object,
            _contractorRepoMock.Object,
            _queuePublisherMock.Object,
            _configuration);
    }

    [Test]
    public async Task GetByIdAsync_WhenOfferExists_ReturnsDto()
    {
        var offer = new JobOffer { Id = OfferId, Price = 100m, JobId = JobId, ContractorId = ContractorId, CreatedAt = DateTime.UtcNow };
        _offerRepoMock.Setup(x => x.GetByIdAsync(OfferId, It.IsAny<CancellationToken>())).ReturnsAsync(offer);

        var result = await _sut.GetByIdAsync(OfferId);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Id, Is.EqualTo(OfferId));
        Assert.That(result.Price, Is.EqualTo(100m));
    }

    [Test]
    public async Task GetByIdAsync_WhenOfferNotFound_ReturnsNull()
    {
        _offerRepoMock.Setup(x => x.GetByIdAsync(OfferId, It.IsAny<CancellationToken>())).ReturnsAsync((JobOffer?)null);

        var result = await _sut.GetByIdAsync(OfferId);

        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task GetByJobIdAsync_ReturnsOffersForJob()
    {
        var offers = new List<JobOffer>
        {
            new() { Id = OfferId, Price = 100m, JobId = JobId, ContractorId = ContractorId, CreatedAt = DateTime.UtcNow }
        };
        _offerRepoMock.Setup(x => x.GetByJobIdAsync(JobId, It.IsAny<CancellationToken>())).ReturnsAsync(offers);

        var result = await _sut.GetByJobIdAsync(JobId);

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].JobId, Is.EqualTo(JobId));
    }

    [Test]
    public async Task CreateAsync_WhenJobAndContractorExist_CreatesOffer()
    {
        var job = new Job { Id = JobId, CustomerId = CustomerId, Description = "Test", StartDate = DateTime.UtcNow, DueDate = DateTime.UtcNow.AddDays(14), Budget = 1000m };
        var contractor = new Contractor { Id = ContractorId, Name = "Bob", Rating = 4.5m };
        var dto = new JobOfferCreateDto(150m, JobId, ContractorId);

        _jobRepoMock.Setup(x => x.GetByIdAsync(JobId, It.IsAny<CancellationToken>())).ReturnsAsync(job);
        _contractorRepoMock.Setup(x => x.GetByIdAsync(ContractorId, It.IsAny<CancellationToken>())).ReturnsAsync(contractor);
        _offerRepoMock.Setup(x => x.CreateAsync(It.IsAny<JobOffer>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((JobOffer o, CancellationToken _) => o);

        var result = await _sut.CreateAsync(dto);

        Assert.That(result.Offer, Is.Not.Null);
        Assert.That(result.Offer!.Price, Is.EqualTo(150m));
        Assert.That(result.Offer.JobId, Is.EqualTo(JobId));
        Assert.That(result.Offer.ContractorId, Is.EqualTo(ContractorId));
        Assert.That(result.IsQueued, Is.False);
        _offerRepoMock.Verify(x => x.CreateAsync(It.IsAny<JobOffer>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void CreateAsync_WhenJobNotFound_ThrowsArgumentException()
    {
        _jobRepoMock.Setup(x => x.GetByIdAsync(JobId, It.IsAny<CancellationToken>())).ReturnsAsync((Job?)null);
        var dto = new JobOfferCreateDto(150m, JobId, ContractorId);

        var ex = Assert.ThrowsAsync<ArgumentException>(() => _sut.CreateAsync(dto));
        Assert.That(ex!.Message, Does.Contain("Job"));
    }

    [Test]
    public void CreateAsync_WhenContractorNotFound_ThrowsArgumentException()
    {
        var job = new Job { Id = JobId, CustomerId = CustomerId, Description = "Test", StartDate = DateTime.UtcNow, DueDate = DateTime.UtcNow.AddDays(14), Budget = 1000m };
        _jobRepoMock.Setup(x => x.GetByIdAsync(JobId, It.IsAny<CancellationToken>())).ReturnsAsync(job);
        _contractorRepoMock.Setup(x => x.GetByIdAsync(ContractorId, It.IsAny<CancellationToken>())).ReturnsAsync((Contractor?)null);
        var dto = new JobOfferCreateDto(150m, JobId, ContractorId);

        var ex = Assert.ThrowsAsync<ArgumentException>(() => _sut.CreateAsync(dto));
        Assert.That(ex!.Message, Does.Contain("Contractor"));
    }

    [Test]
    public async Task UpdateAsync_WhenOfferExists_UpdatesAndReturnsDto()
    {
        var offer = new JobOffer { Id = OfferId, Price = 100m, JobId = JobId, ContractorId = ContractorId, CreatedAt = DateTime.UtcNow };
        _offerRepoMock.Setup(x => x.GetByIdAsync(OfferId, It.IsAny<CancellationToken>())).ReturnsAsync(offer);
        _offerRepoMock.Setup(x => x.UpdateAsync(It.IsAny<JobOffer>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((JobOffer o, CancellationToken _) => o);

        var result = await _sut.UpdateAsync(OfferId, 200m);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Price, Is.EqualTo(200m));
    }

    [Test]
    public async Task UpdateAsync_WhenOfferNotFound_ReturnsNull()
    {
        _offerRepoMock.Setup(x => x.GetByIdAsync(OfferId, It.IsAny<CancellationToken>())).ReturnsAsync((JobOffer?)null);

        var result = await _sut.UpdateAsync(OfferId, 200m);

        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task DeleteAsync_WhenOfferExists_ReturnsTrue()
    {
        _offerRepoMock.Setup(x => x.DeleteAsync(OfferId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await _sut.DeleteAsync(OfferId);

        Assert.That(result, Is.True);
    }

    [Test]
    public async Task AcceptOfferAsync_WhenValid_UpdatesJobAndReturnsSuccess()
    {
        var offer = new JobOffer { Id = OfferId, JobId = JobId, ContractorId = ContractorId, Price = 100m, CreatedAt = DateTime.UtcNow };
        var job = new Job { Id = JobId, CustomerId = CustomerId, Description = "Test", AcceptedOfferId = null };

        _offerRepoMock.Setup(x => x.GetByIdAsync(OfferId, It.IsAny<CancellationToken>())).ReturnsAsync(offer);
        _jobRepoMock.Setup(x => x.GetByIdAsync(JobId, It.IsAny<CancellationToken>())).ReturnsAsync(job);
        _jobRepoMock.Setup(x => x.SetAcceptedOfferAsync(JobId, OfferId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await _sut.AcceptOfferAsync(OfferId, CustomerId);

        Assert.That(result.Success, Is.True);
        Assert.That(result.IsQueued, Is.False);
        _jobRepoMock.Verify(x => x.SetAcceptedOfferAsync(JobId, OfferId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void AcceptOfferAsync_WhenJobNotFound_ThrowsInvalidOperationException()
    {
        var offer = new JobOffer { Id = OfferId, JobId = JobId, ContractorId = ContractorId, Price = 100m, CreatedAt = DateTime.UtcNow };
        _offerRepoMock.Setup(x => x.GetByIdAsync(OfferId, It.IsAny<CancellationToken>())).ReturnsAsync(offer);
        _jobRepoMock.Setup(x => x.GetByIdAsync(JobId, It.IsAny<CancellationToken>())).ReturnsAsync((Job?)null);

        var ex = Assert.ThrowsAsync<InvalidOperationException>(() => _sut.AcceptOfferAsync(OfferId, CustomerId));
        Assert.That(ex!.Message, Does.Contain("Job"));
    }

    [Test]
    public void AcceptOfferAsync_WhenCustomerDoesNotOwnJob_ThrowsInvalidOperationException()
    {
        var offer = new JobOffer { Id = OfferId, JobId = JobId, ContractorId = ContractorId, Price = 100m, CreatedAt = DateTime.UtcNow };
        var job = new Job { Id = JobId, CustomerId = Guid.NewGuid(), Description = "Test", StartDate = DateTime.UtcNow, DueDate = DateTime.UtcNow.AddDays(14), Budget = 1000m, AcceptedOfferId = null };
        _offerRepoMock.Setup(x => x.GetByIdAsync(OfferId, It.IsAny<CancellationToken>())).ReturnsAsync(offer);
        _jobRepoMock.Setup(x => x.GetByIdAsync(JobId, It.IsAny<CancellationToken>())).ReturnsAsync(job);

        var ex = Assert.ThrowsAsync<InvalidOperationException>(() => _sut.AcceptOfferAsync(OfferId, CustomerId));
        Assert.That(ex!.Message, Does.Contain("customer"));
    }

    [Test]
    public async Task AcceptOfferAsync_WhenOfferNotFound_ReturnsNotSuccess()
    {
        _offerRepoMock.Setup(x => x.GetByIdAsync(OfferId, It.IsAny<CancellationToken>())).ReturnsAsync((JobOffer?)null);

        var result = await _sut.AcceptOfferAsync(OfferId, CustomerId);

        Assert.That(result.Success, Is.False);
    }
}
