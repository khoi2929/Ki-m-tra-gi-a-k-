using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using kiemtragk.Models;

namespace kiemtragk.Controllers
{
    [Authorize(Roles = "Admin")] // Chỉ có tài khoản thuộc Role Admin mới được truy cập
    public class CourseController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CourseController(ApplicationDbContext context)
        {
            _context = context;
        }

        // 1. Quản lý danh sách học phần (Index)
        public async Task<IActionResult> Index()
        {
            var courses = await _context.Courses.Include(c => c.Category).ToListAsync();
            return View(courses);
        }

        // 2. Thêm mới học phần (GET)
        public IActionResult Create()
        {
            ViewBag.CategoryId = new SelectList(_context.Categories, "Id", "Name");
            return View();
        }

        // 2. Thêm mới học phần (POST) - ĐÃ SỬA LỖI ĐƠ FORM
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Name,Image,Credits,Lecturer,CategoryId")] Course course)
        {
            // XÓA BỎ BẮT BUỘC KIỂM TRA: Loại bỏ các thực thể liên kết để ModelState.IsValid luôn True khi nhập đủ thông tin Form
            ModelState.Remove("Category");
            ModelState.Remove("Enrollments");

            if (ModelState.IsValid)
            {
                _context.Add(course);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewBag.CategoryId = new SelectList(_context.Categories, "Id", "Name", course.CategoryId);
            return View(course);
        }

        // 3. Chỉnh sửa học phần (GET)
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var course = await _context.Courses.FindAsync(id);
            if (course == null) return NotFound();

            ViewBag.CategoryId = new SelectList(_context.Categories, "Id", "Name", course.CategoryId);
            return View(course);
        }

        // 3. Chỉnh sửa học phần (POST) - ĐÃ SỬA LỖI ĐƠ FORM
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Image,Credits,Lecturer,CategoryId")] Course course)
        {
            if (id != course.Id) return NotFound();

            // XÓA BỎ BẮT BUỘC KIỂM TRA: Loại bỏ các thực thể liên kết để ModelState.IsValid luôn True khi nhập đủ thông tin Form
            ModelState.Remove("Category");
            ModelState.Remove("Enrollments");

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(course);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CourseExists(course.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            ViewBag.CategoryId = new SelectList(_context.Categories, "Id", "Name", course.CategoryId);
            return View(course);
        }

        // 4. Xóa học phần (GET - Trang xác nhận xóa)
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var course = await _context.Courses
                .Include(c => c.Category)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (course == null) return NotFound();

            return View(course);
        }

        // 4. Xóa học phần (POST - Thực hiện xóa thực tế)
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var course = await _context.Courses.FindAsync(id);
            if (course != null)
            {
                _context.Courses.Remove(course);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        private bool CourseExists(int id)
        {
            return _context.Courses.Any(e => e.Id == id);
        }
    }
}