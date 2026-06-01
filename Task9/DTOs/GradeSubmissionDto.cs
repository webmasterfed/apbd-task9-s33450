using System.ComponentModel.DataAnnotations;

namespace UniversityTasksDbFirstApi.DTOs;

public class GradeSubmissionDto
{
    [Range(0, int.MaxValue)]
    public int Score { get; set; }

    public string? Feedback { get; set; }
}
