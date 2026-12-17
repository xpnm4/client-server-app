using EventHub.Application.DTOs;
using EventHub.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace EventHub.Api.Controllers;

/// <summary>Категорії подій.</summary>
[ApiController]
[Route("categories")]
[Produces("application/json")]
public sealed class CategoriesController(CategoryService service) : ControllerBase
{
    /// <summary>Повертає всі категорії з кількістю подій.</summary>
    /// <param name="ct">Токен скасування запиту.</param>
    /// <response code="200">Список категорій.</response>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CategoryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CategoryDto>>> GetAll(CancellationToken ct) =>
        Ok(await service.GetAllAsync(ct));

    /// <summary>Повертає одну категорію.</summary>
    /// <param name="id">Ідентифікатор категорії.</param>
    /// <param name="ct">Токен скасування запиту.</param>
    /// <response code="200">Категорію знайдено.</response>
    /// <response code="404">Категорію не знайдено.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType<CategoryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<CategoryDto>> GetById(int id, CancellationToken ct) =>
        Ok(await service.GetByIdAsync(id, ct));

    /// <summary>Створює категорію.</summary>
    /// <param name="request">Назва категорії.</param>
    /// <param name="ct">Токен скасування запиту.</param>
    /// <response code="201">Категорію створено.</response>
    /// <response code="400">Неправильні дані запиту.</response>
    /// <response code="409">Категорія з такою назвою вже існує.</response>
    [HttpPost]
    [Consumes("application/json")]
    [ProducesResponseType<CategoryDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<CategoryDto>> Create(CategoryRequest request, CancellationToken ct)
    {
        var created = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Перейменовує категорію.</summary>
    /// <param name="id">Ідентифікатор категорії.</param>
    /// <param name="request">Нова назва.</param>
    /// <param name="ct">Токен скасування запиту.</param>
    /// <response code="200">Категорію оновлено.</response>
    /// <response code="400">Неправильні дані запиту.</response>
    /// <response code="404">Категорію не знайдено.</response>
    /// <response code="409">Категорія з такою назвою вже існує.</response>
    [HttpPut("{id:int}")]
    [Consumes("application/json")]
    [ProducesResponseType<CategoryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<CategoryDto>> Update(int id, CategoryRequest request, CancellationToken ct) =>
        Ok(await service.UpdateAsync(id, request, ct));

    /// <summary>Видаляє категорію, якщо в ній немає подій.</summary>
    /// <param name="id">Ідентифікатор категорії.</param>
    /// <param name="ct">Токен скасування запиту.</param>
    /// <response code="204">Категорію видалено.</response>
    /// <response code="404">Категорію не знайдено.</response>
    /// <response code="409">У категорії є події, видалити не можна.</response>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await service.DeleteAsync(id, ct);
        return NoContent();
    }
}
