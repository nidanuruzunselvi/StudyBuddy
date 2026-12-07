using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudyBuddy.Data;
using StudyBuddy.Models;

namespace StudyBuddy.Controllers
{
    // Manages instructor availability schedules
    [Authorize(Roles = "Instructor")]
    public class ScheduleController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ScheduleController(ApplicationDbContext context)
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

        // Lists all availability slots for the logged-in instructor
        public async Task<IActionResult> Index()
        {
            var profile = await GetCurrentInstructorProfileAsync();
            if (profile == null)
            {
                TempData["Error"] = "You need to create your instructor profile first.";
                return RedirectToAction("EditProfile", "Course");
            }

            ViewBag.IsApproved = profile.User?.ApprovalStatus == "Approved";

            var schedules = await _context.Schedules
                .Where(s => s.InstructorProfileId == profile.Id)
                .OrderBy(s => s.AvailableDate)
                .ThenBy(s => s.StartTime)
                .ToListAsync();

            return View(schedules);
        }

        // Validates and adds a new availability slot for approved instructors
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(DateTime availableDate, string startTime, string endTime, string format)
        {
            var profile = await GetCurrentInstructorProfileAsync();
            if (profile == null || profile.User?.ApprovalStatus != "Approved")
            {
                TempData["Error"] = "Your account must be approved by an administrator before you can add availability.";
                return RedirectToAction(nameof(Index));
            }

            // Prevent past dates or empty time fields
            if (availableDate.Date < DateTime.Today || string.IsNullOrWhiteSpace(startTime) || string.IsNullOrWhiteSpace(endTime))
            {
                TempData["Error"] = "Please enter a valid date and time range.";
                return RedirectToAction(nameof(Index));
            }

            var schedule = new Schedule
            {
                InstructorProfileId = profile.Id,
                AvailableDate = availableDate.Date,
                StartTime = startTime,
                EndTime = endTime,
                Format = string.IsNullOrWhiteSpace(format) ? "Online" : format,
                IsBooked = false
            };

            _context.Schedules.Add(schedule);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Availability slot has been added.";
            return RedirectToAction(nameof(Index));
        }

        // Deletes an unbooked availability slot owned by the instructor
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var profile = await GetCurrentInstructorProfileAsync();
            if (profile == null)
                return Unauthorized();

            var schedule = await _context.Schedules
                .FirstOrDefaultAsync(s => s.Id == id && s.InstructorProfileId == profile.Id);

            if (schedule == null)
                return NotFound();

            // Prevent deleting a slot that is already booked
            if (schedule.IsBooked)
            {
                TempData["Error"] = "You cannot delete a time slot that has already been booked.";
                return RedirectToAction(nameof(Index));
            }

            _context.Schedules.Remove(schedule);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Availability slot has been deleted.";
            return RedirectToAction(nameof(Index));
        }
    }
}