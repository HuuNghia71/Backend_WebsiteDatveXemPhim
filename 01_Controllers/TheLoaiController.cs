using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend_WebsiteDatveXemPhim._01_Controllers;

[ApiController]
[Route("api/the-loai")]
public class TheLoaiController : ControllerBase
{
    private readonly ITheLoaiService _theLoaiService;

    public TheLoaiController(ITheLoaiService theLoaiService)
    {
        _theLoaiService = theLoaiService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? search, [FromQuery] bool? trangThai)
    {
        var data = await _theLoaiService.GetAllAsync(search, trangThai);
        return Ok(data);
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary()
    {
        var summary = await _theLoaiService.GetSummaryAsync();
        return Ok(summary);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await _theLoaiService.GetByIdAsync(id);
        if (item == null)
        {
            return NotFound(new { message = "Không tìm thấy thể loại." });
        }

        return Ok(item);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUpdateTheLoaiDto request)
    {
        try
        {
            var created = await _theLoaiService.CreateAsync(request);
            return CreatedAtAction(nameof(GetById), new { id = created.TheLoaiId }, created);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] CreateUpdateTheLoaiDto request)
    {
        try
        {
            var updated = await _theLoaiService.UpdateAsync(id, request);
            return Ok(updated);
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

    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:int}/trang-thai")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateTheLoaiStatusDto request)
    {
        try
        {
            var updated = await _theLoaiService.UpdateStatusAsync(id, request.TrangThai);
            return Ok(updated);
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

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            await _theLoaiService.DeleteAsync(id);
            return Ok(new { message = "Xóa thể loại thành công." });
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
