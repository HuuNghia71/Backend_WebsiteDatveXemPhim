using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend_WebsiteDatveXemPhim._01_Controllers;

[ApiController]
[Route("api/combo")]
public class ComboController : ControllerBase
{
    private readonly ISanPhamService _sanPhamService;

    public ComboController(ISanPhamService sanPhamService)
    {
        _sanPhamService = sanPhamService;
    }

    [HttpGet]
    public async Task<ActionResult<List<ComboDto>>> GetAll(
        [FromQuery] string? search = null,
        [FromQuery] bool? trangThai = null)
    {
        var items = await _sanPhamService.GetAllCombosAsync(search, trangThai);
        return Ok(items);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ComboDto>> GetById(int id)
    {
        var item = await _sanPhamService.GetComboByIdAsync(id);
        if (item == null)
        {
            return NotFound(new { message = "Không tìm thấy combo." });
        }
        return Ok(item);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ComboDto>> Create([FromBody] CreateUpdateComboDto request)
    {
        try
        {
            var created = await _sanPhamService.CreateComboAsync(request);
            return CreatedAtAction(nameof(GetById), new { id = created.ComboId }, created);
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

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ComboDto>> Update(int id, [FromBody] CreateUpdateComboDto request)
    {
        try
        {
            var updated = await _sanPhamService.UpdateComboAsync(id, request);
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

    [HttpPatch("{id:int}/trang-thai")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ComboDto>> UpdateStatus(int id, [FromBody] UpdateTrangThaiDto request)
    {
        try
        {
            var updated = await _sanPhamService.UpdateComboTrangThaiAsync(id, request.TrangThai);
            return Ok(updated);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            await _sanPhamService.DeleteComboAsync(id);
            return Ok(new { message = "Đã xóa combo thành công." });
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
