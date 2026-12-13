using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyBuddy.Data;
using StudyBuddy.Models;

namespace StudyBuddy.Controllers
{
    //only students can write reviews and manage favorite instructors.
    [Authorize(Roles = "Student")]
    public class ReviewController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ReviewController(ApplicationDbContext context)
        {
            _context = context;
        }

        //Get current student id from login cookie.
        private int GetCurrentUserId()
        {
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(idClaim, out var userId) ? userId : 0;
        }

        // open review form for a finished lesson
        [HttpGet]
        public async Task<IActionResult> Create(int appointmentId)
        {
            var studentId = GetCurrentUserId();
            var appointment = await _context.Appointments
                .Include(a => a.Course).ThenInclude(c => c!.InstructorProfile).ThenInclude(p => p!.User)
                .Include(a => a.Review)
                .FirstOrDefaultAsync(a => a.Id == appointmentId && a.StudentId == studentId);

            if (appointment == null)
                return NotFound();

            //student can review only completed lessons with no review yet
            if (appointment.Status != "Completed" || appointment.Review != null)
            {
                TempData["Error"] = "You can only review completed lessons that have not been reviewed yet.";
                return RedirectToAction("MyAppointments", "Appointment");
            }

            ViewBag.Appointment = appointment;
            ViewBag.AvailableTags = new[] { "Patient", "Exam Focused", "On Time", "Clear Explanation", "Shares Resources" };

            return View(new Review
            {
                AppointmentId = appointment.Id,
                InstructorProfileId = appointment.Course!.InstructorProfileId
            });
        }

        //Save review and update instructor average rating
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Review review, string[]? selectedTags)
        {
            var studentId = GetCurrentUserId();
            var appointment = await _context.Appointments
                .Include(a => a.Course).ThenInclude(c => c!.InstructorProfile)
                .Include(a => a.Review)
                .FirstOrDefaultAsync(a => a.Id == review.AppointmentId && a.StudentId == studentId);

            if (appointment == null)
                return NotFound();

            if (appointment.Status != "Completed" || appointment.Review != null)
                return RedirectToAction("MyAppointments", "Appointment");

            if (!ModelState.IsValid)
            {
                ViewBag.Appointment = appointment;
                ViewBag.AvailableTags = new[] { "Patient", "Exam Focused", "On Time", "Clear Explanation", "Shares Resources" };
                return View(review);
            }

            review.StudentId = studentId;
            review.InstructorProfileId = appointment.Course!.InstructorProfileId;
            review.SelectedTags = selectedTags != null && selectedTags.Length > 0
                ? string.Join(",", selectedTags)
                : null;
            review.CreatedAt = DateTime.Now;

            _context.Reviews.Add(review);
            await _context.SaveChangesAsync();

            //Recalculate instructor average rating after new review.
            var instructorProfile = await _context.InstructorProfiles.FindAsync(review.InstructorProfileId);
            if (instructorProfile != null)
            {
                var avgRating = await _context.Reviews
                    .Where(r => r.InstructorProfileId == instructorProfile.Id)
                    .AverageAsync(r => (double)r.Rating);

                instructorProfile.AverageRating = Math.Round(avgRating, 1);
                await _context.SaveChangesAsync();
            }

            TempData["Success"] = "Review saved and instructor rating updated.";
            return RedirectToAction("MyAppointments", "Appointment");
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var studentId = GetCurrentUserId();
            var review = await _context.Reviews
                .FirstOrDefaultAsync(r => r.Id == id && r.StudentId == studentId);

            if (review == null)
                return NotFound();

            var appointment = await _context.Appointments
                .Include(a => a.Course).ThenInclude(c => c!.InstructorProfile).ThenInclude(p => p!.User)
                .FirstOrDefaultAsync(a => a.Id == review.AppointmentId && a.StudentId == studentId);

            ViewBag.Appointment = appointment;
            ViewBag.AvailableTags = new[] { "Patient", "Exam Focused", "On Time", "Clear Explanation", "Shares Resources" };

            return View(review);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Review review, string[]? selectedTags)
        {
            var studentId = GetCurrentUserId();
            var existingReview = await _context.Reviews
                .FirstOrDefaultAsync(r => r.Id == review.Id && r.StudentId == studentId);

            if (existingReview == null)
                return NotFound();

            if (!ModelState.IsValid)
            {
                var appointment = await _context.Appointments
                    .Include(a => a.Course).ThenInclude(c => c!.InstructorProfile).ThenInclude(p => p!.User)
                    .FirstOrDefaultAsync(a => a.Id == existingReview.AppointmentId && a.StudentId == studentId);

                review.SelectedTags = selectedTags != null && selectedTags.Length > 0
                    ? string.Join(",", selectedTags)
                    : null;

                ViewBag.Appointment = appointment;
                ViewBag.AvailableTags = new[] { "Patient", "Exam Focused", "On Time", "Clear Explanation", "Shares Resources" };
                return View(review);
            }

            existingReview.Rating = review.Rating;
            existingReview.Comment = review.Comment;
            existingReview.SelectedTags = selectedTags != null && selectedTags.Length > 0
                ? string.Join(",", selectedTags)
                : null;

            await _context.SaveChangesAsync();

            var instructorProfile = await _context.InstructorProfiles.FindAsync(existingReview.InstructorProfileId);
            if (instructorProfile != null)
            {
                var avgRating = await _context.Reviews
                    .Where(r => r.InstructorProfileId == instructorProfile.Id)
                    .AverageAsync(r => (double)r.Rating);

                instructorProfile.AverageRating = Math.Round(avgRating, 1);
                await _context.SaveChangesAsync();
            }

            TempData["Success"] = "Review updated and instructor rating recalculated.";
            return RedirectToAction("MyAppointments", "Appointment");
        }

        //add or remove instructor from student's favorites
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleFavorite(int instructorProfileId, string? returnUrl)
        {
            var studentId = GetCurrentUserId();
            var existing = await _context.Favorites
                .FirstOrDefaultAsync(f => f.StudentId == studentId && f.InstructorProfileId == instructorProfileId);

            if (existing != null)
            {
                _context.Favorites.Remove(existing);
                TempData["Success"] = "Instructor removed from favorites.";
            }
            else
            {
                _context.Favorites.Add(new Favorite
                {
                    StudentId = studentId,
                    InstructorProfileId = instructorProfileId,
                    CreatedAt = DateTime.Now
                });
                TempData["Success"] = "Instructor added to favorites.";
            }

            await _context.SaveChangesAsync();

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction(nameof(MyFavorites));
        }

        // show favorite instructors for current student.
        public async Task<IActionResult> MyFavorites()
        {
            var studentId = GetCurrentUserId();
            var favorites = await _context.Favorites
                .Include(f => f.InstructorProfile).ThenInclude(p => p!.User)
                .Include(f => f.InstructorProfile).ThenInclude(p => p!.Courses).ThenInclude(c => c.Subject)
                .Where(f => f.StudentId == studentId)
                .OrderByDescending(f => f.CreatedAt)
                .ToListAsync();

            return View(favorites);
        }
    }
}