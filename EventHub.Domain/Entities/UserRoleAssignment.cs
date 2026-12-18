namespace EventHub.Domain.Entities;

public sealed class UserRoleAssignment
{
    public Guid UserId { get; set; }
    public UserRole Role { get; set; }
}
