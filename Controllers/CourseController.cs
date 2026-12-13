using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudyBuddy.Data;
using StudyBuddy.Models;

namespace StudyBuddy.Controllers
{
    // Handles course listings, filtering, and instructor profile management
    public class CourseController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CourseController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Gets the profile of the currently logged-in instructor
        private async Task<InstructorProfile?> GetCurrentInstructorProfileAsync()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdStr, out int userId))
                return null;

            return await _context.InstructorProfiles
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.UserId == userId);
        }

        // Lists active courses from approved instructors with search and filter options
        public async Task<IActionResult> Index(int? subjectId, string? educationLevel, string? deliveryFormat, string? city, string? search)
        {
            var query = _context.Courses
                .Include(c => c.Subject)
                .Include(c => c.InstructorProfile)
                    .ThenInclude(p => p!.User)
                .Where(c => c.IsActive && c.InstructorProfile!.User!.ApprovalStatus == "Approved")
                .AsQueryable();

            // Apply selected filters
            if (subjectId.HasValue)
                query = query.Where(c => c.SubjectId == subjectId.Value);

            if (!string.IsNullOrWhiteSpace(educationLevel))
                query = query.Where(c => c.EducationLevel == educationLevel);

            if (!string.IsNullOrWhiteSpace(deliveryFormat))
                query = query.Where(c => c.DeliveryFormat == deliveryFormat || c.DeliveryFormat == "Both");

            // Send subjects and selected filter values to the view
            ViewBag.Subjects = new SelectList(await _context.Subjects.OrderBy(s => s.Name).ToListAsync(), "Id", "Name", subjectId);
            ViewBag.SelectedEducationLevel = educationLevel;
            ViewBag.SelectedDeliveryFormat = deliveryFormat;
            ViewBag.SelectedCity = city;
            ViewBag.Search = search;

            // Sort courses by highest instructor rating
            var courses = await query
                .OrderByDescending(c => c.InstructorProfile!.AverageRating)
                .ToListAsync();

            var trCulture = new CultureInfo("tr-TR");

            if (!string.IsNullOrWhiteSpace(city))
            {
                var cityTerm = city.Trim().ToLower(trCulture);
                courses = courses
                    .Where(c => (c.InstructorProfile?.User?.City ?? "").ToLower(trCulture).Contains(cityTerm))
                    .ToList();
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower(trCulture);
                courses = courses
                    .Where(c => (c.Title ?? "").ToLower(trCulture).Contains(term) ||
                                (c.Description ?? "").ToLower(trCulture).Contains(term) ||
                                (c.InstructorProfile?.User?.FullName ?? "").ToLower(trCulture).Contains(term) ||
                                (c.InstructorProfile?.University ?? "").ToLower(trCulture).Contains(term))
                    .ToList();
            }

            return View(courses);
        }

        // Shows course details, available schedules, and student reviews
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

            // Get upcoming and unbooked schedule slots
            ViewBag.AvailableSchedules = course.InstructorProfile?.Schedules
                .Where(s => !s.IsBooked
                    && s.AvailableDate.Date >= DateTime.Today
                    && (course.DeliveryFormat == "Both"
                        || s.Format == "Both"
                        || s.Format == course.DeliveryFormat))
                .OrderBy(s => s.AvailableDate)
                .ThenBy(s => s.StartTime)
                .ToList() ?? new List<Schedule>();

            // Check if the logged-in student favorited this instructor
            bool isFavorited = false;
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(userIdStr, out int userId) && User.IsInRole("Student"))
            {
                isFavorited = await _context.Favorites
                    .AnyAsync(f => f.StudentId == userId && f.InstructorProfileId == course.InstructorProfileId);
            }
            ViewBag.IsFavorited = isFavorited;

            var courseAppointmentsWithReviews = await _context.Appointments
                .Where(a => a.CourseId == id && a.Review != null)
                .Include(a => a.Review!)
                    .ThenInclude(r => r.Student)
                .ToListAsync();

            ViewBag.CourseReviews = courseAppointmentsWithReviews
                .Select(a => a.Review!)
                .OrderByDescending(r => r.Id)
                .ToList();

            return View(course);
        }

        // Opens the instructor profile edit page
        [Authorize(Roles = "Instructor")]
        public async Task<IActionResult> EditProfile()
        {
            var profile = await GetCurrentInstructorProfileAsync();
            if (profile == null)
                return View(new InstructorProfile());

            return View(profile);
        }

        // Creates a new instructor profile or updates the existing one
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
            TempData["Success"] = "Your instructor profile has been updated.";
            return RedirectToAction(nameof(EditProfile));
        }

        // Lists all courses created by the logged-in instructor
        [Authorize(Roles = "Instructor")]
        public async Task<IActionResult> MyCourses()
        {
            var profile = await GetCurrentInstructorProfileAsync();
            if (profile == null)
            {
                TempData["Error"] = "First, you need to fill out your instructor profile.";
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

        // Shows the create course form (only for approved instructors)
        [Authorize(Roles = "Instructor")]
        public async Task<IActionResult> Create()
        {
            var profile = await GetCurrentInstructorProfileAsync();
            if (profile == null)
            {
                TempData["Error"] = "You must create your profile before you can open a class.";
                return RedirectToAction(nameof(EditProfile));
            }

            if (profile.User?.ApprovalStatus != "Approved")
            {
                TempData["Error"] = "To be able to post a course, your account must be approved by an administrator.";
                return RedirectToAction(nameof(MyCourses));
            }

            ViewBag.Subjects = new SelectList(await _context.Subjects.OrderBy(s => s.Name).ToListAsync(), "Id", "Name");
            return View();
        }

        // Validates and saves a new course to the database
        [HttpPost]
        [Authorize(Roles = "Instructor")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Course course)
        {
            var profile = await GetCurrentInstructorProfileAsync();
            if (profile == null || profile.User?.ApprovalStatus != "Approved")
            {
                TempData["Error"] = "You cannot create a listing because your account has not yet been approved.";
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

            TempData["Success"] = "The course announcement has been published.";
            return RedirectToAction(nameof(MyCourses));
        }

        // Opens the edit page for a course owned by the instructor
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

        // Updates the course information in the database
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

            TempData["Success"] = "The course announcement has been updated.";
            return RedirectToAction(nameof(MyCourses));
        }

        // Switches the course status between active and inactive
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

            TempData["Success"] = course.IsActive ? "The listing has been republished." : "The listing has been set to inactive.";
            return RedirectToAction(nameof(MyCourses));
        }
    }
}