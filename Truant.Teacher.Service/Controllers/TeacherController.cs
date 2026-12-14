using Microsoft.AspNetCore.Mvc;
using Truant.Contracts.Teacher;
using Truant.Teacher.Service.Services;

namespace Truant.Teacher.Service.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class TeacherController : ControllerBase
{
    private readonly TeacherLogicService teacherService;

    public TeacherController(TeacherLogicService teacherService) => this.teacherService = teacherService;

    [HttpPost("session")]
    public async Task<ActionResult<TeacherSessionResponse>> Initialize([FromBody] InitializeTeacherRequest request, CancellationToken cancellationToken)
    {
        if (request.SemesterId <= 0) return BadRequest("Некорректный ID семестра.");
        return Ok(await teacherService.InitializeAsync(request, cancellationToken));
    }

    [HttpPost("ask")]
    public async Task<ActionResult<AskTeacherResponse>> Ask([FromBody] AskTeacherRequest request, CancellationToken cancellationToken)
    {
        if (request.SemesterId <= 0 || request.DayNumber <= 0)
            return BadRequest("Некорректный ID семестра или номер дня.");
        var result = await teacherService.AskAsync(request, cancellationToken);
        return result == null ? NotFound("Сессия преподавателя не найдена для этого семестра.") : Ok(result);
    }
}
