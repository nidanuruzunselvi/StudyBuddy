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

        // Displays the admin dashboard, pending instructor applications, and reviews (GET)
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

            // Loads reviews with student, instructor, and course info for moderation
            ViewBag.Reviews = await _context.Reviews
                .Include(r => r.Student)
                .Include(r => r.InstructorProfile)
                    .ThenInclude(ip => ip!.User)
                .Include(r => r.Appointment)
                    .ThenInclude(a => a!.Course)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            // Retrieves pending instructor applications ordered by creation date
            var pendingInstructors = await _context.Users
                .Include(u => u.InstructorProfile)
                .Where(u => u.Role == "Instructor" && u.ApprovalStatus == "Pending")
                .OrderByDescending(u => u.CreatedAt)
                .ToListAsync();

            return View(pendingInstructors);
        }

        // Deletes an inappropriate or unwanted review during moderation (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteReview(int id)
        {
            // Finds the review by ID
            var review = await _context.Reviews.FindAsync(id);
            if (review == null)
            {
                TempData["Error"] = "Review not found.";
                return RedirectToAction(nameof(Index));
            }

            // Removes the review from the database
            _context.Reviews.Remove(review);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Review deleted successfully.";
            return RedirectToAction(nameof(Index));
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
    }
}