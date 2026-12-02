namespace FileStoringService.Data.Entities;

public class SubmissionEntity
{
    public Guid Id { get; set; }
    public Guid FileId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string AssignmentId { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string StoredFileName { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public DateTime CreatedAt { get; set; }
}
