using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using kiemtragk.Models;

namespace kiemtragk.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        // Inject bộ quản lý User và Đăng nhập của Identity vào để sử dụng
        public AccountController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        // 1. Hiển thị Form Đăng ký (GET: /Account/Register)
        public IActionResult Register()
        {
            if (_signInManager.IsSignedIn(User))
            {
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        // 2. Xử lý dữ liệu khi nhấn nút "Hoàn tất đăng ký" (POST: /Account/Register)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Khởi tạo User mới và gán họ tên từ Form để không bị lỗi NULL SQL
                var user = new ApplicationUser
                {
                    UserName = model.Email,
                    Email = model.Email,
                    FullName = model.FullName
                };

                // Thực hiện tạo tài khoản kèm mật khẩu băm bảo mật
                var result = await _userManager.CreateAsync(user, model.Password);

                if (result.Succeeded)
                {
                    // Mặc định gán quyền Student cho sinh viên tự đăng ký
                    await _userManager.AddToRoleAsync(user, "Student");

                    // Đăng ký thành công xong thì tự động đăng nhập luôn
                    await _signInManager.SignInAsync(user, isPersistent: false);
                    return RedirectToAction("Index", "Home");
                }

                // Nếu mật khẩu yếu hoặc trùng Email, Identity sẽ báo lỗi tại đây
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            // Nếu có lỗi nhập liệu, trả lại Form kèm các thông báo lỗi đỏ
            return View(model);
        }
    }
}