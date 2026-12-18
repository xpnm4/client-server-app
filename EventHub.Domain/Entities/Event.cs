namespace EventHub.Domain.Entities;

public sealed class Event
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Location { get; set; } = string.Empty;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public DateTimeOffset Date { get; set; }
    public int Capacity { get; set; }
    public string Organizer { get; set; } = string.Empty;
    public string? CoverImagePath { get; set; }
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid? OrganizerId { get; set; }
    public User? OrganizerUser { get; set; }
    public ICollection<Registration> Registrations { get; set; } = [];
}
