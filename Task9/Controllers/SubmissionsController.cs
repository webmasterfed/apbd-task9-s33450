using Microsoft.AspNetCore.Mvc;
using UniversityTasksDbFirstApi.DTOs;
using UniversityTasksDbFirstApi.Exceptions;
using UniversityTasksDbFirstApi.Services;

namespace UniversityTasksDbFirstApi.Controllers;

[ApiController]
[Route("api/submissions")]
public class SubmissionsController : ControllerBase
{
    private readonly ISubmissionService _submissionService;

    public SubmissionsController(ISubmissionService submissionService)
    {
        _submissionService = submissionService;
    }

    [HttpPost]
    public async Task<ActionResult<SubmissionDto>> CreateSubmission([FromBody] CreateSubmissionDto dto)
    {
        try
        {
            var createdSubmission = await _submissionService.CreateSubmissionAsync(dto);
            return Created($"/api/submissions/{createdSubmission.SubmissionId}", createdSubmission);
        }
        catch (ApiException ex)
        {
            return StatusCode(ex.StatusCode, new { error = ex.Message });
        }
    }

    [HttpPut("{idSubmission:int}/grade")]
    public async Task<ActionResult<SubmissionDto>> GradeSubmission(
        [FromRoute] int idSubmission,
        [FromBody] GradeSubmissionDto dto)
    {
        try
        {
            var gradedSubmission = await _submissionService.GradeSubmissionAsync(idSubmission, dto);
            return Ok(gradedSubmission);
        }
        catch (ApiException ex)
        {
            return StatusCode(ex.StatusCode, new { error = ex.Message });
        }
    }

    [HttpDelete("{idSubmission:int}")]
    public async Task<IActionResult> DeleteSubmission([FromRoute] int idSubmission)
    {
        try
        {
            await _submissionService.DeleteSubmissionAsync(idSubmission);
            return NoContent();
        }
        catch (ApiException ex)
        {
            return StatusCode(ex.StatusCode, new { error = ex.Message });
        }
    }
}
