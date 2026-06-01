using UniversityTasksDbFirstApi.DTOs;

namespace UniversityTasksDbFirstApi.Services;

public interface ISubmissionService
{
    Task<SubmissionDto> CreateSubmissionAsync(CreateSubmissionDto dto);
    Task<SubmissionDto> GradeSubmissionAsync(int idSubmission, GradeSubmissionDto dto);
    Task DeleteSubmissionAsync(int idSubmission);
}
