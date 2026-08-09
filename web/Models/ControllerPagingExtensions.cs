using Microsoft.AspNetCore.Mvc;

namespace AlRiwaf.Web.Models;

public static class ControllerPagingExtensions
{
    public static void SetPager<T>(this Controller controller, PagedResult<T> paged)
    {
        controller.ViewBag.Page = paged.Page;
        controller.ViewBag.TotalPages = paged.TotalPages;
        controller.ViewBag.TotalCount = paged.TotalCount;
        controller.ViewBag.PageSize = paged.PageSize;
    }
}
