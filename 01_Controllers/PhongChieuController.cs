using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend_WebsiteDatveXemPhim._01_Controllers;

[ApiController]
[Route("api/phong-chieu")]
public class PhongChieuController : ControllerBase
{
    private readonly IPhongChieuService _phongChieuService;

    public PhongChieuController(IPhongChieuService phongChieuService)
    {
        _phongChieuService = phongChieuService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? search, [FromQuery] bool? trangThai)
    {
        var rooms = await _phongChieuService.GetAllAsync(search, trangThai);
        return Ok(rooms);
    }

    [HttpGet("loai-ghe")]
    public async Task<IActionResult> GetLoaiGhes()
    {
        var types = await _phongChieuService.GetLoaiGhesAsync();
        return Ok(types);
    }

    [HttpGet("{id:int}/so-do-ghe")]
    public async Task<IActionResult> GetSeatMap(int id)
    {
        var seatMap = await _phongChieuService.GetSeatMapAsync(id);
        if (seatMap == null)
        {
            return NotFound(new { message = "Không tìm thấy phòng chiếu." });
        }

        return Ok(seatMap);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUpdatePhongChieuDto request)
    {
        try
        {
            var created = await _phongChieuService.CreateAsync(request);
            return CreatedAtAction(nameof(GetSeatMap), new { id = created.PhongChieu.PhongChieuId }, created);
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
    public async Task<IActionResult> Update(int id, [FromBody] CreateUpdatePhongChieuDto request)
    {
        try
        {
            var updated = await _phongChieuService.UpdateAsync(id, request);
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
    [HttpPut("{id:int}/so-do-ghe")]
    public async Task<IActionResult> UpdateSeatMap(int id, [FromBody] UpdateSeatMapRequestDto request)
    {
        try
        {
            var updated = await _phongChieuService.UpdateSeatMapAsync(id, request);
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
            await _phongChieuService.DeleteAsync(id);
            return Ok(new { message = "Xóa phòng chiếu thành công." });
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
