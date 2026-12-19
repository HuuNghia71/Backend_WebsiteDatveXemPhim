namespace Backend_WebsiteDatveXemPhim._04_DOT;

public class PagedPhimResultDto
{
    public List<PhimDto> Items { get; set; } = new();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
    public int TotalAllCount { get; set; }
}
