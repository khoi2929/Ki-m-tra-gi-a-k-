using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using kiemtragk.Models;

namespace kiemtragk.Controllers
{
    [Authorize(Roles = "Student")] // Chỉ cho phép tài khoản có vai trò Student truy cập phân hệ này
    public class EnrollmentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public EnrollmentController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // 1. Hiển thị danh sách các học phần MÀ SINH VIÊN HIỆN TẠI ĐÃ ĐĂNG KÝ
        // URL: /Enrollment hoặc /Enrollment/Index
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            var enrolledCourses = await _context.Enrollments
                .Include(e => e.Course)
                .ThenInclude(c => c.Category)
                .Where(e => e.UserId == userId)
                .OrderByDescending(e => e.EnrollDate)
                .ToListAsync();

            return View(enrolledCourses);
        }

        // 2. Xử lý ĐĂNG KÝ HỌC PHẦN (Chấp nhận cả GET để Identity Redirect sau Login không bị lỗi 405)
        public async Task<IActionResult> Register(int courseId)
        {
            var userId = _userManager.GetUserId(User);

            // Kiểm tra xem học phần này có tồn tại trong hệ thống không
            var course = await _context.Courses.FindAsync(courseId);
            if (course == null)
            {
                TempData["ErrorMessage"] = "Học phần không tồn tại!";
                return RedirectToAction("Index", "Home");
            }

            // Kiểm tra xem sinh viên đã đăng ký học phần này trước đó chưa
            bool isAlreadyEnrolled = await _context.Enrollments
                .AnyAsync(e => e.UserId == userId && e.CourseId == courseId);

            if (isAlreadyEnrolled)
            {
                TempData["WarningMessage"] = $"Bạn đã đăng ký học phần '{course.Name}' này rồi!";
                return RedirectToAction("Index", "Home");
            }

            // Tiến hành lưu đăng ký mới
            var enrollment = new Enrollment
            {
                UserId = userId,
                CourseId = courseId,
                EnrollDate = DateTime.Now
            };

            _context.Enrollments.Add(enrollment);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Đăng ký thành công học phần: {course.Name}!";

            // Chuyển về trang danh sách môn đã chọn để xem sản phẩm
            return RedirectToAction(nameof(Index));
        }

        // 3. Xử lý HỦY ĐĂNG KÝ HỌC PHẦN (Rút môn)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var userId = _userManager.GetUserId(User);

            // Tìm bản ghi Đăng ký thuộc về chính sinh viên này
            var enrollment = await _context.Enrollments
                .Include(e => e.Course)
                .FirstOrDefaultAsync(e => e.Id == id && e.UserId == userId);

            if (enrollment != null)
            {
                _context.Enrollments.Remove(enrollment);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Đã hủy đăng ký học phần '{enrollment.Course.Name}' thành công.";
            }
            else
            {
                TempData["ErrorMessage"] = "Không tìm thấy thông tin đăng ký học phần hợp lệ để hủy.";
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> MyCourses()
        {
            var userId = _userManager.GetUserId(User); // Lấy ID user hiện tại
            var myCourses = await _context.Enrollments
                .Where(e => e.UserId == userId)
                .Include(e => e.Course) // Lấy thông tin học phần liên kết
                .ToListAsync();
            return View(myCourses);
        }
    }

}