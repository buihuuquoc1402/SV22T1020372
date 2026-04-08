using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020372.BusinessLayers;
using SV22T1020372.Models.HR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Mail;
using System.Security.Claims;
using System.Threading.Tasks;

namespace SV22T1020372.Admin.Controllers
{
    [Authorize]   // toàn bộ Admin phải đăng nhập
    public class AccountController : Controller
    {
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string UserName, string Password)
        {
            ViewBag.Username = UserName;

            UserName = UserName?.Trim().ToLowerInvariant() ?? "";
            Password = Password?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(UserName) || string.IsNullOrWhiteSpace(Password))
            {
                ModelState.AddModelError("", "Vui lòng nhập đầy đủ thông tin!");
                return View();
            }

            var userAccount = await UserAccountDataService.AuthorizeAsync(UserName, Password);
            if (userAccount == null)
            {
                ModelState.AddModelError("", "Sai tài khoản hoặc mật khẩu!");
                return View();
            }

            // Chỉ nhân viên (có RoleNames) mới được vào Admin
            if (string.IsNullOrWhiteSpace(userAccount.RoleNames))
            {
                ModelState.AddModelError("", "Tài khoản này không có quyền truy cập Admin!");
                return View();
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name,  userAccount.UserName    ?? UserName),
                new Claim(ClaimTypes.Email, userAccount.Email       ?? ""),
                new Claim("FullName",       userAccount.DisplayName ?? ""),
                new Claim("Photo",          userAccount.Photo       ?? "nophoto.png"),
                // UserId = EmployeeID (SQL: EmployeeID AS UserId trong EmployeeAccountRepository)
                new Claim("UserId",         userAccount.UserId      ?? "0"),
            };

            // RoleNames trong DB có thể dạng "employee,admin" hoặc "employee;admin"
            var roles = (userAccount.RoleNames ?? "")
                .Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            foreach (var role in roles)
            {
                if (!string.IsNullOrWhiteSpace(role))
                {
                    claims.Add(new Claim(ClaimTypes.Role, role.ToLowerInvariant()));
                }
            }

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));

            return RedirectToAction("Index", "Home");
        }

        // ==================== QUÊN MẬT KHẨU ====================

        [AllowAnonymous]
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(string email, string newPassword, string confirmPassword)
        {
            email = email?.Trim().ToLowerInvariant() ?? "";
            newPassword = newPassword?.Trim() ?? "";
            confirmPassword = confirmPassword?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(email))
                ModelState.AddModelError("Email", "Vui lòng nhập email.");
            else
            {
                try { _ = new MailAddress(email); }
                catch { ModelState.AddModelError("Email", "Email không hợp lệ."); }
            }

            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
                ModelState.AddModelError("NewPassword", "Mật khẩu mới phải có ít nhất 6 ký tự.");
            if (newPassword != confirmPassword)
                ModelState.AddModelError("ConfirmPassword", "Xác nhận mật khẩu không khớp.");

            if (!ModelState.IsValid)
                return View();

            bool changed;
            try
            {
                changed = await UserAccountDataService.ChangePasswordAsync(email, newPassword);
            }
            catch
            {
                ModelState.AddModelError("", "Không thể đặt lại mật khẩu do lỗi hệ thống.");
                return View();
            }

            if (!changed)
            {
                ModelState.AddModelError("Email", "Email không tồn tại hoặc tài khoản không khả dụng.");
                return View();
            }

            TempData["SuccessMessage"] = "Đặt lại mật khẩu thành công. Bạn có thể đăng nhập ngay.";
            return RedirectToAction("Login");
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult ChangePassword() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(
            string oldPassword, string newPassword, string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(oldPassword) ||
                string.IsNullOrWhiteSpace(newPassword) ||
                string.IsNullOrWhiteSpace(confirmPassword))
            {
                ModelState.AddModelError("", "Vui lòng nhập đầy đủ thông tin!");
                return View();
            }

            if (newPassword != confirmPassword)
            {
                ModelState.AddModelError("", "Xác nhận mật khẩu không khớp!");
                return View();
            }

            var username = User.Identity?.Name ?? "";
            var check = await UserAccountDataService.AuthorizeAsync(username, oldPassword);
            if (check == null)
            {
                ModelState.AddModelError("", "Mật khẩu cũ không đúng!");
                return View();
            }

            bool ok = await UserAccountDataService.ChangePasswordAsync(username, newPassword);
            if (!ok)
            {
                ModelState.AddModelError("", "Đổi mật khẩu thất bại!");
                return View();
            }

            return RedirectToAction("Logout");
        }
    }
}
