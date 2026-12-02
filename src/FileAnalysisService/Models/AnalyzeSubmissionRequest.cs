using System.ComponentModel.DataAnnotations;

namespace FileAnalysisService.Models;

public record AnalyzeSubmissionRequest(
    [Required] Guid SubmissionId,
    [Required] Guid FileId,
    [Required] string StudentName,
    [Required] string AssignmentId);
