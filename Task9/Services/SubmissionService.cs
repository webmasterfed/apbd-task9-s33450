using Microsoft.EntityFrameworkCore;
using UniversityTasksDbFirstApi.Data;
using UniversityTasksDbFirstApi.DTOs;
using UniversityTasksDbFirstApi.Exceptions;
using UniversityTasksDbFirstApi.Models;

namespace UniversityTasksDbFirstApi.Services;

public class SubmissionService : ISubmissionService
{
    private readonly UniversityTasksDbContext _context;

    public SubmissionService(UniversityTasksDbContext context)
    {
        _context = context;
    }

    public async Task<SubmissionDto> CreateSubmissionAsync(CreateSubmissionDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.RepositoryUrl))
        {
            throw new BadRequestException("Repository URL cannot be blank.");
        }

        if (!dto.RepositoryUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            throw new BadRequestException("Repository URL must start with https://.");
        }

        var student = await _context.Students
            .FirstOrDefaultAsync(s => s.StudentId == dto.StudentId);

        if (student is null)
        {
            throw new NotFoundException("Student not found.");
        }

        if (!student.IsActive)
        {
            throw new BadRequestException("Inactive students cannot submit solutions.");
        }

        var assignment = await _context.Assignments
            .Include(a => a.Course)
            .FirstOrDefaultAsync(a => a.AssignmentId == dto.AssignmentId);

        if (assignment is null)
        {
            throw new NotFoundException("Assignment not found.");
        }

        if (!assignment.IsPublished)
        {
            throw new BadRequestException("Cannot submit to an unpublished assignment.");
        }

        var isEnrolled = await _context.Enrollments.AnyAsync(e =>
            e.StudentId == dto.StudentId &&
            e.CourseId == assignment.CourseId &&
            (e.Status == "Active" || e.Status == "Completed"));

        if (!isEnrolled)
        {
            throw new BadRequestException("Student is not actively or successfully enrolled in the assignment course.");
        }

        var alreadySubmitted = await _context.Submissions.AnyAsync(s =>
            s.StudentId == dto.StudentId && s.AssignmentId == dto.AssignmentId);

        if (alreadySubmitted)
        {
            throw new ConflictException("This student has already submitted this assignment.");
        }

        var now = DateTime.UtcNow;

        var submission = new Submission
        {
            AssignmentId = dto.AssignmentId,
            StudentId = dto.StudentId,
            RepositoryUrl = dto.RepositoryUrl.Trim(),
            SubmittedAt = now,
            Status = assignment.IsOverdue(now) ? "Late" : "Submitted"
        };

        await _context.Submissions.AddAsync(submission);
        await _context.SaveChangesAsync();

        return await GetSubmissionDtoByIdAsync(submission.SubmissionId);
    }

    public async Task<SubmissionDto> GradeSubmissionAsync(int idSubmission, GradeSubmissionDto dto)
    {
        var submission = await _context.Submissions
            .Include(s => s.Assignment)
                .ThenInclude(a => a.Course)
            .Include(s => s.Student)
            .FirstOrDefaultAsync(s => s.SubmissionId == idSubmission);

        if (submission is null)
        {
            throw new NotFoundException("Submission not found.");
        }

        if (dto.Score < 0)
        {
            throw new BadRequestException("Score cannot be lower than 0.");
        }

        if (dto.Score > submission.Assignment.MaxPoints)
        {
            throw new BadRequestException("Score cannot be higher than the assignment max points.");
        }

        // Change Tracker demonstration:
        // the entity is loaded and tracked, so changing properties and calling SaveChangesAsync()
        // is enough for EF Core to generate the UPDATE statement.
        submission.Score = dto.Score;
        submission.Feedback = dto.Feedback;
        submission.Status = "Graded";

        await _context.SaveChangesAsync();

        return MapSubmissionToDto(submission);
    }

    public async Task DeleteSubmissionAsync(int idSubmission)
    {
        var submission = await _context.Submissions
            .FirstOrDefaultAsync(s => s.SubmissionId == idSubmission);

        if (submission is null)
        {
            throw new NotFoundException("Submission not found.");
        }

        if (string.Equals(submission.Status, "Graded", StringComparison.OrdinalIgnoreCase))
        {
            throw new BadRequestException("A graded submission cannot be deleted.");
        }

        _context.Submissions.Remove(submission);
        await _context.SaveChangesAsync();
    }

    private async Task<SubmissionDto> GetSubmissionDtoByIdAsync(int idSubmission)
    {
        var dto = await _context.Submissions
            .AsNoTracking()
            .Where(s => s.SubmissionId == idSubmission)
            .Select(s => new SubmissionDto
            {
                SubmissionId = s.SubmissionId,
                RepositoryUrl = s.RepositoryUrl,
                SubmittedAt = s.SubmittedAt,
                Status = s.Status,
                Score = s.Score,
                Feedback = s.Feedback,
                Student = new SubmissionStudentDto
                {
                    StudentId = s.Student.StudentId,
                    IndexNumber = s.Student.IndexNumber,
                    FullName = s.Student.FirstName + " " + s.Student.LastName
                },
                Assignment = new SubmissionAssignmentDto
                {
                    AssignmentId = s.Assignment.AssignmentId,
                    Title = s.Assignment.Title,
                    MaxPoints = s.Assignment.MaxPoints,
                    CourseCode = s.Assignment.Course.Code
                }
            })
            .FirstOrDefaultAsync();

        if (dto is null)
        {
            throw new NotFoundException("Submission not found.");
        }

        return dto;
    }

    private static SubmissionDto MapSubmissionToDto(Submission submission)
    {
        return new SubmissionDto
        {
            SubmissionId = submission.SubmissionId,
            RepositoryUrl = submission.RepositoryUrl,
            SubmittedAt = submission.SubmittedAt,
            Status = submission.Status,
            Score = submission.Score,
            Feedback = submission.Feedback,
            Student = new SubmissionStudentDto
            {
                StudentId = submission.Student.StudentId,
                IndexNumber = submission.Student.IndexNumber,
                FullName = submission.Student.FullName
            },
            Assignment = new SubmissionAssignmentDto
            {
                AssignmentId = submission.Assignment.AssignmentId,
                Title = submission.Assignment.Title,
                MaxPoints = submission.Assignment.MaxPoints,
                CourseCode = submission.Assignment.Course.Code
            }
        };
    }
}
