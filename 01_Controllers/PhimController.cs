using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend_WebsiteDatveXemPhim._01_Controllers;

[ApiController]
[Route("api/phim")]
public class PhimController : ControllerBase
{
    private readonly IPhimService _phimService;

    public PhimController(IPhimService phimService)
    {
        _phimService = phimService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search,
        [FromQuery] string? trangThai,
        [FromQuery] int? theLoaiId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 9)
    {
        try
        {
            var data = await _phimService.GetPagedAsync(search, trangThai, theLoaiId, page, pageSize);
            return Ok(data);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("noi-bat")]
    public async Task<IActionResult> GetFeatured([FromQuery] int top = 3)
    {
        var items = await _phimService.GetFeaturedAsync(top);
        return Ok(items);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await _phimService.GetByIdAsync(id);
        if (item == null)
        {
            return NotFound(new { message = "Không tìm thấy phim." });
        }

        return Ok(item);
    }

    [HttpGet("{id:int}/suat-chieu")]
    public async Task<IActionResult> GetSuatChieusByDate(int id, [FromQuery] DateOnly? ngay)
    {
        try
        {
            var result = await _phimService.GetSuatChieusByDateAsync(id, ngay);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpGet("{id:int}/danh-gia")]
    public async Task<IActionResult> GetDanhGias(int id)
    {
        try
        {
            var reviews = await _phimService.GetDanhGiasAsync(id);
            return Ok(reviews);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUpdatePhimDto request)
    {
        try
        {
            var created = await _phimService.CreateAsync(request);
            return CreatedAtAction(nameof(GetById), new { id = created.PhimId }, created);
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
    public async Task<IActionResult> Update(int id, [FromBody] CreateUpdatePhimDto request)
    {
        try
        {
            var updated = await _phimService.UpdateAsync(id, request);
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
            await _phimService.DeleteAsync(id);
            return Ok(new { message = "Xóa phim thành công." });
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
