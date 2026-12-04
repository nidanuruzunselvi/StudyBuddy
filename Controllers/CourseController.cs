using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudyBuddy.Data;
using StudyBuddy.Models;

namespace StudyBuddy.Controllers
{
    public class CourseController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CourseController(ApplicationDbContext context)
        {
            _context = context;
        }

        private async Task<InstructorProfile?> GetCurrentInstructorProfileAsync()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdStr, out int userId))
                return null;

            return await _context.InstructorProfiles
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.UserId == userId);
        }

        public async Task<IActionResult> Index(int? subjectId, string? educationLevel, string? deliveryFormat, string? city, string? search)
        {
            var query = _context.Courses
                .Include(c => c.Subject)
                .Include(c => c.InstructorProfile)
                    .ThenInclude(p => p!.User)
                .Where(c => c.IsActive && c.InstructorProfile!.User!.ApprovalStatus == "Approved")
                .AsQueryable();

            if (subjectId.HasValue)
                query = query.Where(c => c.SubjectId == subjectId.Value);

            if (!string.IsNullOrWhiteSpace(educationLevel))
                query = query.Where(c => c.EducationLevel == educationLevel);

            if (!string.IsNullOrWhiteSpace(deliveryFormat))
                query = query.Where(c => c.DeliveryFormat == deliveryFormat || c.DeliveryFormat == "Her İkisi");

            if (!string.IsNullOrWhiteSpace(city))
                query = query.Where(c => c.InstructorProfile!.User!.City != null &&
                                         c.InstructorProfile.User.City.ToLower().Contains(city.Trim().ToLower()));

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(c => c.Title.ToLower().Contains(term) ||
                                         c.Description.ToLower().Contains(term) ||
                                         c.InstructorProfile!.User!.FullName.ToLower().Contains(term));
            }

            ViewBag.Subjects = new SelectList(await _context.Subjects.OrderBy(s => s.Name).ToListAsync(), "Id", "Name", subjectId);
            ViewBag.SelectedEducationLevel = educationLevel;
            ViewBag.SelectedDeliveryFormat = deliveryFormat;
            ViewBag.SelectedCity = city;
            ViewBag.Search = search;

            var courses = await query
                .OrderByDescending(c => c.InstructorProfile!.AverageRating)
                .ToListAsync();

            return View(courses);
        }

        public async Task<IActionResult> Details(int id)
        {
            var course = await _context.Courses
                .Include(c => c.Subject)
                .Include(c => c.InstructorProfile)
                    .ThenInclude(p => p!.User)
                .Include(c => c.InstructorProfile)
                    .ThenInclude(p => p!.Schedules)
                .Include(c => c.InstructorProfile)
                    .ThenInclude(p => p!.Reviews)
                        .ThenInclude(r => r.Student)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (course == null)
                return NotFound();

            ViewBag.AvailableSchedules = course.InstructorProfile?.Schedules
                .Where(s => !s.IsBooked && s.AvailableDate.Date >= DateTime.Today)
                .OrderBy(s => s.AvailableDate)
                .ThenBy(s => s.StartTime)
                .ToList() ?? new List<Schedule>();

            bool isFavorited = false;
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(userIdStr, out int userId) && User.IsInRole("Student"))
            {
                isFavorited = await _context.Favorites
                    .AnyAsync(f => f.StudentId == userId && f.InstructorProfileId == course.InstructorProfileId);
            }
            ViewBag.IsFavorited = isFavorited;

            return View(course);
        }

        [Authorize(Roles = "Instructor")]
        public async Task<IActionResult> EditProfile()
        {
            var profile = await GetCurrentInstructorProfileAsync();
            if (profile == null)
                return View(new InstructorProfile());

            return View(profile);
        }

        [HttpPost]
        [Authorize(Roles = "Instructor")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(InstructorProfile model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdStr, out int userId))
                return Unauthorized();

            var existing = await _context.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId);

            if (existing == null)
            {
                model.UserId = userId;
                _context.InstructorProfiles.Add(model);
            }
            else
            {
                existing.University = model.University;
                existing.Department = model.Department;
                existing.ClassYear = model.ClassYear;
                existing.Bio = model.Bio;
                existing.StrongSubjects = model.StrongSubjects;
                existing.TeachingFormat = model.TeachingFormat;
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Eğitmen profilin güncellendi.";
            return RedirectToAction(nameof(EditProfile));
        }

        [Authorize(Roles = "Instructor")]
        public async Task<IActionResult> MyCourses()
        {
            var profile = await GetCurrentInstructorProfileAsync();
            if (profile == null)
            {
                TempData["Error"] = "Önce eğitmen profilini doldurman gerekiyor.";
                return RedirectToAction(nameof(EditProfile));
            }

            ViewBag.IsApproved = profile.User?.ApprovalStatus == "Approved";

            var courses = await _context.Courses
                .Include(c => c.Subject)
                .Where(c => c.InstructorProfileId == profile.Id)
                .OrderByDescending(c => c.Id)
                .ToListAsync();

            return View(courses);
        }

        [Authorize(Roles = "Instructor")]
        public async Task<IActionResult> Create()
        {
            var profile = await GetCurrentInstructorProfileAsync();
            if (profile == null)
            {
                TempData["Error"] = "Ders açmadan önce profilini oluşturmalısın.";
                return RedirectToAction(nameof(EditProfile));
            }

            if (profile.User?.ApprovalStatus != "Approved")
            {
                TempData["Error"] = "Ders ilanı açabilmek için hesabının admin tarafından onaylanması gerekiyor.";
                return RedirectToAction(nameof(MyCourses));
            }

            ViewBag.Subjects = new SelectList(await _context.Subjects.OrderBy(s => s.Name).ToListAsync(), "Id", "Name");
            return View();
        }

        [HttpPost]
        [Authorize(Roles = "Instructor")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Course course)
        {
            var profile = await GetCurrentInstructorProfileAsync();
            if (profile == null || profile.User?.ApprovalStatus != "Approved")
            {
                TempData["Error"] = "Hesabın henüz onaylanmadığı için ilan oluşturamazsın.";
                return RedirectToAction(nameof(MyCourses));
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Subjects = new SelectList(await _context.Subjects.OrderBy(s => s.Name).ToListAsync(), "Id", "Name", course.SubjectId);
                return View(course);
            }

            course.InstructorProfileId = profile.Id;
            course.IsActive = true;

            _context.Courses.Add(course);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Ders ilanın yayınlandı.";
            return RedirectToAction(nameof(MyCourses));
        }

        [Authorize(Roles = "Instructor")]
        public async Task<IActionResult> Edit(int id)
        {
            var profile = await GetCurrentInstructorProfileAsync();
            if (profile == null)
                return Unauthorized();

            var course = await _context.Courses
                .FirstOrDefaultAsync(c => c.Id == id && c.InstructorProfileId == profile.Id);

            if (course == null)
                return NotFound();

            ViewBag.Subjects = new SelectList(await _context.Subjects.OrderBy(s => s.Name).ToListAsync(), "Id", "Name", course.SubjectId);
            return View(course);
        }

        [HttpPost]
        [Authorize(Roles = "Instructor")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Course model)
        {
            var profile = await GetCurrentInstructorProfileAsync();
            if (profile == null)
                return Unauthorized();

            var course = await _context.Courses
                .FirstOrDefaultAsync(c => c.Id == id && c.InstructorProfileId == profile.Id);

            if (course == null)
                return NotFound();

            if (!ModelState.IsValid)
            {
                ViewBag.Subjects = new SelectList(await _context.Subjects.OrderBy(s => s.Name).ToListAsync(), "Id", "Name", model.SubjectId);
                return View(model);
            }

            course.SubjectId = model.SubjectId;
            course.Title = model.Title;
            course.Description = model.Description;
            course.EducationLevel = model.EducationLevel;
            course.DeliveryFormat = model.DeliveryFormat;
            course.HourlyRate = model.HourlyRate;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Ders ilanı güncellendi.";
            return RedirectToAction(nameof(MyCourses));
        }

        [HttpPost]
        [Authorize(Roles = "Instructor")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(int id)
        {
            var profile = await GetCurrentInstructorProfileAsync();
            if (profile == null)
                return Unauthorized();

            var course = await _context.Courses
                .FirstOrDefaultAsync(c => c.Id == id && c.InstructorProfileId == profile.Id);

            if (course == null)
                return NotFound();

            course.IsActive = !course.IsActive;
            await _context.SaveChangesAsync();

            TempData["Success"] = course.IsActive ? "İlan tekrar yayına alındı." : "İlan pasife alındı.";
            return RedirectToAction(nameof(MyCourses));
        }
    }
}