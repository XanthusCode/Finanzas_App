using Finanzas.Application.DTOs;
using Finanzas.Application.Services;
using Microsoft.AspNetCore.Mvc;
using Finanzas.Application.Exceptions;

namespace Finanzas.API;

[Route("[controller]")]
public class IngresosController(IngresosService service) : BaseController
{
    private readonly IngresosService _service = service;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int mes, [FromQuery] int anio)
    {
        var ingresos = await _service.GetByMesAsync(mes, anio, UserId);
        return Ok(ingresos);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CrearIngresoDto dto)
    {
        if (!PeriodoValido(dto.Mes, dto.Anio)) return BadRequest("Mes o año inválido.");
        var creado = await _service.CreateAsync(dto, UserId);
        return CreatedAtAction(nameof(GetAll), creado);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] EditarIngresoDto dto)
    {
        try{
            var actualizada = await _service.UpdateAsync(id, dto, UserId);
            if (actualizada is null) return NotFound();
            return Ok(actualizada);
        }
        catch (ReglaNegocioException ex)
        {
            return BadRequest(new { message = ex.Message });
        } 
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try{
            var eliminado = await _service.DeleteAsync(id, UserId);
            if (!eliminado) return NotFound();
            return NoContent();
        }
        catch (ReglaNegocioException ex)
        {
            return BadRequest(new { message = ex.Message });
        } 
    }

    [HttpPost("copiar-recurrentes")]
    public async Task<IActionResult> CopiarRecurrentes([FromQuery] int mes, [FromQuery] int anio)
    {
        if (!PeriodoValido(mes, anio)) return BadRequest("Mes o año inválido.");
        var copiados = await _service.CopiarRecurrentesAsync(mes, anio, UserId);
        return Ok(copiados);
    }
}
