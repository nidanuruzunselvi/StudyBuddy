using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyBuddy.Data;
using StudyBuddy.Models;

namespace StudyBuddy.Controllers
{
    // Restricts access to this controller to users with the Admin role
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        // Initializes the controller with the application database context
        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Displays the admin dashboard and pending instructor applications (GET)
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            // Counts pending instructor applications
            ViewBag.PendingCount = await _context.Users
                .CountAsync(u => u.Role == "Instructor" && u.ApprovalStatus == "Pending");

            // Counts approved instructors
            ViewBag.ApprovedInstructorsCount = await _context.Users
                .CountAsync(u => u.Role == "Instructor" && u.ApprovalStatus == "Approved");

            // Counts currently active course listings
            ViewBag.ActiveCoursesCount = await _context.Courses
                .CountAsync(c => c.IsActive);

            // Counts total appointments in the system
            ViewBag.TotalAppointmentsCount = await _context.Appointments
                .CountAsync();

            // Retrieves pending instructor applications ordered by creation date
            var pendingInstructors = await _context.Users
                .Include(u => u.InstructorProfile)
                .Where(u => u.Role == "Instructor" && u.ApprovalStatus == "Pending")
                .OrderByDescending(u => u.CreatedAt)
                .ToListAsync();

            return View(pendingInstructors);
        }

        // Approves an instructor application (POST)
        [HttpPost]
        public async Task<IActionResult> ApproveInstructor(int id)
        {
            // Finds the user by ID and verifies the Instructor role
            var user = await _context.Users.FindAsync(id);
            if (user == null || user.Role != "Instructor")
            {
                return NotFound();
            }

            // Updates the approval status and clears any previous rejection reason
            user.ApprovalStatus = "Approved";
            user.RejectionReason = null;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"The application of instructor {user.FullName} has been approved.";
            return RedirectToAction(nameof(Index));
        }

        // Rejects an instructor application with an optional reason (POST)
        [HttpPost]
        public async Task<IActionResult> RejectInstructor(int id, string? rejectionReason)
        {
            // Finds the user by ID and verifies the Instructor role
            var user = await _context.Users.FindAsync(id);
            if (user == null || user.Role != "Instructor")
            {
                return NotFound();
            }

            // Sets the status to Rejected and assigns a default or custom rejection reason
            user.ApprovalStatus = "Rejected";
            user.RejectionReason = string.IsNullOrWhiteSpace(rejectionReason)
                ? "Student certificate or university information could not be verified."
                : rejectionReason;

            await _context.SaveChangesAsync();

            TempData["Success"] = $"The application of instructor {user.FullName} has been rejected.";
            return RedirectToAction(nameof(Index));
        }

        // Displays the management page for subjects and meeting place types (GET)
        [HttpGet]
        public async Task<IActionResult> ManageCategories()
        {
            // Loads all subjects and meeting place types sorted alphabetically
            ViewBag.Subjects = await _context.Subjects.OrderBy(s => s.Name).ToListAsync();
            ViewBag.MeetingPlaceTypes = await _context.MeetingPlaceTypes.OrderBy(m => m.Name).ToListAsync();
            return View();
        }

        // Adds a new subject category (POST)
        [HttpPost]
        public async Task<IActionResult> AddSubject(string name)
        {
            // Validates that the subject name is not empty
            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["Error"] = "Subject name cannot be empty.";
                return RedirectToAction(nameof(ManageCategories));
            }

            // Checks if a subject with the same name already exists
            var trimmedName = name.Trim();
            if (await _context.Subjects.AnyAsync(s => s.Name.ToLower() == trimmedName.ToLower()))
            {
                TempData["Error"] = "This subject is already registered in the system.";
                return RedirectToAction(nameof(ManageCategories));
            }

            // Saves the new subject to the database
            _context.Subjects.Add(new Subject { Name = trimmedName });
            await _context.SaveChangesAsync();
            TempData["Success"] = "Subject added successfully.";
            return RedirectToAction(nameof(ManageCategories));
        }

        // Deletes an existing subject if it is not linked to any course (POST)
        [HttpPost]
        public async Task<IActionResult> DeleteSubject(int id)
        {
            var subject = await _context.Subjects.FindAsync(id);
            if (subject == null)
            {
                TempData["Error"] = "Subject not found.";
                return RedirectToAction(nameof(ManageCategories));
            }

            // Prevents deletion if courses are currently using this subject
            if (await _context.Courses.AnyAsync(c => c.SubjectId == id))
            {
                TempData["Error"] = "This subject cannot be deleted because it is used by existing courses.";
                return RedirectToAction(nameof(ManageCategories));
            }

            _context.Subjects.Remove(subject);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Subject deleted successfully.";
            return RedirectToAction(nameof(ManageCategories));
        }

        // Adds a new safe meeting place type (POST)
        [HttpPost]
        public async Task<IActionResult> AddMeetingPlaceType(string name)
        {
            // Validates that the meeting place type name is not empty
            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["Error"] = "Meeting place type name cannot be empty.";
                return RedirectToAction(nameof(ManageCategories));
            }

            // Checks if a meeting place type with the same name already exists
            var trimmedName = name.Trim();
            if (await _context.MeetingPlaceTypes.AnyAsync(m => m.Name.ToLower() == trimmedName.ToLower()))
            {
                TempData["Error"] = "This meeting place type is already registered in the system.";
                return RedirectToAction(nameof(ManageCategories));
            }

            // Saves the new meeting place type to the database
            _context.MeetingPlaceTypes.Add(new MeetingPlaceType { Name = trimmedName });
            await _context.SaveChangesAsync();
            TempData["Success"] = "Meeting place type added successfully.";
            return RedirectToAction(nameof(ManageCategories));
        }

        // Deletes an existing meeting place type if it is not in use (POST)
        [HttpPost]
        public async Task<IActionResult> DeleteMeetingPlaceType(int id)
        {
            var place = await _context.MeetingPlaceTypes.FindAsync(id);
            if (place == null)
            {
                TempData["Error"] = "Meeting place type not found.";
                return RedirectToAction(nameof(ManageCategories));
            }

            try
            {
                _context.MeetingPlaceTypes.Remove(place);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Meeting place type deleted successfully.";
            }
            catch (DbUpdateException)
            {
                // Prevents a crash if the place type is referenced by existing appointments
                TempData["Error"] = "This meeting place type cannot be deleted because it is used in existing appointments.";
            }

            return RedirectToAction(nameof(ManageCategories));
        }

        // Displays all student reviews for admin moderation (GET)
        [HttpGet]
        public async Task<IActionResult> ModerateReviews()
        {
            var reviews = await _context.Reviews
                .Include(r => r.Student)
                .Include(r => r.InstructorProfile)
                    .ThenInclude(ip => ip!.User)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            return View(reviews);
        }

        // Removes a student review and recalculates the instructor's average rating (POST)
        [HttpPost]
        public async Task<IActionResult> DeleteReview(int id)
        {
            var review = await _context.Reviews
                .Include(r => r.InstructorProfile)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (review == null)
            {
                TempData["Error"] = "Review not found.";
                return RedirectToAction(nameof(ModerateReviews));
            }

            var instructorProfile = review.InstructorProfile;
            _context.Reviews.Remove(review);
            await _context.SaveChangesAsync();

            // Updates the instructor's average rating after removing the review
            if (instructorProfile != null)
            {
                var remainingRatings = await _context.Reviews
                    .Where(r => r.InstructorProfile != null && r.InstructorProfile.Id == instructorProfile.Id)
                    .Select(r => r.Rating)
                    .ToListAsync();

                instructorProfile.AverageRating = remainingRatings.Any()
                    ? remainingRatings.Average()
                    : 0;
                await _context.SaveChangesAsync();
            }

            TempData["Success"] = "Review removed successfully.";
            return RedirectToAction(nameof(ModerateReviews));
        }
    }
}