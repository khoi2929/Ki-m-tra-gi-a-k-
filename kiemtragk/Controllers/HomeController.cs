using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using kiemtragk.Models;
using System.Diagnostics;

namespace kiemtragk.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string searchString, int? page)
        {
            // 1. Khởi tạo truy vấn
            int currentPage = page ?? 1;
            int pageSize = 5;
            var coursesQuery = _context.Courses.AsQueryable();

            // 2. Xử lý tìm kiếm (Câu 8)
            if (!string.IsNullOrEmpty(searchString))
            {
                coursesQuery = coursesQuery.Where(c => c.Name.Contains(searchString));
            }

            // 3. Tính toán phân trang dựa trên kết quả đã lọc
            int totalCourses = await coursesQuery.CountAsync();
            int totalPages = (int)Math.Ceiling((double)totalCourses / pageSize);

            if (currentPage < 1) currentPage = 1;
            if (currentPage > totalPages && totalPages > 0) currentPage = totalPages;

            // 4. Lấy dữ liệu theo trang
            var courses = await coursesQuery
                .OrderBy(c => c.Id)
                .Skip((currentPage - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // 5. Truyền thông số qua ViewData
            ViewData["CurrentPage"] = currentPage;
            ViewData["TotalPages"] = totalPages;
            ViewData["SearchString"] = searchString; // Lưu lại để giữ từ khóa trên ô input

            return View(courses);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}