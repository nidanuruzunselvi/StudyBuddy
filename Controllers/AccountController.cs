using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyBuddy.Data;
using StudyBuddy.Models;

namespace StudyBuddy.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        public AccountController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(
            AppUser model,
            string? University,
            string? Department,
            string? ClassYear,
            string? Bio,
            string? StrongSubjects,
            string? TeachingFormat,
            IFormFile? StudentDocument)
        {
            // E-posta daha önce alınmış mı kontrolü
            if (await _context.Users.AnyAsync(u => u.Email == model.Email))
            {
                ViewBag.Error = "Bu e-posta adresi ile zaten bir kayıt mevcut.";
                return View(model);
            }

            // Eğitmen (Instructor) seçildiyse özel doğrulamalar
            if (model.Role == "Instructor")
            {
                if (!model.Email.EndsWith(".edu.tr", StringComparison.OrdinalIgnoreCase))
                {
                    ViewBag.Error = "Üniversiteli eğitmen başvuruları için .edu.tr uzantılı üniversite e-postası zorunludur.";
                    return View(model);
                }

                if (string.IsNullOrWhiteSpace(University) || string.IsNullOrWhiteSpace(Department) || string.IsNullOrWhiteSpace(ClassYear))
                {
                    ViewBag.Error = "Eğitmen başvurusu için üniversite, bölüm ve sınıf bilgileri zorunludur.";
                    return View(model);
                }

                if (StudentDocument == null || StudentDocument.Length == 0)
                {
                    ViewBag.Error = "e-Devlet üzerinden alınan barkodlu öğrenci belgesi yüklenmelidir.";
                    return View(model);
                }

                // Eğitmenler Admin onaylayana kadar Pending kalır
                model.ApprovalStatus = "Pending";
                model.GradeLevel = null;

                _context.Users.Add(model);
                await _context.SaveChangesAsync();

                // Belgeyi wwwroot/uploads altına benzersiz isimle kaydet
                var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads");
                Directory.CreateDirectory(uploadsFolder);

                var uniqueFileName = $"{Guid.NewGuid()}_{Path.GetFileName(StudentDocument.FileName)}";
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await StudentDocument.CopyToAsync(stream);
                }

                var profile = new InstructorProfile
                {
                    UserId = model.Id,
                    University = University,
                    Department = Department,
                    ClassYear = ClassYear,
                    Bio = Bio,
                    StrongSubjects = StrongSubjects,
                    TeachingFormat = string.IsNullOrWhiteSpace(TeachingFormat) ? "Her İkisi" : TeachingFormat,
                    StudentDocumentPath = "/uploads/" + uniqueFileName,
                    IsEmailVerified = true
                };

                _context.InstructorProfiles.Add(profile);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Eğitmen başvurunuz alındı. e-Devlet öğrenci belgeniz Admin tarafından onaylandıktan sonra giriş yapabilirsiniz.";
                return RedirectToAction("Login");
            }
            else
            {
                // Öğrenci (Student) kaydı doğrudan onaylanır
                model.Role = "Student";
                model.ApprovalStatus = "Approved";

                if (string.IsNullOrWhiteSpace(model.GradeLevel))
                {
                    ViewBag.Error = "Öğrenci kaydı için Ortaokul veya Lise seçimi zorunludur.";
                    return View(model);
                }

                _context.Users.Add(model);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Öğrenci kaydınız tamamlandı. Şimdi giriş yapabilirsiniz.";
                return RedirectToAction("Login");
            }
        }

        // GİRİŞ EKRANI (GET)
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        // GİRİŞ İŞLEMİ (POST)
        [HttpPost]
        public async Task<IActionResult> Login(string email, string password)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == email && u.Password == password);

            if (user == null)
            {
                ViewBag.Error = "E-posta adresi veya şifre hatalı.";
                return View();
            }

            if (user.ApprovalStatus == "Pending")
            {
                ViewBag.Error = "Hesabınız henüz Admin onayında. Öğrenci belgeniz incelendikten sonra giriş yapabilirsiniz.";
                return View();
            }

            if (user.ApprovalStatus == "Rejected")
            {
                ViewBag.Error = $"Başvurunuz reddedildi. Gerekçe: {user.RejectionReason ?? "Belirtilmedi"}";
                return View();
            }

            // Oturum çerezi (Cookie) bilgilerini oluştur
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

            if (user.Role == "Admin")
            {
                return RedirectToAction("Index", "Admin");
            }

            return RedirectToAction("Index", "Home");
        }

        // ÇIKIŞ İŞLEMİ (POST)
        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        // YETKİSİZ ERİŞİM SAYFASI
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}