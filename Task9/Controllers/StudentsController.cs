using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversityTasksDbFirstApi.Data;
using UniversityTasksDbFirstApi.DTOs;

namespace UniversityTasksDbFirstApi.Controllers;

[ApiController]
[Route("api/students")]
public class StudentsController : ControllerBase
{
    private readonly UniversityTasksDbContext _context;

    public StudentsController(UniversityTasksDbContext context)
    {
        _context = context;
    }

    [HttpGet("{idStudent:int}/dashboard")]
    public async Task<ActionResult<StudentDashboardDto>> GetStudentDashboard([FromRoute] int idStudent)
    {
        var student = await _context.Students
            .AsNoTracking()
            .Include(s => s.Enrollments)
                .ThenInclude(e => e.Course)
            .Include(s => s.Submissions)
                .ThenInclude(s => s.Assignment)
                    .ThenInclude(a => a.Course)
            .FirstOrDefaultAsync(s => s.StudentId == idStudent);

        if (student is null)
        {
            return NotFound(new { error = "Student not found." });
        }

        var dashboard = new StudentDashboardDto
        {
            StudentId = student.StudentId,
            IndexNumber = student.IndexNumber,
            FullName = student.FullName,
            IsActive = student.IsActive,
            Enrollments = student.Enrollments.Select(e => new StudentDashboardEnrollmentDto
            {
                EnrollmentId = e.EnrollmentId,
                CourseId = e.CourseId,
                CourseCode = e.Course.Code,
                CourseName = e.Course.Name,
                Status = e.Status
            }),
            Submissions = student.Submissions.Select(s => new StudentDashboardSubmissionDto
            {
                SubmissionId = s.SubmissionId,
                AssignmentId = s.AssignmentId,
                AssignmentTitle = s.Assignment.Title,
                CourseCode = s.Assignment.Course.Code,
                RepositoryUrl = s.RepositoryUrl,
                SubmittedAt = s.SubmittedAt,
                Status = s.Status,
                Score = s.Score,
                Feedback = s.Feedback
            })
        };

        return Ok(dashboard);
    }
}
