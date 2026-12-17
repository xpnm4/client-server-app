using EventHub.Application.DTOs;
using EventHub.Application.Interfaces;
using EventHub.Application.Services;
using EventHub.Domain.Entities;
using EventHub.Domain.Interfaces;
using Moq;

namespace EventHub.Tests.Unit;

public sealed class RegistrationServiceTests
{
    [Fact]
    public async Task CreateAsync_WithFreeSeat_NormalizesEmailAndSavesRegistration()
    {
        var eventRepository = new Mock<IEventRepository>();
        eventRepository
            .Setup(r => r.GetByIdAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Event { Capacity = 20, Date = DateTimeOffset.UtcNow.AddDays(10) });

        var registrationRepository = new Mock<IRegistrationRepository>();
        registrationRepository
            .Setup(r => r.ExistsAsync(7, "student@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        registrationRepository
            .Setup(r => r.CountActiveByEventIdAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(3);

        Registration? saved = null;
        registrationRepository
            .Setup(r => r.AddAsync(It.IsAny<Registration>(), It.IsAny<CancellationToken>()))
            .Callback<Registration, CancellationToken>((registration, _) => saved = registration)
            .Returns(Task.CompletedTask);

        var service = new RegistrationService(eventRepository.Object, registrationRepository.Object, Mock.Of<IEventQueries>());

        var result = await service.CreateAsync(7, new CreateRegistrationRequest
        {
            AttendeeName = "    Oksana   ",
            AttendeeEmail = "   STUDENT@EXAMPLE.COM   "
        }, CancellationToken.None);

        Assert.Equal("Oksana", result.AttendeeName);
        Assert.Equal("student@example.com", result.AttendeeEmail);
        Assert.Equal("pending", result.Status);
        Assert.NotNull(saved);
        Assert.Equal(7, saved.EventId);
        registrationRepository.Verify(r => r.AddAsync(It.IsAny<Registration>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
