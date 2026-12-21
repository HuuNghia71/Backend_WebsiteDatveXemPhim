using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend_WebsiteDatveXemPhim._01_Controllers;

[ApiController]
[Route("api/suat-chieu")]
public class SuatChieuController : ControllerBase
{
    private readonly ISuatChieuService _suatChieuService;

    public SuatChieuController(ISuatChieuService suatChieuService)
    {
        _suatChieuService = suatChieuService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search,
        [FromQuery] DateOnly? ngay,
        [FromQuery] int? phongChieuId,
        [FromQuery] int? phimId,
        [FromQuery] string? trangThai)
    {
        try
        {
            var list = await _suatChieuService.GetAllAsync(search, ngay, phongChieuId, phimId, trangThai);
            return Ok(list);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await _suatChieuService.GetByIdAsync(id);
        if (item == null)
        {
            return NotFound(new { message = "Không tìm thấy suất chiếu." });
        }

        return Ok(item);
    }

    [HttpGet("{id:int}/so-do-ghe")]
    public async Task<IActionResult> GetSeatMap(int id)
    {
        var seatMap = await _suatChieuService.GetSeatMapAsync(id);
        if (seatMap == null)
        {
            return NotFound(new { message = "Không tìm thấy suất chiếu." });
        }

        return Ok(seatMap);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("check-conflict")]
    public async Task<IActionResult> CheckConflict([FromBody] CheckSuatChieuConflictRequestDto request)
    {
        try
        {
            var result = await _suatChieuService.CheckConflictAsync(request);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUpdateSuatChieuDto request)
    {
        try
        {
            var created = await _suatChieuService.CreateAsync(request);
            return CreatedAtAction(nameof(GetById), new { id = created.SuatChieuId }, created);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] CreateUpdateSuatChieuDto request)
    {
        try
        {
            var updated = await _suatChieuService.UpdateAsync(id, request);
            return Ok(updated);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            await _suatChieuService.DeleteAsync(id);
            return Ok(new { message = "Xóa suất chiếu thành công." });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }
}
