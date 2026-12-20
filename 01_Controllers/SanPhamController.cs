using Backend_WebsiteDatveXemPhim._02_Services._01_Interface;
using Backend_WebsiteDatveXemPhim._04_DOT;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend_WebsiteDatveXemPhim._01_Controllers;

[ApiController]
[Route("api/san-pham")]
public class SanPhamController : ControllerBase
{
    private readonly ISanPhamService _sanPhamService;

    public SanPhamController(ISanPhamService sanPhamService)
    {
        _sanPhamService = sanPhamService;
    }

    [HttpGet]
    public async Task<ActionResult<List<SanPhamDto>>> GetAll(
        [FromQuery] string? search = null,
        [FromQuery] string? loai = null,
        [FromQuery] bool? trangThai = null)
    {
        try
        {
            var items = await _sanPhamService.GetAllSanPhamsAsync(search, loai, trangThai);
            return Ok(items);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<SanPhamDto>> GetById(int id)
    {
        var item = await _sanPhamService.GetSanPhamByIdAsync(id);
        if (item == null)
        {
            return NotFound(new { message = "Không tìm thấy sản phẩm." });
        }
        return Ok(item);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<SanPhamDto>> Create([FromBody] CreateUpdateSanPhamDto request)
    {
        try
        {
            var created = await _sanPhamService.CreateSanPhamAsync(request);
            return CreatedAtAction(nameof(GetById), new { id = created.SanPhamId }, created);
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
    public async Task<ActionResult<SanPhamDto>> Update(int id, [FromBody] CreateUpdateSanPhamDto request)
    {
        try
        {
            var updated = await _sanPhamService.UpdateSanPhamAsync(id, request);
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
    public async Task<ActionResult<SanPhamDto>> UpdateStatus(int id, [FromBody] UpdateTrangThaiDto request)
    {
        try
        {
            var updated = await _sanPhamService.UpdateSanPhamTrangThaiAsync(id, request.TrangThai);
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
            await _sanPhamService.DeleteSanPhamAsync(id);
            return Ok(new { message = "Đã xóa sản phẩm thành công." });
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
