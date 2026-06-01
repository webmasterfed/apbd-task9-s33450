using System.ComponentModel.DataAnnotations;

namespace UniversityTasksDbFirstApi.DTOs;

public class CreateSubmissionDto
{
    [Range(1, int.MaxValue)]
    public int AssignmentId { get; set; }

    [Range(1, int.MaxValue)]
    public int StudentId { get; set; }

    [Required]
    public string RepositoryUrl { get; set; } = null!;
}
