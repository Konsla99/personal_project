using System.IO;
using System.Text.Json.Serialization;
using DeskFlow.Services;

namespace DeskFlow.Models;

public enum TaskReferenceKind
{
    File,
    Folder,
    Web
}

public sealed class TaskReference
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public TaskReferenceKind Kind { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;

    [JsonIgnore]
    public string KindLabel => Kind switch
    {
        TaskReferenceKind.File => LocalizationService.Get("ReferenceKind_File"),
        TaskReferenceKind.Folder => LocalizationService.Get("ReferenceKind_Folder"),
        _ => LocalizationService.Get("ReferenceKind_Web")
    };

    [JsonIgnore]
    public bool IsAvailable => Kind switch
    {
        TaskReferenceKind.File => File.Exists(Location),
        TaskReferenceKind.Folder => Directory.Exists(Location),
        TaskReferenceKind.Web => Uri.TryCreate(Location, UriKind.Absolute, out var uri)
                                 && uri.Scheme is "http" or "https",
        _ => false
    };

    [JsonIgnore]
    public string AvailabilityLabel => IsAvailable
        ? LocalizationService.Get("Reference_Available")
        : LocalizationService.Get("Reference_Missing");

    public TaskReference Copy() => new()
    {
        Id = Id,
        Kind = Kind,
        Description = Description,
        Location = Location
    };
}
