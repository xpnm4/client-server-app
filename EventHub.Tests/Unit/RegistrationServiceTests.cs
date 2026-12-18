using EventHub.Application.Authorization;
using EventHub.Application.BackgroundJobs;
using EventHub.Application.Interfaces;
using EventHub.Application.Services;
using EventHub.Domain.Entities;
using EventHub.Domain.Interfaces;
using Moq;

namespace EventHub.Tests.Unit;

public sealed class RegistrationServiceTests
{
    [Fact]
    public async Task CreateAsync_WithFreeSeat_TakesAttendeeFromProfile()
    {
        var user = new User { Email = "student@example.com", FirstName = "Oksana", LastName = "Koval" };
        var actor = new CurrentActor(user.Id, [nameof(Authority.RegistrationsCreateOwn)]);
        var users = new Mock<IUserRepository>();
        users.Setup(r => r.GetByIdAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        var eventRepository = new Mock<IEventRepository>();
        eventRepository
            .Setup(r => r.GetByIdAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Event { Capacity = 20, Date = DateTimeOffset.UtcNow.AddDays(10) });

        var registrationRepository = new Mock<IRegistrationRepository>();
        registrationRepository
            .Setup(r => r.ExistsAsync(7, user.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        registrationRepository
            .Setup(r => r.CountActiveByEventIdAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(3);

        Registration? saved = null;
        registrationRepository
            .Setup(r => r.AddAsync(It.IsAny<Registration>(), It.IsAny<CancellationToken>()))
            .Callback<Registration, CancellationToken>((registration, _) => saved = registration)
            .Returns(Task.CompletedTask);

        Func<CancellationToken, Task>? queued = null;
        var queue = new Mock<IBackgroundTaskQueue>();
        queue.Setup(q => q.QueueAsync(It.IsAny<Func<CancellationToken, Task>>()))
            .Callback<Func<CancellationToken, Task>>(workItem => queued = workItem)
            .Returns(ValueTask.CompletedTask);
        var jobId = Guid.NewGuid();
        var statuses = new List<BackgroundJobStatus>();
        var statusStore = new Mock<IJobStatusStore>();
        statusStore.Setup(s => s.CreateJob()).Returns(jobId);
        statusStore.Setup(s => s.SetStatus(jobId, It.IsAny<BackgroundJobStatus>()))
            .Callback<Guid, BackgroundJobStatus>((_, status) => statuses.Add(status));
        var sender = new Mock<IRegistrationConfirmationSender>();
        sender.Setup(s => s.SendAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var service = new RegistrationService(eventRepository.Object, registrationRepository.Object, Mock.Of<IEventQueries>(),
            queue.Object, statusStore.Object, sender.Object, users.Object);

        var result = await service.CreateAsync(7, actor, CancellationToken.None);

        Assert.Equal(jobId, result.JobId);
        Assert.Equal("Oksana", result.Registration.AttendeeName);
        Assert.Equal("student@example.com", result.Registration.AttendeeEmail);
        Assert.Equal("pending", result.Registration.Status);
        Assert.NotNull(saved);
        Assert.Equal(7, saved.EventId);
        Assert.Equal(user.Id, saved.UserId);
        registrationRepository.Verify(r => r.AddAsync(It.IsAny<Registration>(), It.IsAny<CancellationToken>()), Times.Once);
        sender.Verify(s => s.SendAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);

        Assert.NotNull(queued);
        await queued(CancellationToken.None);

        Assert.Equal([BackgroundJobStatus.Processing, BackgroundJobStatus.Done], statuses);
        sender.Verify(s => s.SendAsync("student@example.com", It.IsAny<CancellationToken>()), Times.Once);
    }
}
