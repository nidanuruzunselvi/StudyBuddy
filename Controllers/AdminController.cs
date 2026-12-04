using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyBuddy.Data;
using StudyBuddy.Models;

namespace StudyBuddy.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        // YÖNETİM PANELİ VE EĞİTMEN BAŞVURULARI (GET)
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            ViewBag.PendingCount = await _context.Users
                .CountAsync(u => u.Role == "Instructor" && u.ApprovalStatus == "Pending");

            ViewBag.ApprovedInstructorsCount = await _context.Users
                .CountAsync(u => u.Role == "Instructor" && u.ApprovalStatus == "Approved");

            ViewBag.ActiveCoursesCount = await _context.Courses
                .CountAsync(c => c.IsActive);

            ViewBag.TotalAppointmentsCount = await _context.Appointments
                .CountAsync();

            var pendingInstructors = await _context.Users
                .Include(u => u.InstructorProfile)
                .Where(u => u.Role == "Instructor" && u.ApprovalStatus == "Pending")
                .OrderByDescending(u => u.CreatedAt)
                .ToListAsync();

            return View(pendingInstructors);
        }

        // EĞİTMEN BAŞVURUSUNU ONAYLA (POST)
        [HttpPost]
        public async Task<IActionResult> ApproveInstructor(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null || user.Role != "Instructor")
            {
                return NotFound();
            }

            user.ApprovalStatus = "Approved";
            user.RejectionReason = null;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"{user.FullName} adlı eğitmenin başvurusu onaylandı.";
            return RedirectToAction(nameof(Index));
        }

        // EĞİTMEN BAŞVURUSUNU REDDET (POST)
        [HttpPost]
        public async Task<IActionResult> RejectInstructor(int id, string? rejectionReason)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null || user.Role != "Instructor")
            {
                return NotFound();
            }

            user.ApprovalStatus = "Rejected";
            user.RejectionReason = string.IsNullOrWhiteSpace(rejectionReason)
                ? "Öğrenci belgesi veya üniversite bilgileri doğrulanamadı."
                : rejectionReason;

            await _context.SaveChangesAsync();

            TempData["Success"] = $"{user.FullName} adlı eğitmenin başvurusu reddedildi.";
            return RedirectToAction(nameof(Index));
        }

        // BRANŞ VE BULUŞMA MEKAN TİPLERİ YÖNETİMİ (GET)
        [HttpGet]
        public async Task<IActionResult> ManageCategories()
        {
            ViewBag.Subjects = await _context.Subjects.OrderBy(s => s.Name).ToListAsync();
            ViewBag.MeetingPlaceTypes = await _context.MeetingPlaceTypes.OrderBy(m => m.Name).ToListAsync();
            return View();
        }

        // YENİ BRANŞ EKLE (POST)
        [HttpPost]
        public async Task<IActionResult> AddSubject(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["Error"] = "Branş adı boş bırakılamaz.";
                return RedirectToAction(nameof(ManageCategories));
            }

            var trimmedName = name.Trim();
            if (await _context.Subjects.AnyAsync(s => s.Name.ToLower() == trimmedName.ToLower()))
            {
                TempData["Error"] = "Bu branş zaten sistemde kayıtlı.";
                return RedirectToAction(nameof(ManageCategories));
            }

            _context.Subjects.Add(new Subject { Name = trimmedName });
            await _context.SaveChangesAsync();

            TempData["Success"] = $"'{trimmedName}' branşı eklendi.";
            return RedirectToAction(nameof(ManageCategories));
        }

        // BRANŞ SİL (POST)
        [HttpPost]
        public async Task<IActionResult> DeleteSubject(int id)
        {
            var subject = await _context.Subjects.FindAsync(id);
            if (subject == null) return NotFound();

            bool hasCourses = await _context.Courses.AnyAsync(c => c.SubjectId == id);
            if (hasCourses)
            {
                TempData["Error"] = "Bu branşa ait aktif veya kayıtlı ders ilanları bulunduğu için silinemez.";
                return RedirectToAction(nameof(ManageCategories));
            }

            _context.Subjects.Remove(subject);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Branş silindi.";
            return RedirectToAction(nameof(ManageCategories));
        }

        // YENİ MEKAN TİPİ EKLE (POST)
        [HttpPost]
        public async Task<IActionResult> AddMeetingPlaceType(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["Error"] = "Mekan tipi adı boş bırakılamaz.";
                return RedirectToAction(nameof(ManageCategories));
            }

            var trimmedName = name.Trim();
            if (await _context.MeetingPlaceTypes.AnyAsync(m => m.Name.ToLower() == trimmedName.ToLower()))
            {
                TempData["Error"] = "Bu mekan tipi zaten kayıtlı.";
                return RedirectToAction(nameof(ManageCategories));
            }

            _context.MeetingPlaceTypes.Add(new MeetingPlaceType { Name = trimmedName });
            await _context.SaveChangesAsync();

            TempData["Success"] = $"'{trimmedName}' mekan tipi eklendi.";
            return RedirectToAction(nameof(ManageCategories));
        }

        // MEKAN TİPİ SİL (POST)
        [HttpPost]
        public async Task<IActionResult> DeleteMeetingPlaceType(int id)
        {
            var placeType = await _context.MeetingPlaceTypes.FindAsync(id);
            if (placeType == null) return NotFound();

            bool isUsed = await _context.Appointments.AnyAsync(a => a.MeetingPlaceTypeId == id);
            if (isUsed)
            {
                TempData["Error"] = "Bu mekan tipi mevcut randevularda kullanıldığı için silinemez.";
                return RedirectToAction(nameof(ManageCategories));
            }

            _context.MeetingPlaceTypes.Remove(placeType);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Mekan tipi silindi.";
            return RedirectToAction(nameof(ManageCategories));
        }

        // DEĞERLENDİRME YORUMLARI DENETİMİ (GET)
        [HttpGet]
        public async Task<IActionResult> ModerateReviews()
        {
            var reviews = await _context.Reviews
                .Include(r => r.Student)
                .Include(r => r.InstructorProfile)
                    .ThenInclude(p => p!.User)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            return View(reviews);
        }

        // KURAL DIŞI YORUMU KALDIR VE ORTALAMAYI GÜNCELLE (POST)
        [HttpPost]
        public async Task<IActionResult> DeleteReview(int id)
        {
            var review = await _context.Reviews.FindAsync(id);
            if (review == null) return NotFound();

            int instructorProfileId = review.InstructorProfileId;

            _context.Reviews.Remove(review);
            await _context.SaveChangesAsync();

            // Eğitmenin ortalama puanını kalan yorumlara göre yeniden hesapla
            var profile = await _context.InstructorProfiles.FindAsync(instructorProfileId);
            if (profile != null)
            {
                var remainingRatings = await _context.Reviews
                    .Where(r => r.InstructorProfileId == instructorProfileId)
                    .Select(r => r.Rating)
                    .ToListAsync();

                profile.AverageRating = remainingRatings.Any() ? Math.Round(remainingRatings.Average(), 1) : 0;
                await _context.SaveChangesAsync();
            }

            TempData["Success"] = "Değerlendirme yayından kaldırıldı ve eğitmen puanı güncellendi.";
            return RedirectToAction(nameof(ModerateReviews));
        }
    }
}